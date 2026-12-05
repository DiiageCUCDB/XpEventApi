using System.ComponentModel.DataAnnotations;
using DatabaseExtensions.Domain.Modules.Events;

namespace DatabaseExtensions.Api.Contracts;

public sealed record CreateEventRequest(
    [Required, MinLength(1), MaxLength(120)] string Title,
    [MaxLength(2000)] string? Description,
    [MaxLength(200)] string? Location,
    [Required] DateTimeOffset StartsAt,
    [Required] DateTimeOffset EndsAt,
    [Range(1, 1000)] int XpTarget);

public sealed record UpdateEventRequest(
    [MinLength(1), MaxLength(120)] string? Title,
    [MaxLength(2000)] string? Description,
    [MaxLength(200)] string? Location,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    [Range(1, 1000)] int? XpTarget);

public sealed record EventResponse(
    Guid Id,
    string Title,
    string? Description,
    string? Location,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int XpTarget,
    string Status,
    Guid CreatedBy,
    DateTimeOffset CreatedAt)
{
    public static EventResponse From(EventEntity @event) => new(
        @event.Id, @event.Title, @event.Description, @event.Location, @event.StartsAt, @event.EndsAt,
        @event.XpTarget, @event.Status.ToString(), @event.CreatedBy, @event.CreatedAt);
}
