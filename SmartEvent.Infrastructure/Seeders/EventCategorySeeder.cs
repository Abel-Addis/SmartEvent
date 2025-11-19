using SmartEvent.Infrastructure.Persistence;
using SmartEvent.Domain.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartEvent.Infrastructure.Seeders
{
    public static class EventCategorySeeder
    {
        public static async Task SeedAsync(SmartEventDbContext context)
        {
            if (!context.EventCategories.Any())
            {
                var defaults = new[]
                {
                    new EventCategory { Name = "Music", Description = "Music and concerts", IsDefault = true, CreatedAt = DateTime.UtcNow },
                    new EventCategory { Name = "Conference", Description = "Business and tech conferences", IsDefault = true, CreatedAt = DateTime.UtcNow },
                    new EventCategory { Name = "Sports", Description = "Sporting events", IsDefault = true, CreatedAt = DateTime.UtcNow },
                    new EventCategory { Name = "Workshop", Description = "Training and workshops", IsDefault = true, CreatedAt = DateTime.UtcNow },
                    new EventCategory { Name = "Festival", Description = "Festivals and fairs", IsDefault = true, CreatedAt = DateTime.UtcNow }
                };
                await context.EventCategories.AddRangeAsync(defaults);
                await context.SaveChangesAsync();
            }
        }
    }
}
