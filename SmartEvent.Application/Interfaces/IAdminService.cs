using SmartEvent.Application.DTOs.Requests;
using SmartEvent.Application.DTOs.Responses;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SmartEvent.Application.Interfaces
{
    public interface IAdminService
    {
        // Get all pending organizers
        Task<List<OrganizerPendingResponse>> GetPendingOrganizersAsync();

        // Approve a pending organizer
        Task<bool> ApproveOrganizerAsync(Guid organizerId, string? adminNotes = null);

        // Reject a pending organizer
        Task<bool> RejectOrganizerAsync(Guid organizerId, string? adminNotes = null);

        Task<List<UserListResponse>> GetAllUsersAsync(string? role = null, string? status = null);
        Task<List<UserListResponse>> GetAllOrganizersAsync(string? status = null);
        Task<List<UserListResponse>> SearchUsersAsync(UserSearchRequest request);
        Task<OrganizerDetailResponse> GetOrganizerDetailAsync(Guid id);
        Task<AuthResponse> UpdateUserStatusAsync(UpdateUserStatusRequest request);

    }
}
