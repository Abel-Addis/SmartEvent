using SmartEvent.Application.DTOs.Event;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SmartEvent.Application.Interfaces
{
    public interface IEventService
    {
      //  Task<EventResponseDto> CreateEventAsync(EventCreateDto dto,Guid OrganizerId);
      //  Task<EventResponseDto> UpdateEventAsync(EventUpdateDto dto);
      //  Task<TicketTypeResponseDto> AddTicketTypeAsync(Guid eventId, TicketTypeCreateDto dto);
      //  Task<PricingRuleResponseDto> AddPricingRuleAsync(Guid ticketTypeId, PricingRuleCreateDto dto);
      //  Task<bool> PublishEventAsync(Guid eventId);
      //  Task<EventResponseDto> GetEventByIdAsync(Guid eventId);
      //  Task<List<EventResponseDto>> GetOrganizerEventsAsync(Guid organizerId);
      //  Task<TicketTypeResponseDto> UpdateTicketTypeAsync(Guid ticketTypeId, TicketTypeCreateDto dto);

      //  Task<PricingRuleResponseDto> UpdatePricingRuleAsync(Guid ruleId, PricingRuleCreateDto dto);



      ////  Task<decimal> GetCurrentTicketPriceAsync(Guid ticketTypeId);
      //  List<TicketTypeResponseDto> GetDefaultTicketTypes();
      //  public List<PricingRuleResponseDto> GetDefaultPricingRules();

        Task<EventResponseDto> CreateEventAsync(EventCreateDto dto, Guid organizerId);
        Task<EventResponseDto> UpdateEventAsync(EventUpdateDto dto);
        Task<bool> PublishEventAsync(Guid eventId);
        Task<EventResponseDto> GetEventByIdAsync(Guid eventId);
        Task<List<EventResponseDto>> GetOrganizerEventsAsync(Guid organizerId);
        List<TicketTypeResponseDto> GetDefaultTicketTypes();
        List<PricingRuleResponseDto> GetDefaultPricingRules();

    }
}
