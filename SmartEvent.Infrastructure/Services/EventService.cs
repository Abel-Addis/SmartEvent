using Microsoft.EntityFrameworkCore;
using SmartEvent.Application.DTOs.Event;
using SmartEvent.Application.Interfaces;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;
using SmartEvent.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Services
{
    public class EventService : IEventService
    {
        private readonly SmartEventDbContext _context;
        private readonly IPricingService _pricingService;

        public EventService(SmartEventDbContext context, IPricingService pricingService)
        {
            _context = context;
            _pricingService = pricingService;
        }

        public async Task<EventResponseDto> CreateEventAsync(EventCreateDto dto, Guid organizerId)
        {
            var categoryExists = await _context.EventCategories.AnyAsync(c => c.Id == dto.CategoryId);

            if (!categoryExists) 
                throw new Exception("select valid category or select category and try again");
            var ev = new Event
            {
                Id = Guid.NewGuid(),
                OrganizerId = organizerId,
                Title = dto.Title,
                Description = dto.Description,
                CategoryId = dto.CategoryId,
                Venue = dto.Venue,
                Location = dto.Location,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                TotalCapacity = dto.TotalCapacity,
                Status = EventStatus.Draft
            };

            // Directory to store files locally
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "events", ev.Id.ToString());
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            // Save media files and build EventMediaDto
            var media = new EventMediaDto();

            // 1️⃣ Cover image
            if (dto.CoverImage != null)
            {
                var coverFileName = $"cover{Path.GetExtension(dto.CoverImage.FileName)}";
                var coverPath = Path.Combine(uploadDir, coverFileName);
                using var stream = new FileStream(coverPath, FileMode.Create);
                await dto.CoverImage.CopyToAsync(stream);
                media.CoverImage = coverFileName;
            }

            // 2️⃣ Additional images
            media.AdditionalImages = new List<string>();
            if (dto.AdditionalImages?.Any() == true)
            {
                foreach (var file in dto.AdditionalImages)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                    var filePath = Path.Combine(uploadDir, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await file.CopyToAsync(stream);
                    media.AdditionalImages.Add(fileName);
                }
            }

            // 3️⃣ Videos
            media.Videos = new List<string>();
            if (dto.Videos?.Any() == true)
            {
                foreach (var file in dto.Videos)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                    var filePath = Path.Combine(uploadDir, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await file.CopyToAsync(stream);
                    media.Videos.Add(fileName);
                }
            }

            // Serialize media to JSON in CoverImageUrl
            ev.CoverImageUrl = System.Text.Json.JsonSerializer.Serialize(media);

            await _context.Events.AddAsync(ev);
            await _context.SaveChangesAsync();

            return await GetEventByIdAsync(ev.Id);
        }

        public async Task<EventResponseDto> UpdateEventAsync(EventUpdateDto dto)
        {
            var categoryExists = await _context.EventCategories.AnyAsync(c => c.Id == dto.CategoryId);

            if (!categoryExists)
                throw new Exception("select valid category or select category and try again");

            var ev = await _context.Events
                .Include(e => e.TicketTypes)
                .ThenInclude(t => t.PricingRules)
                .FirstOrDefaultAsync(e => e.Id == dto.EventId);

            if (ev == null)
                throw new Exception("Event not found");

            ev.Title = dto.Title;
            ev.Description = dto.Description;
            ev.CategoryId = dto.CategoryId;
            ev.Venue = dto.Venue;
            ev.Location = dto.Location;
            ev.StartDate = dto.StartDate;
            ev.EndDate = dto.EndDate;
            ev.TotalCapacity = dto.TotalCapacity;

            // ------------------------------
            // Handle media files
            // ------------------------------
            var uploadDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "events", ev.Id.ToString());
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            // Deserialize existing media JSON
            EventMediaDto media;
            if (!string.IsNullOrEmpty(ev.CoverImageUrl))
            {
                media = System.Text.Json.JsonSerializer.Deserialize<EventMediaDto>(ev.CoverImageUrl)
                        ?? new EventMediaDto();
            }
            else
            {
                media = new EventMediaDto();
            }

            // Update CoverImage if new one provided
            if (dto.CoverImage != null)
            {
                var coverFileName = $"cover{Path.GetExtension(dto.CoverImage.FileName)}";
                var coverPath = Path.Combine(uploadDir, coverFileName);
                using var stream = new FileStream(coverPath, FileMode.Create);
                await dto.CoverImage.CopyToAsync(stream);
                media.CoverImage = coverFileName;
            }

            // Update AdditionalImages if provided
            if (dto.AdditionalImages?.Any() == true)
            {
                media.AdditionalImages ??= new List<string>();
                foreach (var file in dto.AdditionalImages)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                    var filePath = Path.Combine(uploadDir, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await file.CopyToAsync(stream);
                    media.AdditionalImages.Add(fileName);
                }
            }

            // Update Videos if provided
            if (dto.Videos?.Any() == true)
            {
                media.Videos ??= new List<string>();
                foreach (var file in dto.Videos)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                    var filePath = Path.Combine(uploadDir, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await file.CopyToAsync(stream);
                    media.Videos.Add(fileName);
                }
            }

            // Serialize media back to CoverImageUrl
            ev.CoverImageUrl = System.Text.Json.JsonSerializer.Serialize(media);

            await _context.SaveChangesAsync();

            return await GetEventByIdAsync(ev.Id);
        }

        public async Task<bool> PublishEventAsync(Guid eventId)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == eventId);
            if (ev == null) throw new Exception("Event not found");

            ev.Status = EventStatus.Published;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<EventResponseDto> GetEventByIdAsync(Guid eventId)
        {
            var ev = await _context.Events
                .Include(e => e.TicketTypes)
                .ThenInclude(t => t.PricingRules)
                .Include(e => e.Category)
                .FirstOrDefaultAsync(e => e.Id == eventId);

            if (ev == null)
                throw new Exception("Event not found");

            return await MapEventToDtoAsync(ev);
        }

        public async Task<List<EventResponseDto>> GetOrganizerEventsAsync(Guid organizerId)
        {
            var events = await _context.Events
                .Where(e => e.OrganizerId == organizerId)
                .Include(e => e.TicketTypes)
                .ThenInclude(t => t.PricingRules)
                .Include(e => e.Category)
                .ToListAsync();

            var result = new List<EventResponseDto>();
            foreach (var ev in events)
                result.Add(await MapEventToDtoAsync(ev));

            return result;
        }

        public List<TicketTypeResponseDto> GetDefaultTicketTypes() => new()
        {
            new TicketTypeResponseDto { Name = "Regular", Description = "Standard ticket", BasePrice = 0 },
            new TicketTypeResponseDto { Name = "VIP", Description = "Premium access", BasePrice = 0 },
            new TicketTypeResponseDto { Name = "VVIP", Description = "Exclusive access", BasePrice = 0 }
        };

        public List<PricingRuleResponseDto> GetDefaultPricingRules() => new()
        {
            new PricingRuleResponseDto { RuleType = PricingRuleType.EarlyBird, Description = "Discount for early buyers (20% off before event start)", DiscountPercent = 20 },
            new PricingRuleResponseDto { RuleType = PricingRuleType.LastMinute, Description = "Discount for last-minute buyers (15% off in final 2 days)", LastNDaysBeforeEvent = 2, DiscountPercent = 15 },
            new PricingRuleResponseDto { RuleType = PricingRuleType.DemandBased, Description = "Increase price after 80% sold (+10%)", ThresholdPercentage = 80, PriceIncreasePercent = 10 }
        };

        #region Mappers 
        private async Task<EventResponseDto> MapEventToDtoAsync(Event ev)
        {
            var ticketDtos = new List<TicketTypeResponseDto>();
            foreach (var t in ev.TicketTypes)
                ticketDtos.Add(await MapTicketTypeToDtoAsync(t));

            // Deserialize JSON to Media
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

            return new EventResponseDto
            {
                EventId = ev.Id,
                Title = ev.Title,
                Description = ev.Description,
                CategoryName = ev.Category?.Name ?? "",
                Venue = ev.Venue,
                Location = ev.Location,
                StartDate = ev.StartDate,
                EndDate = ev.EndDate,
                TotalCapacity = ev.TotalCapacity,
                Status = ev.Status.ToString(),
                Media = media,  // only Media now
                TicketTypes = ticketDtos
            };
        }

        private async Task<TicketTypeResponseDto> MapTicketTypeToDtoAsync(TicketType t)
        {
            decimal currentPrice = await _pricingService.GetCurrentPriceAsync(t.Id);
            return new TicketTypeResponseDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                BasePrice = t.BasePrice,
                Quantity = t.Quantity,
                Sold = t.Sold,
                CurrentPrice = currentPrice,
                PricingRules = t.PricingRules.Select(r => new PricingRuleResponseDto
                {
                    Id = r.Id,
                    RuleType = r.RuleType,
                    Description = r.Description,
                    StartDate = r.StartDate,
                    EndDate = r.EndDate,
                    DiscountPercent = r.DiscountPercent,
                    LastNDaysBeforeEvent = r.LastNDaysBeforeEvent,
                    ThresholdPercentage = r.ThresholdPercentage,
                    PriceIncreasePercent = r.PriceIncreasePercent,
                    IsActive = r.IsActive
                }).ToList()
            };
        }
        #endregion
    }
}
