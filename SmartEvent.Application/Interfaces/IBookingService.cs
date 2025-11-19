using SmartEvent.Application.DTOs.Booking;
using SmartEvent.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SmartEvent.Application.Interfaces
{
    public interface IBookingService
    {
        Task<BookingResultDto> CreateBookingAsync(BookingCreateDto dto);
        Task<List<BookingSummaryDto>> GetUserBookingsAsync(Guid userId);
        Task<BookingSummaryDto?> GetBookingByIdAsync(Guid bookingId);
        Task<bool> CancelBookingAsync(Guid bookingId, Guid userId);
    }
}
