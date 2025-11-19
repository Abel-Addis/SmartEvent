// SmartEvent.Application/DTOs/Requests/UpdateUserStatusRequest.cs
namespace SmartEvent.Application.DTOs.Requests
{
    public class UpdateUserStatusRequest
    {
        public Guid UserId { get; set; }
        public bool IsActive { get; set; } // true = Active, false = Inactive
    }
}
