using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace webpayments.Payments;

[ApiController]
[Route("payments/paypal")]
[Authorize]
public class PayPalController : ControllerBase
{
    private readonly PaypalClient _paypal;

    public PayPalController(PaypalClient paypal)
    {
        _paypal = paypal;
    }
    
    [HttpPost("create-order")]
    public async Task<ActionResult<ServiceResponse<CreateOrderResponse>>> CreateOrder(
        [FromBody] PayPalCreateOrderDto request)
    {
        var response = new ServiceResponse<CreateOrderResponse>();

        try
        {
            var order = await _paypal.CreateOrder(
                value: request.Amount.ToString("0.00"),
                currency: request.Currency,
                reference: request.Reference
            );

            response.Data = order;
            response.Success = true;
            return Ok(response);
        }
        catch (Exception ex)
        {
            response.Success = false;
            response.Message = ex.Message;
            return BadRequest(response);
        }
    }

    [HttpGet("capture-order")]
    public async Task<ActionResult<ServiceResponse<CaptureOrderResponse>>> CaptureOrder(
        [FromQuery] string token)
    {
        var response = new ServiceResponse<CaptureOrderResponse>();

        try
        {
            var result = await _paypal.CaptureOrder(token);
            response.Data = result;

            return Ok(response);
        }
        catch (Exception ex)
        {
            response.Success = false;
            response.Message = ex.Message;
            return BadRequest(response);
        }
    }

    [HttpPost("payout")]
    public async Task<ActionResult<ServiceResponse<string>>> Payout(
        [FromBody] PayPalPayoutDto request)
    {
        var response = new ServiceResponse<string>();

        try
        {
            var payoutResponse = await _paypal.CreatePayout(
                value: request.Amount.ToString("0.00"),
                receiver: request.Receiver,
                senderBatchId: Guid.NewGuid().ToString("N")
            );

            response.Data = await payoutResponse.Content.ReadAsStringAsync();
            return Ok(response);
        }
        catch (Exception ex)
        {
            response.Success = false;
            response.Message = ex.Message;
            return BadRequest(response);
        }
    }
}