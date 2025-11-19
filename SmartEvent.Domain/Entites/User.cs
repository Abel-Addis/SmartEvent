using SmartEvent.Domain.Common;
using SmartEvent.Domain.Enums;
using System;

namespace SmartEvent.Domain.Entities
{
    public class User : BaseEntity
    {
        // Common fields
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public UserRole Role { get; set; }
        public UserStatus Status { get; set; } = UserStatus.Pending;


        // OTP fields
        public string? OtpCode { get; set; }
        public DateTime? OtpExpiration { get; set; }
        public bool? IsOtpUsed { get; set; }

        // Navigation to profile 
        public OrganizerProfile? OrganizerProfile { get; set; }
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    }
}
