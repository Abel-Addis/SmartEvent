using SmartEvent.Domain.Common;
using System;

namespace SmartEvent.Domain.Entities
{
    public class TicketScanLog : BaseEntity
    {
        public Guid TicketId { get; set; }
        public DateTime ScannedAt { get; set; } = DateTime.UtcNow;
        public string ScannedBy { get; set; } // Gate staff or system identifier
        public string Location { get; set; } // Optional gate/location info

        public Ticket Ticket { get; set; }
    }
}
