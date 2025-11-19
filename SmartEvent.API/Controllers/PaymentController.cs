using Microsoft.AspNetCore.Mvc;
using SmartEvent.Application.DTOs.Payment;

namespace SmartEvent.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost("init")]
        public async Task<IActionResult> InitPayment([FromBody] InitializePaymentRequest request)
        {
            var result = await _paymentService.InitializePaymentAsync(request);
            return Ok(result);
        }


        // Webhook endpoint for Chapa callback
        [HttpPost("callback")]
        public async Task<IActionResult> PaymentCallback([FromBody] ChapaCallbackDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.TxRef))
                return BadRequest(new { error = "Transaction reference missing." });

            try
            {
                bool verified = await _paymentService.VerifyPaymentAsync(dto.TxRef);
                return Ok(new { Verified = verified });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }

        }
        //    [HttpGet("verify/{txRef}")]
        //public async Task<IActionResult> VerifyPayment(string txRef)
        //{
        //    var success = await _paymentService.VerifyPaymentAsync(txRef);
        //    return Ok(new { Verified = success });
        //}
    }

}
