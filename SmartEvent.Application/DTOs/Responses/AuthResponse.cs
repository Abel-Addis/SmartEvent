using SmartEvent.Domain.Enums;
using System;

namespace SmartEvent.Application.DTOs.Responses
{
    public class AuthResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = null!;

        // JWT token if login/register successful
        public string? Token { get; set; }

        // User info returned
        public Guid? UserId { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Role { get; set; }
        public string? Status { get; set; }
        //public UserRole? Role { get; set; }
        //public UserStatus? Status { get; set; }
    }
}
