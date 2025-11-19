namespace SmartEvent.Application.DTOs.Requests
{
    public class LoginUserRequest
    {
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
    }
}
