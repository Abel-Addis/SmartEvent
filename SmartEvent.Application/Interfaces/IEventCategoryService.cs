using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SmartEvent.Application.DTOs.Event;

namespace SmartEvent.Application.Interfaces
{
    public interface IEventCategoryService
    {
        Task<EventCategoryResponseDto> AddCategoryAsync(EventCategoryCreateDto dto);

        Task<List<EventCategoryResponseDto>> GetAllCategoriesAsync();
    }
}
