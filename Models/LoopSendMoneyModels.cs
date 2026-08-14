using System;
using Newtonsoft.Json;

namespace LoopFlow.Models
{
    // ==========================================
    // LOOP SEND MONEY - REQUEST MODELS
    // ==========================================
    public class SendMoneyLoopRequest
    {
        [JsonProperty("serviceCode")]
        public string ServiceCode { get; set; } = "MRCHNT_SENDMONEY";

        [JsonProperty("txnReference")]
        public string TxnReference { get; set; }

        [JsonProperty("requestParameters")]
        public SendMoneyRequestParameters RequestParameters { get; set; } = new SendMoneyRequestParameters();
    }

    public class SendMoneyRequestParameters
    {
        [JsonProperty("channel")]
        public string Channel { get; set; } = "LOOP";

        [JsonProperty("merchantTill")]
        public string MerchantTill { get; set; }

        [JsonProperty("recipientMobileNo")]
        public string RecipientMobileNo { get; set; }

        [JsonProperty("amount")]
        public string Amount { get; set; }

        [JsonProperty("purposeOfPayment")]
        public string PurposeOfPayment { get; set; }

        [JsonProperty("timestamp")]
        public string Timestamp { get; set; }

        [JsonProperty("nonce")]
        public string Nonce { get; set; }

        [JsonProperty("signature")]
        public string Signature { get; set; }
    }

    // ==========================================
    // LOOP SEND MONEY - RESPONSE MODELS
    // ==========================================
    public class SendMoneyLoopResponse
    {
        [JsonProperty("statusCode")]
        public int StatusCode { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }

        [JsonProperty("data")]
        public SendMoneyDataEnvelope Data { get; set; }
    }

    public class SendMoneyDataEnvelope
    {
        [JsonProperty("serviceTransactionStatus")]
        public string ServiceTransactionStatus { get; set; }

        [JsonProperty("requestReference")]
        public string RequestReference { get; set; }

        [JsonProperty("txnReference")]
        public string TxnReference { get; set; }

        [JsonProperty("response")]
        public SendMoneyResponseDetails Response { get; set; }
    }

    public class SendMoneyResponseDetails
    {
        [JsonProperty("transactionRef")]
        public string TransactionRef { get; set; }

        [JsonProperty("rspMessage")]
        public string RspMessage { get; set; }

        [JsonProperty("transferStatus")]
        public string TransferStatus { get; set; }

        [JsonProperty("transferOrderId")]
        public string TransferOrderId { get; set; }

        [JsonProperty("transferRefNo")]
        public string TransferRefNo { get; set; }

        [JsonProperty("rspCode")]
        public string RspCode { get; set; }

        [JsonProperty("requestId")]
        public string RequestId { get; set; }

        [JsonProperty("responseId")]
        public string ResponseId { get; set; }
    }

    // ==========================================
    // APPLICATION RESULT WRAPPER
    // ==========================================
    public class SendMoneyExecutionResult
    {
        public bool IsSuccess { get; set; }
        public int StatusCode { get; set; }
        public string Message { get; set; }
        public string TxnReference { get; set; }
        public string TransactionRef { get; set; }
        public string TransferOrderId { get; set; }
        public string TransferRefNo { get; set; }
        public string ServiceStatus { get; set; }
        public string RawResponse { get; set; }
        public bool CanRetryWithSameReference => StatusCode == 500 || StatusCode == 502;
    }
}
