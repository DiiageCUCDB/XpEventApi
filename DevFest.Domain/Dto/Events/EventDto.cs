using System.ComponentModel.DataAnnotations;

namespace DevFest.Domain.Dto;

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
    DateTimeOffset CreatedAt);
