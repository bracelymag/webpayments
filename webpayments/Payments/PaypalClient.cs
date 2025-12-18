using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace webpayments.Payments;

public class PaypalClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _json;

    private AuthResponse _cachedAuth;
    private DateTime _authExpiry;

    public PaypalClient(string clientId, string clientSecret, string baseUrl)
    {
        ClientId = clientId;
        ClientSecret = clientSecret;
        BaseUrl = baseUrl;

        _http = new HttpClient();
        _json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = null, // PayPal already uses snake_case
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
    }

    public string ClientId { get; }
    public string ClientSecret { get; }
    public string BaseUrl { get; }

    // ---------- AUTHENTICATION ----------
    private async Task<AuthResponse> Authenticate()
    {
        // Reuse valid token
        if (_cachedAuth != null && DateTime.UtcNow < _authExpiry)
            return _cachedAuth;

        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{ClientId}:{ClientSecret}"));

        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        });

        var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v1/oauth2/token");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        request.Content = content;

        var response = await _http.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception($"PayPal Auth Error: {json}");

        _cachedAuth = JsonSerializer.Deserialize<AuthResponse>(json, _json);
        _authExpiry = DateTime.UtcNow.AddSeconds(_cachedAuth.expires_in - 60);

        return _cachedAuth;
    }

    // ---------- CREATE ORDER ----------
    public async Task<CreateOrderResponse> CreateOrder(string value, string currency, string reference)
    {
        var auth = await Authenticate();

        var request = new CreateOrderRequest
        {
            intent = "CAPTURE",
            purchase_units = new()
            {
                new()
                {
                    reference_id = reference,
                    amount = new()
                    {
                        currency_code = currency,
                        value = value
                    }
                }
            }
        };

        var message = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/v2/checkout/orders");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.access_token);
        message.Content = new StringContent(JsonSerializer.Serialize(request, _json), Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(message);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception($"CreateOrder Error: {json}");

        return JsonSerializer.Deserialize<CreateOrderResponse>(json, _json);
    }

    // ---------- CAPTURE ORDER ----------
    public async Task<CaptureOrderResponse> CaptureOrder(string orderId)
    {
        var auth = await Authenticate();

        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{BaseUrl}/v2/checkout/orders/{orderId}/capture"
        );

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.access_token);
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var response = await _http.SendAsync(request);
        var json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception($"CaptureOrder Error: {json}");

        return JsonSerializer.Deserialize<CaptureOrderResponse>(json, _json);
    }

    // ---------- PAYOUTS ----------
    public async Task<HttpResponseMessage> CreatePayout(string value, string receiver, string senderBatchId)
    {
        var auth = await Authenticate();

        var payout = new PaypalPayoutsModel
        {
            sender_batch_header = new()
            {
                email_subject = "You received money!",
                email_message = "You received a payment from arab. Thanks for using our services!",
                recipient_type = "EMAIL",
                sender_batch_id = senderBatchId
            },
            items = new()
            {
                new()
                {
                    receiver = receiver,
                    sender_item_id = DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
                    recipient_wallet = "PAYPAL",
                    amount = new()
                    {
                        currency = "USD",
                        value = value
                    }
                }
            }
        };

        var payload = JsonSerializer.Serialize(payout, _json);

        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{BaseUrl}/v1/payments/payouts"
        );

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.access_token);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        return await _http.SendAsync(request);
    }
}
