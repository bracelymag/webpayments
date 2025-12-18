using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace webpayments.Payments
{
    public class PaynowService
    {
        private readonly HttpClient _http;
        private readonly string _integrationId;
        private readonly string _integrationKey;

        public PaynowService(HttpClient httpClient, IConfiguration config)
        {
            _http = httpClient;
            _integrationId = config["Paynow:IntegrationId"];
            _integrationKey = config["Paynow:IntegrationKey"];
        }

        private string GenerateHash(Dictionary<string, string> items, string guid)
        {
            string concat = string.Join("", 
                items
                    .Where(c => !string.Equals(c.Key, "HASH", StringComparison.OrdinalIgnoreCase)) 
                    .Select(c => c.Value?.Trim() ?? "")
            );

            SHA512 check = SHA512.Create();
            byte[] resultArr = check.ComputeHash(Encoding.UTF8.GetBytes(concat + guid));
            return ByteArrayToString(resultArr);
        }

        public string ByteArrayToString(byte[] ba)
        {
            StringBuilder hex = new StringBuilder(ba.Length * 2);
            foreach (byte b in ba)
                hex.AppendFormat("{0:X2}", b);

            return hex.ToString();
        }

        public async Task<ServiceResponse<PaynowInitiateResponse>> InitiatePaymentAsync(string reference, decimal amount, string email, string returnUrl, string resultUrl)
        {
            var form = new Dictionary<string, string>
            {
                { "id", _integrationId },
                { "reference", reference },
                { "amount", amount.ToString("0.00") },
                { "additionalinfo", "Ecommerce Order" },
                { "returnurl", returnUrl },
                { "resulturl", resultUrl },
                { "authemail", email },
                { "status", "" }
            };

            form["hash"] = GenerateHash(form, _integrationKey);
            

            var content = new FormUrlEncodedContent(form);
            var response = await _http.PostAsync("https://www.paynow.co.zw/interface/initiatetransaction", content);
            var body = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrWhiteSpace(body))
            {
                return new ServiceResponse<PaynowInitiateResponse>
                {
                    Success = false,
                    Message = "Empty response from Paynow."
                };
            }

            var result = ParsePaynowResponse<PaynowInitiateResponse>(body);

            if (result.Status == "Error")
                return new ServiceResponse<PaynowInitiateResponse> { Success = false, Message = result.Error };

            return new ServiceResponse<PaynowInitiateResponse>
            {
                Success = true,
                Message = "Payment initiated successfully",
                Data = result
            };
        }

        public async Task<ServiceResponse<PaynowPollResponse>> PollTransactionAsync(string pollUrl)
        {
            var response = await _http.PostAsync(pollUrl, null);
            var body = await response.Content.ReadAsStringAsync();

            var result = ParsePaynowResponse<PaynowPollResponse>(body);
            return new ServiceResponse<PaynowPollResponse>
            {
                Success = result.Status != "Error",
                Message = $"Transaction Status: {result.Status}",
                Data = result
            };
        }

        private T ParsePaynowResponse<T>(string response)
        {
            var dict = new Dictionary<string, string>();
            foreach (var pair in response.Split('&'))
            {
                var parts = pair.Split('=');
                if (parts.Length == 2)
                    dict[parts[0]] = Uri.UnescapeDataString(parts[1]);
            }

            var json = JsonConvert.SerializeObject(dict);
            return JsonConvert.DeserializeObject<T>(json);
        }
    }
}
