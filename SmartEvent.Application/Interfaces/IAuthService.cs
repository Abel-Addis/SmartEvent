using SmartEvent.Application.DTOs.Auth;
using SmartEvent.Application.DTOs.Requests;
using SmartEvent.Application.DTOs.Responses;
using System.Threading.Tasks;

namespace SmartEvent.Application.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponse> RegisterAsync(RegisterUserRequest request);
        Task<AuthResponse> LoginAsync(LoginUserRequest request);
        Task<AuthResponse> RegisterOrganizerAsync(RegisterOrganizerRequest request);
        Task SendOtpAsync(SendOtpRequestDto request);
        Task VerifyOtpAsync(VerifyOtpRequestDto request); 
        Task ResetPasswordAsync(ResetPasswordDto request);
    }
}
