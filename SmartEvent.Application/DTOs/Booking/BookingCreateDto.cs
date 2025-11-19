using System;
using System.Collections.Generic;

namespace SmartEvent.Application.DTOs.Booking
{
    public class BookingCreateDto
    {
        public Guid EventId { get; set; }
        public Guid UserId { get; set; }

        // List of tickets (for self or others)
        public List<TicketCreateDto> Tickets { get; set; } = new List<TicketCreateDto>();
    }
}
