using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SmartEvent.Application.DTOs.Event;
using SmartEvent.Application.Interfaces;
using SmartEvent.Domain.Entities;
using SmartEvent.Infrastructure.Persistence;

namespace SmartEvent.Infrastructure.Services
{
    public class EventCategoryService : IEventCategoryService
    {
        private readonly SmartEventDbContext _context;

        public EventCategoryService(SmartEventDbContext context)
        {
            _context = context;
        }

        public async Task<EventCategoryResponseDto> AddCategoryAsync(EventCategoryCreateDto dto)
        {
            var category = new EventCategory
            {
                Id = Guid.NewGuid(),
                Name = dto.Name,
                Description = dto.Description,
                IsDefault = false,
                CreatedAt = DateTime.UtcNow
            };

            await _context.EventCategories.AddAsync(category);
            await _context.SaveChangesAsync();

            return new EventCategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            };
        }
        public async Task<List<EventCategoryResponseDto>> GetAllCategoriesAsync()
        {
            return await _context.EventCategories
                .Select(c => new EventCategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description
                })
                .ToListAsync(); 
        }
    }
}
