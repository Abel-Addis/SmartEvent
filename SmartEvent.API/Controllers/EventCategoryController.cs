using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartEvent.Application.DTOs.Event;
using SmartEvent.Application.Interfaces;
using System.Threading.Tasks;

namespace SmartEvent.API.Controllers
{
    [ApiController]
    [Route("api/event-categories")]
    public class EventCategoryController : ControllerBase
    {
        private readonly IEventCategoryService _categoryService;

        public EventCategoryController(IEventCategoryService categoryService)
        {
            _categoryService = categoryService;
        }


        // ================= ADD CATEGORY (ADMIN ONLY) =================
        [HttpPost("add-category")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> AddCategory([FromBody] EventCategoryCreateDto dto)
        {
            var category = await _categoryService.AddCategoryAsync(dto);
            return Ok(category);
        }

        // ================= GET ALL CATEGORIES =================
        [HttpGet("get-all-categories")]
        //[Authorize(Roles = "Organizer,SuperAdmin")] // Organizers & admins can view
        [AllowAnonymous]
        public async Task<IActionResult> GetAllCategories()
        {
            var categories = await _categoryService.GetAllCategoriesAsync();
            return Ok(categories);
        }

   
    }
}
