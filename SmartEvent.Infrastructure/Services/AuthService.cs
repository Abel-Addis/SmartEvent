using Microsoft.EntityFrameworkCore;
using SmartEvent.Application.DTOs.Auth;
using SmartEvent.Application.DTOs.Requests;
using SmartEvent.Application.DTOs.Responses;
using SmartEvent.Application.Interfaces;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;
using SmartEvent.Infrastructure.Helpers;
using SmartEvent.Infrastructure.Persistence;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly SmartEventDbContext _context;
        private readonly IEmailService _emailService;
        private readonly PasswordHasher _passwordHasher;
        private readonly JwtService _jwtService;

        public AuthService(SmartEventDbContext context, PasswordHasher passwordHasher, JwtService jwtService, IEmailService emailService)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _jwtService = jwtService;
            _emailService = emailService;
        }

        // Attendee registration
        public async Task<AuthResponse> RegisterAsync(RegisterUserRequest request)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
                return new AuthResponse { Success = false, Message = "Email already exists" };

            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                PasswordHash = _passwordHasher.HashPassword(request.Password),
                Role = UserRole.Attendee,
                Status = UserStatus.Active
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            string token = _jwtService.GenerateToken(user);

            return new AuthResponse
            {
                Success = true,
                Message = "Attendee registered successfully",
                Token = token,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.ToString(),
                Status = user.Status.ToString()
            };
        }

        // Organizer registration
        public async Task<AuthResponse> RegisterOrganizerAsync(RegisterOrganizerRequest request)
        {
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
                return new AuthResponse { Success = false, Message = "Email already exists" };

            // Save images locally
            string folderPath = Path.Combine("Uploads", "KYC");
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string frontFileName = $"{Guid.NewGuid()}_front{Path.GetExtension(request.KYCFrontImage.FileName)}";
            string backFileName = $"{Guid.NewGuid()}_back{Path.GetExtension(request.KYCBackImage.FileName)}";

            string frontPath = Path.Combine(folderPath, frontFileName);
            string backPath = Path.Combine(folderPath, backFileName);

            using (var stream = new FileStream(frontPath, FileMode.Create))
            {
                await request.KYCFrontImage.CopyToAsync(stream);
            }
            using (var stream = new FileStream(backPath, FileMode.Create))
            {
                await request.KYCBackImage.CopyToAsync(stream);
            }

            // Create User
            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                PasswordHash = _passwordHasher.HashPassword(request.Password),
                Role = UserRole.Organizer,
                Status = UserStatus.Pending
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Save KYC paths in OrganizerProfile
            var profile = new OrganizerProfile
            {
                UserId = user.Id,
                BusinessName = request.BusinessName,
                BusinessEmail = request.BusinessEmail,
                KYCIdDocument = $"{frontFileName}|{backFileName}" // store both filenames separated by |
            };
            _context.OrganizerProfiles.Add(profile);
            await _context.SaveChangesAsync();

            return new AuthResponse
            {
                Success = true,
                Message = "Organizer registered successfully, pending admin approval",
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.ToString(),
                Status = user.Status.ToString()
            };
        }



        // Login for all
        public async Task<AuthResponse> LoginAsync(LoginUserRequest request)
        {
            var user = await _context.Users
        .Include(u => u.OrganizerProfile)
        .FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
                return new AuthResponse { Success = false, Message = "Invalid email or password" };

            bool validPassword = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash);
            if (!validPassword)
                return new AuthResponse { Success = false, Message = "Invalid email or password" };

            // Only allow login if attendee is active OR organizer is approved
            if ((user.Role == UserRole.Attendee && user.Status != UserStatus.Active) ||
                (user.Role == UserRole.Organizer && (!user.OrganizerProfile.IsVerified || user.Status != UserStatus.Active)))
            {
                return new AuthResponse { Success = false, Message = "User not authorized to login yet" };
            }

            string token = _jwtService.GenerateToken(user);

            return new AuthResponse
            {
                Success = true,
                Message = "Login successful",
                Token = token,
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role.ToString(),
                Status = user.Status.ToString()
            };
        }

       
        public async Task SendOtpAsync(SendOtpRequestDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
                throw new Exception("No user found with this email.");

         
            var otp = new Random().Next(100000, 999999).ToString();

            user.OtpCode = otp;
            user.OtpExpiration = DateTime.UtcNow.AddMinutes(5);
            user.IsOtpUsed = false;

            await _context.SaveChangesAsync();

            var body = $"<p>Your SmartEvent verification code is <strong>{otp}</strong>. It will expire in 5 minutes.</p>";
            await _emailService.SendEmailAsync(request.Email, "SmartEvent Password Reset Code", body);
        }

        
        public async Task VerifyOtpAsync(VerifyOtpRequestDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
                throw new Exception("Invalid email.");

            if (user.OtpCode != request.OtpCode)
                throw new Exception("Invalid OTP code.");

            if (user.OtpExpiration < DateTime.UtcNow)
                throw new Exception("OTP has expired.");

            if (user.IsOtpUsed == true)
                throw new Exception("OTP already used.");

            
            user.IsOtpUsed = true;
            await _context.SaveChangesAsync();
        }

     
        public async Task ResetPasswordAsync(ResetPasswordDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
            if (user == null)
                throw new Exception("User not found.");

            if (user.IsOtpUsed != true)
                throw new Exception("OTP verification required before resetting password.");

            
            var hashedPassword = _passwordHasher.HashPassword(request.NewPassword);
            user.PasswordHash = hashedPassword;

            // Clear OTP info
            user.OtpCode = null;
            user.OtpExpiration = null;
            user.IsOtpUsed = null;

            await _context.SaveChangesAsync();
        }

    }
}
