using SmartEvent.Domain.Common;
using SmartEvent.Domain.Enums;
using System;
using System.Collections.Generic;

namespace SmartEvent.Domain.Entities
{
    public class Event : BaseEntity
    {
        public Guid OrganizerId { get; set; } // FK to OrganizerProfile (User)
        public string Title { get; set; } = null!;
        public string? Description { get; set; }
        public Guid CategoryId { get; set; }
        public string? Venue { get; set; }        // e.g., "Millennium Hall"
        public string? Location { get; set; }     // address or coordinates
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? CoverImageUrl { get; set; } // single cover image for now
        public int TotalCapacity { get; set; } = 0;
        public EventStatus Status { get; set; } = EventStatus.Draft;

        // Navigation properties
        public EventCategory? Category { get; set; }
        public ICollection<TicketType> TicketTypes { get; set; } = new List<TicketType>();
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    }
}
