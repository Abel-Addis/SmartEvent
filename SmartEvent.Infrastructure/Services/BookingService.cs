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
    public class BookingService : IBookingService
    {
        private readonly SmartEventDbContext _context;
        private readonly IPricingService _pricingService;
        private readonly ITicketService _ticketService;

        public BookingService(
            SmartEventDbContext context,
            IPricingService pricingService,
            ITicketService ticketService)
        {
            _context = context;
            _pricingService = pricingService;
            _ticketService = ticketService;
        }

        public async Task<BookingResultDto> CreateBookingAsync(BookingCreateDto dto)
        {
            var eventEntity = await _context.Events
                .Include(e => e.TicketTypes)
                .ThenInclude(t => t.PricingRules)
                .FirstOrDefaultAsync(e => e.Id == dto.EventId);

            if (eventEntity == null)
                throw new Exception("Event not found.");

            if (eventEntity.Status != EventStatus.Published)
                throw new Exception("Event is not available for booking.");

            bool existingBooking = await _context.Bookings.AnyAsync(b =>
                b.EventId == dto.EventId &&
                b.UserId == dto.UserId &&
                (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed));

            if (existingBooking)
                throw new Exception("You already have an active booking for this event.");

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                EventId = dto.EventId,
                UserId = dto.UserId,
                BookingDate = DateTime.UtcNow,
                Status = BookingStatus.Pending,
                TotalAmount = 0
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // Delegate ticket creation to TicketService
            var tickets = await _ticketService.CreateTicketsAsync(booking, dto.Tickets);

            booking.TotalAmount = tickets.Sum(t => t.Price);
            await _context.SaveChangesAsync();

            // Note: Confirmation after payment will be handled in PaymentService.VerifyPaymentAsync

            return new BookingResultDto
            {
                BookingId = booking.Id,
                BookingDate = booking.BookingDate,
                TotalAmount = booking.TotalAmount,
                Tickets = tickets.Select(t => new TicketViewDto
                {
                    TicketId = t.Id,
                    TicketTypeName = eventEntity.TicketTypes.First(x => x.Id == t.TicketTypeId).Name,
                    HolderName = t.HolderName,
                    HolderPhone = t.HolderPhone,
                    Price = t.Price,
                    Status = t.Status.ToString(),
                    QrCode = t.QrCode
                }).ToList()
            };
        }

        public async Task<List<BookingSummaryDto>> GetUserBookingsAsync(Guid userId)
        {
            var bookings = await _context.Bookings
                .Include(b => b.Event)
                .ThenInclude(e => e.TicketTypes)
                .Include(b => b.Tickets)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            var result = new List<BookingSummaryDto>();

            foreach (var booking in bookings)
            {
                var ticketsDto = await _ticketService.GetTicketsForBookingAsync(booking);

                result.Add(new BookingSummaryDto
                {
                    BookingId = booking.Id,
                    EventTitle = booking.Event.Title,
                    BookingDate = booking.BookingDate,
                    TotalAmount = ticketsDto.Sum(t => t.Price),
                    Status = booking.Status.ToString(),
                    IsFreeEvent = ticketsDto.Sum(t => t.Price) == 0,
                    Tickets = ticketsDto
                });
            }

            return result;
        }

        public async Task<BookingSummaryDto?> GetBookingByIdAsync(Guid bookingId)
        {
            var booking = await _context.Bookings
                .Include(b => b.Event)
                .ThenInclude(e => e.TicketTypes)
                .Include(b => b.Tickets)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return null;

            var ticketsDto = await _ticketService.GetTicketsForBookingAsync(booking);

            return new BookingSummaryDto
            {
                BookingId = booking.Id,
                EventTitle = booking.Event.Title,
                BookingDate = booking.BookingDate,
                TotalAmount = ticketsDto.Sum(t => t.Price),
                Status = booking.Status.ToString(),
                IsFreeEvent = ticketsDto.Sum(t => t.Price) == 0,
                Tickets = ticketsDto
            };
        }

        public async Task<bool> CancelBookingAsync(Guid bookingId, Guid userId)
        {
            var booking = await _context.Bookings
                .Include(b => b.Tickets)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);

            if (booking == null)
                throw new Exception("Booking not found.");

            if (booking.Status == BookingStatus.Confirmed)
                throw new Exception("Confirmed bookings cannot be cancelled. Please request refund support.");

            if (booking.Status == BookingStatus.Cancelled)
                return true;

            booking.Status = BookingStatus.Cancelled;

            await _ticketService.CancelTicketsAsync(booking);

            await _context.SaveChangesAsync();
            return true;
        }
    }
}
