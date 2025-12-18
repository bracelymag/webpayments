using Newtonsoft.Json;

namespace webpayments.Payments
{
    public class PaynowInitiateRequest
    {
        public string Id { get; set; }
        public string Reference { get; set; }
        public decimal Amount { get; set; }
        public string AdditionalInfo { get; set; }
        public string ReturnUrl { get; set; }
        public string ResultUrl { get; set; }
        public string Authemail { get; set; }
        public string Status { get; set; } = "";
        public string Hash { get; set; }
    }
    
    public class PaynowCreatePaymentDto
    {
        public string Reference { get; set; }
        public decimal Amount { get; set; }
        public string Authemail { get; set; }
        public string ReturnUrl { get; set; }
        public string ResultUrl { get; set; }
        public string AdditionalInfo { get; set; } = "Ecommerce Order";
    }

    public class PaynowInitiateResponse
    {
        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("browserurl")]
        public string BrowserUrl { get; set; }

        [JsonProperty("pollurl")]
        public string PollUrl { get; set; }

        [JsonProperty("hash")]
        public string Hash { get; set; }

        [JsonProperty("error")]
        public string Error { get; set; }
    }

    public class PaynowPollResponse
    {
        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("amount")]
        public string Amount { get; set; }

        [JsonProperty("reference")]
        public string Reference { get; set; }

        [JsonProperty("paynowreference")]
        public string PaynowReference { get; set; }

        [JsonProperty("hash")]
        public string Hash { get; set; }
    }

    public class ServiceResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public T Data { get; set; }
    }
}