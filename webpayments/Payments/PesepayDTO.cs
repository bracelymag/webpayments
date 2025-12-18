using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace webpayments.Payments;

public class PesepayVerifyResponse
{
    [JsonProperty("referenceNumber")] public string ReferenceNumber { get; set; }

    [JsonProperty("dateOfTransaction")] public long DateOfTransaction { get; set; }

    [JsonProperty("applicationId")] public int ApplicationId { get; set; }

    [JsonProperty("applicationName")] public string ApplicationName { get; set; }

    [JsonProperty("amountDetails")] public PesepayAmountDetails AmountDetails { get; set; }

    [JsonProperty("reasonForPayment")] public string ReasonForPayment { get; set; }

    [JsonProperty("transactionStatus")] public string TransactionStatus { get; set; }

    [JsonProperty("transactionStatusCode")]
    public int TransactionStatusCode { get; set; }

    [JsonProperty("transactionStatusDescription")]
    public string TransactionStatusDescription { get; set; }

    [JsonProperty("resultUrl")] public string ResultUrl { get; set; }

    [JsonProperty("returnUrl")] public string ReturnUrl { get; set; }

    [JsonProperty("pollUrl")] public string PollUrl { get; set; }

    [JsonProperty("transactionMetadata")] public object TransactionMetadata { get; set; }
}

public class PesepayAmountDetails
{
    [JsonProperty("amount")] public decimal Amount { get; set; }

    [JsonProperty("currencyCode")] public string CurrencyCode { get; set; }

    [JsonProperty("defaultCurrencyAmount")]
    public decimal DefaultCurrencyAmount { get; set; }

    [JsonProperty("defaultCurrencyCode")] public string DefaultCurrencyCode { get; set; }

    [JsonProperty("transactionServiceFee")]
    public decimal TransactionServiceFee { get; set; }

    [JsonProperty("customerPayableAmount")]
    public decimal CustomerPayableAmount { get; set; }

    [JsonProperty("totalTransactionAmount")]
    public decimal TotalTransactionAmount { get; set; }

    [JsonProperty("merchantAmount")] public decimal MerchantAmount { get; set; }

    [JsonProperty("formattedMerchantAmount")]
    public string FormattedMerchantAmount { get; set; }
}

public class PesepayDTO
{
    [JsonProperty("amountDetails")] public AmountDetails AmountDetails { get; set; }

    [JsonProperty("reasonForPayment")] public string ReasonForPayment { get; set; }

    [JsonProperty("resultUrl")] public string ResultUrl { get; set; }

    [JsonProperty("returnUrl")] public string ReturnUrl { get; set; }

    [JsonProperty("merchantReference")] public string MerchantReference { get; set; }

    [JsonProperty("buyer")] public PesepayBuyer Buyer { get; set; }
}

public class AmountDetails
{
    [JsonProperty("amount")] public decimal Amount { get; set; }

    [JsonProperty("currencyCode")] public string CurrencyCode { get; set; }
}

public class PesepayBuyer
{
    [JsonProperty("email")] public string Email { get; set; }

    [JsonProperty("phoneNumber")] public string PhoneNumber { get; set; }

    [JsonProperty("firstName")] public string FirstName { get; set; }

    [JsonProperty("lastName")] public string LastName { get; set; }
}

public class PesepayCallbackResponse
{
    [JsonProperty("referenceNumber")] public string ReferenceNumber { get; set; }

    [JsonProperty("merchantReference")] public string MerchantReference { get; set; }

    [JsonProperty("amount")] public string Amount { get; set; }

    [JsonProperty("currency")] public string Currency { get; set; }

    [JsonProperty("status")] public string Status { get; set; }
}

public class PesepayPaymentResponse
{
    [JsonProperty("referenceNumber")] public string ReferenceNumber { get; set; }

    [JsonProperty("pollUrl")] public string PollUrl { get; set; }

    [JsonProperty("redirectUrl")] public string RedirectUrl { get; set; }
}

public enum PesepayTransactionStatus
{
    /// <summary>
    /// Transaction has been initiated but not yet processed.
    /// </summary>
    INITIATED = 0,

    /// <summary>
    /// Transaction authorization failed.
    /// </summary>
    AUTHORIZATION_FAILED = 1,

    /// <summary>
    /// Transaction was cancelled by the user or system.
    /// </summary>
    CANCELLED = 2,

    /// <summary>
    /// Transaction was closed manually or by the system.
    /// </summary>
    CLOSED = 3,

    /// <summary>
    /// Transaction period has elapsed, automatically closed.
    /// </summary>
    CLOSED_PERIOD_ELAPSED = 4,

    /// <summary>
    /// Transaction declined by processor or bank.
    /// </summary>
    DECLINED = 5,

    /// <summary>
    /// Generic error occurred during processing.
    /// </summary>
    ERROR = 6,

    /// <summary>
    /// Transaction failed.
    /// </summary>
    FAILED = 7,

    /// <summary>
    /// Transaction has insufficient funds.
    /// </summary>
    INSUFFICIENT_FUNDS = 8,

    /// <summary>
    /// Transaction partially paid.
    /// </summary>
    PARTIALLY_PAID = 9,

    /// <summary>
    /// Transaction pending further action or confirmation.
    /// </summary>
    PENDING = 10,

    /// <summary>
    /// Transaction currently being processed.
    /// </summary>
    PROCESSING = 11,

    /// <summary>
    /// Transaction reversed after completion.
    /// </summary>
    REVERSED = 12,

    /// <summary>
    /// Payment service unavailable.
    /// </summary>
    SERVICE_UNAVAILABLE = 13,

    /// <summary>
    /// Transaction completed successfully.
    /// </summary>
    SUCCESS = 14,

    /// <summary>
    /// Transaction was terminated unexpectedly.
    /// </summary>
    TERMINATED = 15,

    /// <summary>
    /// Transaction timed out before completion.
    /// </summary>
    TIME_OUT = 16
}

public class PesepayEncryptedResponse
{
    [JsonProperty("payload")] public string Payload { get; set; }
}

public static class PesepayEncryptionHelper
{
    public static string Encrypt(string plainText, string encryptionKey)
    {
        // Ensure key is exactly 32 characters
        if (encryptionKey.Length < 32)
            throw new ArgumentException("Encryption key must be at least 32 characters long.");

        var keyBytes = Encoding.UTF8.GetBytes(encryptionKey.Substring(0, 32));
        var ivBytes = Encoding.UTF8.GetBytes(encryptionKey.Substring(0, 16));

        using var aes = Aes.Create();
        aes.Key = keyBytes;
        aes.IV = ivBytes;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        return Convert.ToBase64String(encryptedBytes);
    }

    public static string Decrypt(string cipherText, string encryptionKey)
    {
        var keyBytes = Encoding.UTF8.GetBytes(encryptionKey.Substring(0, 32));
        var ivBytes = Encoding.UTF8.GetBytes(encryptionKey.Substring(0, 16));

        using var aes = Aes.Create();
        aes.Key = keyBytes;
        aes.IV = ivBytes;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
        var cipherBytes = Convert.FromBase64String(cipherText);
        var decryptedBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);

        return Encoding.UTF8.GetString(decryptedBytes);
    }
}