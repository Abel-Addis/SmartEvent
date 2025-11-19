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
    public class TicketTypeService : ITicketTypeService
    {
        private readonly SmartEventDbContext _context;

        public TicketTypeService(SmartEventDbContext context)
        {
            _context = context;
        }

        public async Task<TicketTypeResponseDto> AddTicketTypeAsync(Guid eventId, TicketTypeCreateDto dto)
        {
            var ev = await _context.Events.FirstOrDefaultAsync(e => e.Id == eventId);
            if (ev == null) throw new Exception("Event not found");

            var ticket = new TicketType
            {
                Id = Guid.NewGuid(),
                EventId = ev.Id,
                Name = dto.Name,
                Description = dto.Description,
                BasePrice = dto.BasePrice,
                Quantity = dto.Quantity,
                Sold = 0
            };

            await _context.TicketTypes.AddAsync(ticket);
            await _context.SaveChangesAsync();

            return new TicketTypeResponseDto
            {
                Id = ticket.Id,
                Name = ticket.Name,
                Description = ticket.Description,
                BasePrice = ticket.BasePrice,
                Quantity = ticket.Quantity,
                Sold = ticket.Sold
            };
        }

        public async Task<TicketTypeResponseDto> UpdateTicketTypeAsync(Guid ticketTypeId, TicketTypeCreateDto dto)
        {
            var ticket = await _context.TicketTypes.FirstOrDefaultAsync(t => t.Id == ticketTypeId);
            if (ticket == null) throw new Exception("Ticket type not found");

            ticket.Name = dto.Name;
            ticket.Description = dto.Description;
            ticket.BasePrice = dto.BasePrice;
            ticket.Quantity = dto.Quantity;

            await _context.SaveChangesAsync();

            return new TicketTypeResponseDto
            {
                Id = ticket.Id,
                Name = ticket.Name,
                Description = ticket.Description,
                BasePrice = ticket.BasePrice,
                Quantity = ticket.Quantity,
                Sold = ticket.Sold
            };
        }


        // Activate or Deactivate ticket type
        public async Task<string> SetActiveStatusAsync(Guid ticketTypeId, bool isActive)
        {
            var ticket = await _context.TicketTypes.FirstOrDefaultAsync(t => t.Id == ticketTypeId);
            if (ticket == null) throw new Exception("Ticket type not found");

            ticket.IsActive = isActive;
            await _context.SaveChangesAsync();

            return isActive ? "Ticket type activated successfully." : "Ticket type deactivated successfully.";
        }

        // Remove ticket type
        public async Task<string> RemoveTicketTypeAsync(Guid ticketTypeId)
        {
            var ticket = await _context.TicketTypes.FirstOrDefaultAsync(t => t.Id == ticketTypeId);
            if (ticket == null) throw new Exception("Ticket type not found");

            _context.TicketTypes.Remove(ticket);
            await _context.SaveChangesAsync();

            return "Ticket type removed successfully.";
        }
    }

}
