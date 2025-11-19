using Microsoft.EntityFrameworkCore;
using SmartEvent.Domain.Entities;
using SmartEvent.Domain.Enums;
using SmartEvent.Infrastructure.Helpers;
using SmartEvent.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Seeders
{
    public static class DbSeeder
    {
        public static async Task SeedSuperAdminAsync(SmartEventDbContext context, PasswordHasher hasher)
        {
            try
            {
                // Check if SuperAdmin already exists
                var existingSuperAdmin = await context.Users
                    .FirstOrDefaultAsync(u => u.Role == UserRole.SuperAdmin);

                if (existingSuperAdmin == null)
                {
                    var superAdmin = new User
                    {
                        Id = Guid.NewGuid(),
                        FullName = "System Super Admin",
                        Email = "admin@smartevent.com",
                        PhoneNumber = "0911000000",
                        PasswordHash = hasher.HashPassword("Admin@123"), // default password
                        Role = UserRole.SuperAdmin,
                        Status = UserStatus.Active,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    await context.Users.AddAsync(superAdmin);
                    await context.SaveChangesAsync();

                    Console.WriteLine("SuperAdmin user created successfully.");
                }
                else
                {
                    existingSuperAdmin.UpdatedAt = DateTime.UtcNow;
                    await context.SaveChangesAsync();
                    Console.WriteLine("SuperAdmin user already exists. Updated timestamp.");
                }
            }
            catch (Exception ex)
            {
                // Log the error but don't break the application
                Console.WriteLine($"Warning: Could not seed SuperAdmin user. Error: {ex.Message}");
                // You might want to use proper logging here instead of Console.WriteLine
            }
        }
    }
}