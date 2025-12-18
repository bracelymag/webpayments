using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace webpayments.Payments
{
    [ApiController]
    [Route("payments/paynow")]
    [Authorize]
    public class PaynowController : ControllerBase
    {
        private readonly PaynowService _paynowService;

        public PaynowController(PaynowService paynowService)
        {
            _paynowService = paynowService;
        }

        [HttpPost("initiate")]
        public async Task<IActionResult> InitiatePayment([FromBody] PaynowCreatePaymentDto request)
        {
            var result = await _paynowService.InitiatePaymentAsync(
                request.Reference,
                request.Amount,
                request.Authemail,
                request.ReturnUrl,
                request.ResultUrl
            );

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("poll")]
        public async Task<IActionResult> PollTransaction([FromQuery] string pollUrl)
        {
            var result = await _paynowService.PollTransactionAsync(pollUrl);
            return Ok(result);
        }

        [HttpPost("callback")]
        public IActionResult PaynowCallback([FromForm] PaynowPollResponse callbackData)
        {
            return Ok(new { message = "Callback received", status = callbackData.Status });
        }
    }
}