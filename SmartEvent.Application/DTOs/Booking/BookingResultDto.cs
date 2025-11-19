using System;
using System.Collections.Generic;

namespace SmartEvent.Application.DTOs.Booking
{
    public class BookingResultDto
    {
        public Guid BookingId { get; set; }
        public string Message { get; set; } = "Booking created successfully.";
        public DateTime BookingDate { get; set; }
        public decimal TotalAmount { get; set; }
        public List<TicketViewDto> Tickets { get; set; } = new List<TicketViewDto>();
    }
}
