using Microsoft.EntityFrameworkCore;
using SmartEvent.Application.DTOs.Requests;
using SmartEvent.Application.DTOs.Responses;
using SmartEvent.Application.Interfaces;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;
using SmartEvent.Infrastructure.Persistence;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Services
{
    public class AdminService : IAdminService
    {
        private readonly SmartEventDbContext _context;

        public AdminService(SmartEventDbContext context)
        {
            _context = context;
        }

        // List all pending organizers
        public async Task<List<OrganizerPendingResponse>> GetPendingOrganizersAsync()
        {
            return await _context.Users
                .Where(u => u.Role == UserRole.Organizer && u.Status == UserStatus.Pending)
                .Select(u => new OrganizerPendingResponse
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    BusinessName = u.OrganizerProfile.BusinessName!,
                    BusinessEmail = u.OrganizerProfile.BusinessEmail!,
                    KYCIdDocument = u.OrganizerProfile.KYCIdDocument!
                })
                .ToListAsync();
        }

        // Approve organizer
        public async Task<bool> ApproveOrganizerAsync(Guid organizerId, string? adminNotes = null)
        {

            var user = await _context.Users
                .Include(u => u.OrganizerProfile)
                .FirstOrDefaultAsync(u => u.Id == organizerId && u.Role == UserRole.Organizer);
            if (user == null) return false;

            user.Status = UserStatus.Active;
            user.OrganizerProfile.IsVerified = true;
            if (!string.IsNullOrEmpty(adminNotes))
                user.OrganizerProfile.AdminNotes = adminNotes;
            user.OrganizerProfile.VerificationDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        // Reject organizer
        public async Task<bool> RejectOrganizerAsync(Guid organizerId, string? adminNotes = null)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == organizerId && u.Role == UserRole.Organizer);
            if (user == null) return false;

            user.Status = UserStatus.Inactive;
            user.OrganizerProfile.IsVerified = false;
            if (!string.IsNullOrEmpty(adminNotes))
                user.OrganizerProfile.AdminNotes = adminNotes;
            user.OrganizerProfile.VerificationDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<UserListResponse>> GetAllUsersAsync(string? role = null, string? status = null)
        {
            var query = _context.Users.AsQueryable();

            
            if (!string.IsNullOrEmpty(role) && Enum.TryParse<UserRole>(role, true, out var parsedRole))
                query = query.Where(u => u.Role == parsedRole);

        
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<UserStatus>(status, true, out var parsedStatus))
                query = query.Where(u => u.Status == parsedStatus);

            var users = await query.ToListAsync();

            return users.Select(u => new UserListResponse
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                Role = u.Role.ToString(),
                Status = u.Status.ToString(),
                CreatedAt = u.CreatedAt
            }).ToList();
        }
        public async Task<List<UserListResponse>> GetAllOrganizersAsync(string? status = null)
        {
            var query = _context.Users
                .Where(u => u.Role == UserRole.Organizer)
                .AsQueryable();

            // Filter by status if provided
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<UserStatus>(status, true, out var parsedStatus))
                query = query.Where(u => u.Status == parsedStatus);

            var organizers = await query.ToListAsync();

            return organizers.Select(u => new UserListResponse
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                Role = u.Role.ToString(),
                Status = u.Status.ToString(),
                CreatedAt = u.CreatedAt
            }).ToList();
        }

        public async Task<List<UserListResponse>> SearchUsersAsync(UserSearchRequest request)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(request.FullName))
                query = query.Where(u => u.FullName.Contains(request.FullName));

            if (!string.IsNullOrEmpty(request.Email))
                query = query.Where(u => u.Email.Contains(request.Email));

            if (!string.IsNullOrEmpty(request.PhoneNumber))
                query = query.Where(u => u.PhoneNumber.Contains(request.PhoneNumber));

            if (request.Role.HasValue)
                query = query.Where(u => u.Role == request.Role.Value);

            if (request.Status.HasValue)
                query = query.Where(u => u.Status == request.Status.Value);

            if (request.CreatedFrom.HasValue)
                query = query.Where(u => u.CreatedAt >= request.CreatedFrom.Value);

            if (request.CreatedTo.HasValue)
                query = query.Where(u => u.CreatedAt <= request.CreatedTo.Value);

            return await query
                .Select(u => new UserListResponse
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    Role = u.Role.ToString(),
                    Status = u.Status.ToString(),
                    CreatedAt = u.CreatedAt,
                    //BusinessName = u.BusinessName,
                    //BusinessEmail = u.BusinessEmail,
                    //KYCIdDocument = u.KYCIdDocument,
                    //IsVerified = u.IsVerified,
                    //VerificationDate = u.VerificationDate
                })
                .ToListAsync();
        }

        public async Task<OrganizerDetailResponse?> GetOrganizerDetailAsync(Guid organizerId)
        {
            var organizer = await _context.Users
                .Where(u => u.Id == organizerId && u.Role == UserRole.Organizer)
                .Select(u => new OrganizerDetailResponse
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    BusinessName = u.OrganizerProfile.BusinessName!,
                    BusinessEmail = u.OrganizerProfile.BusinessEmail!,
                    KYCIdDocument = u.OrganizerProfile.KYCIdDocument!,
                    IsVerified = u.OrganizerProfile.IsVerified,
                    VerificationDate = u.OrganizerProfile.VerificationDate,
                    Status = u.Status
                })
                .FirstOrDefaultAsync();

            return organizer;
        }

        public async Task<AuthResponse> UpdateUserStatusAsync(UpdateUserStatusRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.UserId);
            if (user == null)
                return new AuthResponse { Success = false, Message = "User not found" };

            user.Status = request.IsActive ? UserStatus.Active : UserStatus.Inactive;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new AuthResponse
            {
                Success = true,
                Message = $"User status updated to {(request.IsActive ? "Active" : "Inactive")}",
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.ToString(),
                Status = user.Status.ToString()
            };
        }
    }
}
