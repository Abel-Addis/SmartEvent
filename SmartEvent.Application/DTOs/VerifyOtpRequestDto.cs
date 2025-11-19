namespace SmartEvent.Application.DTOs.Auth
{
    public class VerifyOtpRequestDto
    {
        public string Email { get; set; } = null!;
        public string OtpCode { get; set; } = null!;
    }
}
