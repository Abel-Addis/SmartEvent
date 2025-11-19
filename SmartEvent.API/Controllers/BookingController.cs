using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartEvent.Application.DTOs.Booking;
using SmartEvent.Application.Interfaces;
using System;
using System.Threading.Tasks;

namespace SmartEvent.API.Controllers
{
    [ApiController]
    [Route("api/bookings")]
    public class BookingController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpPost("create-booking")]
        public async Task<IActionResult> CreateBooking([FromBody] BookingCreateDto dto)
        {
            var result = await _bookingService.CreateBookingAsync(dto);
            return Ok(result);
        }

        [HttpGet("get-bookings-by-user/{userId}")]
        public async Task<IActionResult> GetUserBookings(Guid userId)
        {
            var bookings = await _bookingService.GetUserBookingsAsync(userId);
            return Ok(bookings);
        }

        [HttpGet("get-booking-by-id/{bookingId}")]
        public async Task<IActionResult> GetBookingById(Guid bookingId)
        {
            var booking = await _bookingService.GetBookingByIdAsync(bookingId);
            if (booking == null)
                return NotFound();

            return Ok(booking);
        }


        [HttpPut("cancel/{bookingId}")]
        [Authorize] // user must be logged in
        public async Task<IActionResult> CancelBooking(Guid bookingId)
        {
            try
            {
                // You get userId from JWT (for now we can simulate if not yet added)
                var userIdClaim = User.FindFirst("userId")?.Value;
                if (userIdClaim == null)
                    return Unauthorized("User ID not found in token.");

                Guid userId = Guid.Parse(userIdClaim);

                bool result = await _bookingService.CancelBookingAsync(bookingId, userId);

                if (result)
                    return Ok(new { message = "Booking cancelled successfully." });

                return BadRequest(new { message = "Unable to cancel booking." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}