using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace webpayments.Payments
{
    [ApiController]
    [Route("payments/pesepay")]
    [Authorize]
    public class PesepayController : ControllerBase
    {
        private readonly PesepayPaymentService _pesepayService;

        public PesepayController(PesepayPaymentService pesepayService)
        {
            _pesepayService = pesepayService;
        }

        [HttpPost("create")]
        public async Task<IActionResult> CreatePayment([FromBody] PesepayDTO request)
        {
            var result = await _pesepayService.CreatePaymentAsync(request);

            if (!result.Success)
                return BadRequest(new { error = result.Message });

            // Return Pesepay’s decrypted raw JSON response
            var rawJson = JsonConvert.SerializeObject(result.Data, Formatting.Indented);
            return Content(rawJson, "application/json");
        }


        [HttpGet("verify")]
        public async Task<IActionResult> VerifyPayment(string transactionId)
        {
            var result = await _pesepayService.VerifyPaymentAsync(transactionId);

            if (!result.Success)
                return BadRequest(new { error = result.Message });

            // Return the raw decrypted JSON directly
            var rawJson = JsonConvert.SerializeObject(result.Data, Formatting.Indented);
            return Content(rawJson, "application/json");
        }


        [HttpPost("callback")]
        public IActionResult Callback([FromBody] object payload)
        {
            // Pesepay will post to this URL upon payment completion
            Console.WriteLine("Received callback: " + payload);
            return Ok(new { status = "Callback received" });
        }
    }
}