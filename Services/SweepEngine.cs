using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using LoopFlow.Models;

namespace LoopFlow.Services
{
    public class SweepEngine
    {
        private readonly ApplicationDbContext _db;
        private readonly ILoopApiService _loopApi;

        public SweepEngine(ApplicationDbContext db, ILoopApiService loopApi)
        {
            _db = db;
            _loopApi = loopApi;
        }

        public async Task<SweepHistory> ProcessIncomingSalesCollectionAsync(int buyerId, decimal saleAmount)
        {
            var buyer = await _db.Buyers
                .Include(b => b.CreditLimit)
                .Include(b => b.SweepConfiguration)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == buyerId);

            if (buyer == null || buyer.CreditLimit == null || buyer.CreditLimit.UsedCredit <= 0)
                return null;

            var sweepPct = buyer.SweepConfiguration != null ? buyer.SweepConfiguration.FixedPercentage ?? buyer.CreditLimit.SweepPercentage : buyer.CreditLimit.SweepPercentage;
            var sweepAmount = Math.Min(saleAmount * (sweepPct / 100.00m), buyer.CreditLimit.UsedCredit);

            if (sweepAmount <= 0) return null;

            // Execute Send Money - LOOP to transfer sweep repayment to the bank
            var loopResult = await _loopApi.SendMoneyToBankAsync(
                merchantTill: "133239",
                recipientMobileNo: "254705568254",
                amount: sweepAmount,
                purpose: $"Auto-Sweep Repayment for PO/Loan - {buyer.BuyerCode}"
            );

            var loanBalBefore = buyer.CreditLimit.UsedCredit;
            buyer.CreditLimit.UsedCredit -= sweepAmount;
            buyer.CreditLimit.AvailableCredit += sweepAmount;
            var loanBalAfter = buyer.CreditLimit.UsedCredit;

            var txnRef = loopResult.TransactionRef ?? ("TXN-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + new Random().Next(1000, 9999));
            var orderId = loopResult.TransferOrderId ?? ("TAM" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"));

            // Add Loan Transaction
            var loanTxn = new LoanTransaction
            {
                BuyerId = buyer.Id,
                TransactionType = "Sweep",
                Amount = sweepAmount,
                PrincipalAmount = sweepAmount * 0.95m,
                InterestAmount = sweepAmount * 0.05m,
                BalanceBefore = loanBalBefore,
                BalanceAfter = loanBalAfter,
                Status = loopResult.IsSuccess ? "Completed" : "Pending",
                TransactionReference = $"{txnRef} (Order: {orderId})",
                LoopWalletId = "254705568254",
                Notes = $"Automated {sweepPct}% Daily Repayment Sweep from incoming IPN sale of KES {saleAmount:N2}"
            };
            _db.LoanTransactions.Add(loanTxn);

            // Add Sweep History
            var sweepHist = new SweepHistory
            {
                BuyerId = buyer.Id,
                SweepAmount = sweepAmount,
                SweepPercentage = sweepPct,
                BalanceBefore = saleAmount,
                BalanceAfter = saleAmount - sweepAmount,
                LoanBalanceBefore = loanBalBefore,
                LoanBalanceAfter = loanBalAfter,
                Status = loopResult.IsSuccess ? "Completed" : "Pending",
                TransactionReference = txnRef,
                SweepDate = DateTime.UtcNow
            };
            _db.SweepHistories.Add(sweepHist);

            await _db.SaveChangesAsync();

            // Record in Bank Suspense Ledger
            try
            {
                var suspenseOrchestrator = new BankSuspenseOrchestrator(_db);
                await suspenseOrchestrator.RecordSweepRepaymentDepositAsync(buyer.Id, sweepAmount, $"Automated {sweepPct}% Daily Sales Sweep ({txnRef})");
            }
            catch { }

            // Record cryptographic block in TrustChain
            try
            {
                var trustChain = new TrustChainService(_db);
                await trustChain.RecordEventAsync(
                    buyer.Id,
                    "DailySweepRepayment",
                    $"{{\"Buyer\":\"{buyer.BuyerCode}\",\"SweepAmount\":{sweepAmount},\"SaleAmount\":{saleAmount},\"TxnRef\":\"{txnRef}\",\"TransferOrderId\":\"{orderId}\"}}",
                    buyer.UserId
                );
            }
            catch { }

            return sweepHist;
        }
    }
}
