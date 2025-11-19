using Microsoft.EntityFrameworkCore;
using SmartEvent.Application.DTOs.Booking;
using SmartEvent.Application.Interfaces;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;
using SmartEvent.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Services
{
    public class TicketService : ITicketService
    {
        private readonly SmartEventDbContext _context;
        private readonly IPricingService _pricingService;

        public TicketService(SmartEventDbContext context, IPricingService pricingService)
        {
            _context = context;
            _pricingService = pricingService;
        }

        // Create tickets for a booking
        public async Task<List<Ticket>> CreateTicketsAsync(Booking booking, List<TicketCreateDto> ticketDtos)
        {
            var eventEntity = await _context.Events
                .Include(e => e.TicketTypes)
                .ThenInclude(t => t.PricingRules)
                .FirstOrDefaultAsync(e => e.Id == booking.EventId);

            if (eventEntity == null)
                throw new Exception("Event not found.");

            var tickets = new List<Ticket>();

            var ticketTypeIds = ticketDtos.Select(t => t.TicketTypeId).Distinct().ToList();
            var pricingTasks = ticketTypeIds.ToDictionary(id => id, id => _pricingService.GetCurrentPriceAsync(id));
            await Task.WhenAll(pricingTasks.Values);

            // If booking is for single ticket and no holder info, use booking user
            if (ticketDtos.Count == 1)
            {
                var single = ticketDtos.First();
                if (string.IsNullOrEmpty(single.HolderName))
                {
                    var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == booking.UserId);
                    if (user != null)
                    {
                        single.HolderName = user.FullName;
                        single.HolderPhone = user.PhoneNumber ?? "";
                    }
                }
            }

            foreach (var ticketDto in ticketDtos)
            {
                if (ticketDto.Quantity <= 0)
                    throw new Exception("Ticket quantity must be at least 1.");

                var ticketType = eventEntity.TicketTypes.FirstOrDefault(t => t.Id == ticketDto.TicketTypeId);
                if (ticketType == null)
                    throw new Exception($"Ticket type not found for ID: {ticketDto.TicketTypeId}");

                if (ticketDto.Quantity + ticketType.Sold > ticketType.Quantity)
                    throw new Exception($"Not enough tickets available for '{ticketType.Name}'. Available: {ticketType.Quantity - ticketType.Sold}");

                decimal currentPrice = pricingTasks[ticketType.Id].Result;

                if (ticketDto.Quantity > 1 && string.IsNullOrEmpty(ticketDto.HolderName))
                    throw new Exception("Please provide holder name when booking for others.");

                for (int i = 0; i < ticketDto.Quantity; i++)
                {
                    tickets.Add(new Ticket
                    {
                        Id = Guid.NewGuid(),
                        BookingId = booking.Id,
                        TicketTypeId = ticketDto.TicketTypeId,
                        EventId = booking.EventId,
                        HolderName = ticketDto.HolderName ?? "Self",
                        HolderPhone = ticketDto.HolderPhone ?? "",
                        Price = currentPrice,
                        Status = TicketStatus.Reserved,
                        QrCode = Guid.NewGuid().ToString()
                    });
                }

                ticketType.Sold += ticketDto.Quantity;
            }

            _context.Tickets.AddRange(tickets);
            await _context.SaveChangesAsync();

            return tickets;
        }

        // Get ticket DTOs for a booking
        public async Task<List<TicketViewDto>> GetTicketsForBookingAsync(Booking booking)
        {
            var ticketTypeIds = booking.Tickets.Select(t => t.TicketTypeId).Distinct().ToList();
            var pricingTasks = ticketTypeIds.ToDictionary(id => id, id => _pricingService.GetCurrentPriceAsync(id));
            await Task.WhenAll(pricingTasks.Values);

            var eventEntity = await _context.Events
                .Include(e => e.TicketTypes)
                .FirstOrDefaultAsync(e => e.Id == booking.EventId);

            var ticketsDto = booking.Tickets.Select(t => new TicketViewDto
            {
                TicketId = t.Id,
                TicketTypeName = eventEntity?.TicketTypes.First(x => x.Id == t.TicketTypeId).Name ?? "",
                HolderName = t.HolderName,
                HolderPhone = t.HolderPhone,
                QrCode = t.QrCode,
                Price = pricingTasks[t.TicketTypeId].Result,
                Status = t.Status.ToString()
            }).ToList();

            return ticketsDto;
        }

        // Cancel all tickets in a booking
        public async Task CancelTicketsAsync(Booking booking)
        {
            foreach (var ticket in booking.Tickets)
            {
                var ticketType = await _context.TicketTypes.FirstOrDefaultAsync(t => t.Id == ticket.TicketTypeId);
                if (ticketType != null)
                    ticketType.Sold = Math.Max(0, ticketType.Sold - 1);

                ticket.Status = TicketStatus.Cancelled;
            }

            await _context.SaveChangesAsync();
        }

        // Update tickets status (for future use e.g., after payment or scanning)
        public async Task UpdateTicketsStatusAsync(Guid bookingId, TicketStatus status)
        {
            var tickets = await _context.Tickets
                .Where(t => t.BookingId == bookingId)
                .ToListAsync();

            foreach (var ticket in tickets)
                ticket.Status = status;

            await _context.SaveChangesAsync();
        }
    }
}
