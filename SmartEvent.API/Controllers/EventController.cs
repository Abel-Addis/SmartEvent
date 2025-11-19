using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartEvent.Application.DTOs.Event;
using SmartEvent.Application.Interfaces;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SmartEvent.API.Controllers
{
    [ApiController]
    [Route("api/events")]
    [Authorize(Roles = "Organizer,SuperAdmin")]
    public class EventController : ControllerBase
    {
        private readonly IEventService _eventService;

        public EventController(IEventService eventService)
        {
            _eventService = eventService;
        }

        [HttpPost("create-event")]
        public async Task<IActionResult> CreateEvent([FromForm] EventCreateDto dto)
        {
            var organizerIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(organizerIdClaim))
                return Unauthorized(new { message = "Organizer ID not found in token." });

            var organizerId = Guid.Parse(organizerIdClaim);
            var createdEvent = await _eventService.CreateEventAsync(dto, organizerId);
            return Ok(createdEvent);
        }



        [HttpPut("update-event/{eventId}")]
        public async Task<IActionResult> UpdateEvent(Guid eventId, [FromBody] EventUpdateDto dto)
        {
            if (eventId != dto.EventId)
                return BadRequest("Event ID mismatch.");

            var updatedEvent = await _eventService.UpdateEventAsync(dto);
            return Ok(updatedEvent);
        }

        [HttpPost("publish-event/{eventId}")]
        public async Task<IActionResult> PublishEvent(Guid eventId)
        {
            var success = await _eventService.PublishEventAsync(eventId);
            return Ok(new { Success = success, Message = "Event published successfully." });
        }

        [HttpGet("get-event-by-id/{eventId}")]
        public async Task<IActionResult> GetEventById(Guid eventId)
        {
            var ev = await _eventService.GetEventByIdAsync(eventId);
            return Ok(ev);
        }

        [HttpGet("get-events-by-organizer/{organizerId}")]
        public async Task<IActionResult> GetEventsByOrganizer(Guid organizerId)
        {
            var organizerIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(organizerIdClaim))
                return Unauthorized(new { message = "Organizer ID not found in token." });

            var orgId = Guid.Parse(organizerIdClaim);

            var events = await _eventService.GetOrganizerEventsAsync(orgId);
            return Ok(events);
        }

        [HttpGet("get-default-ticket-types")]
        public IActionResult GetDefaultTicketTypes()
        {
            var defaults = _eventService.GetDefaultTicketTypes();
            return Ok(defaults);
        }

        [HttpGet("get-default-pricing-rules")]
        public IActionResult GetDefaultPricingRules()
        {
            var defaults = _eventService.GetDefaultPricingRules();
            return Ok(defaults);
        }
    }
}
