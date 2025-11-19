using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartEvent.Application.DTOs.Event;
using SmartEvent.Application.DTOs.Requests;
using SmartEvent.Application.DTOs.Responses;
using SmartEvent.Application.Interfaces;
using SmartEvent.Infrastructure.Persistence;
using SmartEvent.Infrastructure.Services;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SmartEvent.API.Controllers
{
    [Route("api/admin")]
    [ApiController]
    [Authorize(Roles = "SuperAdmin,Admin")] // Only admins
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminService;
        private readonly SmartEventDbContext _context;


        public AdminController(IAdminService adminService, SmartEventDbContext context)
        {
            _adminService = adminService;
            _context = context;
        }


        [HttpGet("test-auth")]
        public IActionResult TestAuth()
        {
            var userClaims = new
            {
                IsAuthenticated = User.Identity?.IsAuthenticated,
                UserName = User.Identity?.Name,
                Roles = User.Claims.Where(c => c.Type == "role" || c.Type == ClaimTypes.Role).Select(c => c.Value).ToList(),
                AllClaims = User.Claims.Select(c => new { c.Type, c.Value }).ToList()
            };

            return Ok(userClaims);
        }

        // Organizer Management Endpoints
        [HttpGet("organizers/get-pending")]
        public async Task<ActionResult<List<OrganizerPendingResponse>>> GetPendingOrganizers()
        {
            var organizers = await _adminService.GetPendingOrganizersAsync();
            return Ok(organizers);
        }

        [HttpGet("organizers/get-all")]
        public async Task<IActionResult> GetAllOrganizers([FromQuery] string? status)
        {
            var organizers = await _adminService.GetAllOrganizersAsync(status);
            return Ok(organizers);
        }

        [HttpGet("organizers/get-by-id/{id}")]
        public async Task<IActionResult> GetOrganizerById(Guid id)
        {
            var organizer = await _adminService.GetOrganizerDetailAsync(id);
            if (organizer == null) return NotFound("Organizer not found.");
            return Ok(organizer);
        }

        [HttpPost("organizers/approve/{id}")]
        public async Task<IActionResult> ApproveOrganizer(Guid id, [FromBody] OrganizerApprovalRequest? request)
        {
            var result = await _adminService.ApproveOrganizerAsync(id, request?.AdminNotes);
            if (!result) return NotFound(new { Message = "Organizer not found" });
            return Ok(new { Message = "Organizer approved successfully" });
        }

        [HttpPost("organizers/reject/{id}")]
        public async Task<IActionResult> RejectOrganizer(Guid id, [FromBody] OrganizerApprovalRequest? request)
        {
            var result = await _adminService.RejectOrganizerAsync(id, request?.AdminNotes);
            if (!result) return NotFound(new { Message = "Organizer not found" });
            return Ok(new { Message = "Organizer rejected successfully" });
        }

        // User Management Endpoints
        [HttpGet("users/get-all")]
        public async Task<IActionResult> GetAllUsers([FromQuery] string? role, [FromQuery] string? status)
        {
            var users = await _adminService.GetAllUsersAsync(role, status);
            return Ok(users);
        }

        [HttpGet("users/search")]
        public async Task<IActionResult> SearchUsers([FromQuery] UserSearchRequest request)
        {
            var users = await _adminService.SearchUsersAsync(request);
            return Ok(users);
        }

        [HttpPost("users/update-status")]
        public async Task<IActionResult> UpdateUserStatus([FromBody] UpdateUserStatusRequest request)
        {
            var result = await _adminService.UpdateUserStatusAsync(request);
            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpGet("events")]
        public async Task<ActionResult<List<EventResponseDto>>> GetAllEvents()
        {
            try
            {
                var events = await _context.Events
                    .Include(e => e.TicketTypes)
                        .ThenInclude(t => t.PricingRules)
                    .Include(e => e.Category)
                    .OrderByDescending(e => e.CreatedAt)
                    .ToListAsync();

                var result = new List<EventResponseDto>();

                foreach (var ev in events)
                {
                    // Deserialize media
                    EventMediaDto? media = null;
                    if (!string.IsNullOrEmpty(ev.CoverImageUrl))
                    {
                        try
                        {
                            media = System.Text.Json.JsonSerializer.Deserialize<EventMediaDto>(ev.CoverImageUrl);
                        }
                        catch
                        {
                            media = null;
                        }
                    }

                    // Map ticket types
                    var ticketDtos = ev.TicketTypes.Select(t => new TicketTypeResponseDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Description = t.Description,
                        BasePrice = t.BasePrice,
                        CurrentPrice = t.BasePrice, // You might want to calculate this properly
                        Quantity = t.Quantity,
                        Sold = t.Sold,
                        PricingRules = t.PricingRules.Select(r => new PricingRuleResponseDto
                        {
                            Id = r.Id,
                            RuleType = r.RuleType,
                            Description = r.Description,
                            DiscountPercent = r.DiscountPercent,
                            PriceIncreasePercent = r.PriceIncreasePercent,
                            ThresholdPercentage = r.ThresholdPercentage,
                            LastNDaysBeforeEvent = r.LastNDaysBeforeEvent,
                            StartDate = r.StartDate,
                            EndDate = r.EndDate,
                            IsActive = r.IsActive
                        }).ToList()
                    }).ToList();

                    result.Add(new EventResponseDto
                    {
                        EventId = ev.Id,
                        Title = ev.Title,
                        Description = ev.Description,
                        CategoryName = ev.Category?.Name ?? "Uncategorized",
                        Venue = ev.Venue,
                        Location = ev.Location,
                        StartDate = ev.StartDate,
                        EndDate = ev.EndDate,
                        TotalCapacity = ev.TotalCapacity,
                        Status = ev.Status.ToString(),
                        Media = media,
                        TicketTypes = ticketDtos
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving events", error = ex.Message });
            }
        }
    }
}