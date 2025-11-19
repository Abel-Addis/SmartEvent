using Microsoft.AspNetCore.Http;

namespace SmartEvent.Application.DTOs.Requests
{
    public class RegisterOrganizerRequest
    {
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public string Password { get; set; } = null!;

        // Organizer-specific fields
       // public string KYCIdDocument { get; set; } = null!;
        public string BusinessName { get; set; } = null!;
        public string BusinessEmail { get; set; } = null!;

        // Accept images as IFormFile
        public IFormFile KYCFrontImage { get; set; } = null!;
        public IFormFile KYCBackImage { get; set; } = null!;
    }
}
