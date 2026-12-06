using DevFest.Domain.Dto;

namespace DevFest.Application.Interfaces;

public interface IEventService
{
    Task<EventResponse> CreateAsync(Guid createdBy, CreateEventRequest request, CancellationToken ct = default);
    Task<EventResponse> UpdateAsync(Guid id, UpdateEventRequest request, CancellationToken ct = default);
    Task<EventResponse> PublishAsync(Guid id, CancellationToken ct = default);

    /// <summary>Students only see published events; organizers see drafts too.</summary>
    Task<IReadOnlyList<EventResponse>> ListAsync(bool isOrganizer, CancellationToken ct = default);

    /// <summary>A draft looks like "not found" to students: its existence is not leaked.</summary>
    Task<EventResponse> GetAsync(Guid id, bool isOrganizer, CancellationToken ct = default);
}
