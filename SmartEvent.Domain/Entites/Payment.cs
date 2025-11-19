using SmartEvent.Domain.Common;
using SmartEvent.Domain.Enums;

namespace SmartEvent.Domain.Entities
{
    public class Payment : BaseEntity
    {
        public Guid BookingId { get; set; }
        public Booking Booking { get; set; } = null!;

        public decimal Amount { get; set; }
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        public string PaymentReference { get; set; } = null!; // Chapa txRef
        public string? ChapaCheckoutUrl { get; set; } // URL for redirection

        // Payer info
        public string PayerName { get; set; } = null!;
        public string PayerEmail { get; set; } = null!;
        public string PayerPhone { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PaidAt { get; set; }
    }
}
