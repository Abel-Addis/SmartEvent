using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SmartEvent.Application.DTOs.Booking;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;

namespace SmartEvent.Application.Interfaces
{
    public interface ITicketService
    {


        Task<List<Ticket>> CreateTicketsAsync(Booking booking, List<TicketCreateDto> ticketsDto);
        Task<List<TicketViewDto>> GetTicketsForBookingAsync(Booking booking);
        Task CancelTicketsAsync(Booking booking);
        Task UpdateTicketsStatusAsync(Guid bookingId, TicketStatus status);

    }
}
