using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace webpayments.Payments
{
    public class PesepayPaymentService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        private const string LiveBaseUrl = "https://api.pesepay.com/api/payments-engine/v1/payments";

        public PesepayPaymentService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        public async Task<ServiceResponse<PesepayPaymentResponse>> CreatePaymentAsync(PesepayDTO request)
        {
            var response = new ServiceResponse<PesepayPaymentResponse>();

            try
            {
                // --- Build Pesepay request object ---
                var pesepayRequest = new
                {
                    amountDetails = new
                    {
                        amount = request.AmountDetails.Amount,
                        currencyCode = request.AmountDetails.CurrencyCode
                    },
                    reasonForPayment = request.ReasonForPayment,
                    resultUrl = _config["PesepaySettings:CallbackUrl"],
                    returnUrl = _config["PesepaySettings:ReturnUrl"],
                    merchantReference = Guid.NewGuid().ToString("N"), // ✅ unique per transaction
                    buyer = new
                    {
                        email = request.Buyer.Email,
                        phoneNumber = request.Buyer.PhoneNumber,
                        firstName = request.Buyer.FirstName,
                        lastName = request.Buyer.LastName
                    }
                };

                // --- 1 Serialize to JSON ---
                string json = JsonConvert.SerializeObject(pesepayRequest);

                // --- 2 Encrypt the JSON payload using AES-CBC (Pesepay spec) ---
                string encryptedPayload =
                    PesepayEncryptionHelper.Encrypt(json, _config["PesepaySettings:EncryptionKey"]);

                // --- 3 Wrap encrypted payload into body ---
                var body = new { payload = encryptedPayload };

                // --- 4 Prepare HttpClient ---
                var client = _httpClient;
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("authorization", _config["PesepaySettings:IntegrationKey"]);
                client.DefaultRequestHeaders.Add("accept", "application/json");

                Console.WriteLine("Sending encrypted payload to Pesepay:");
                Console.WriteLine(JsonConvert.SerializeObject(body));

                // --- 5 Send POST request ---
                var httpResponse = await client.PostAsync(
                    $"{LiveBaseUrl}/initiate",
                    new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json")
                );

                var content = await httpResponse.Content.ReadAsStringAsync();
                Console.WriteLine("Pesepay Full Response: " + content);

                string decrypted;

                // Step 1 Parse the response into object
                var wrapper = JsonConvert.DeserializeObject<JObject>(content);

                // Step 2 Check if Pesepay returned a payload
                if (wrapper != null && wrapper["payload"] != null)
                {
                    var encDec = wrapper["payload"].ToString();

                    // Step 3 Decrypt it using your encryption key
                    decrypted = PesepayEncryptionHelper.Decrypt(encDec, _config["PesepaySettings:EncryptionKey"]);
                    Console.WriteLine("Decrypted Pesepay Payload:\n" + decrypted);
                }
                else
                {
                    // No payload (plain JSON error)
                    decrypted = content;
                    Console.WriteLine("Plain Pesepay Response:\n" + decrypted);
                }

                // Step 4 Deserialize decrypted result into your model

                response.Success = true;
                response.Data = JsonConvert.DeserializeObject<PesepayPaymentResponse>(decrypted);
                response.Message = "Payment created successfully.";
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
            }

            return response;
        }
        
        public async Task<ServiceResponse<PesepayVerifyResponse>> VerifyPaymentAsync(string referenceNumber)
        {
            var response = new ServiceResponse<PesepayVerifyResponse>();
        
            try
            {
                var integrationKey = _config["PesepaySettings:IntegrationKey"];
                var encryptionKey = _config["PesepaySettings:EncryptionKey"];
                var url = $"{LiveBaseUrl}/check-payment?referenceNumber={referenceNumber}";
        
                var client = _httpClient;
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("authorization", integrationKey);
                client.DefaultRequestHeaders.Add("accept", "application/json");
        
                var httpResponse = await client.GetAsync(url);
                var content = await httpResponse.Content.ReadAsStringAsync();
        
                if (!httpResponse.IsSuccessStatusCode)
                {
                    response.Success = false;
                    response.Message = $"Pesepay error: {httpResponse.StatusCode} - {content}";
                    return response;
                }
        
                var decrypted = content;
                var wrapper = JsonConvert.DeserializeObject<PesepayEncryptedResponse>(content);
                if (!string.IsNullOrEmpty(wrapper?.Payload))
                {
                    decrypted = PesepayEncryptionHelper.Decrypt(
                        wrapper.Payload,
                        encryptionKey
                    );
                }
        
                // Return JObject instead of typed class
                response.Success = true;
                response.Data = JsonConvert.DeserializeObject<PesepayVerifyResponse>(decrypted);
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.Message = ex.Message;
            }
        
            return response;
        }


    }
}