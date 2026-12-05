using DatabaseExtensions.Api.Contracts;
using DatabaseExtensions.Application.Modules.Events;
using DatabaseExtensions.Domain.Modules.Events;
using DevFest.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatabaseExtensions.Api.Controllers;

[ApiController]
[Authorize]
[Route("events")]
public sealed class EventsController(
    CreateEvent createEvent,
    UpdateEvent updateEvent,
    PublishEvent publishEvent,
    ListEvents listEvents,
    GetEvent getEvent) : BaseController
{
    [HttpGet]
    public async Task<IReadOnlyList<EventResponse>> List(CancellationToken ct)
    {
        var events = await listEvents.ExecuteAsync(User.IsOrganizer(), ct);
        return events.Select(EventResponse.From).ToList();
    }

    [HttpGet("{id:guid}")]
    public async Task<EventResponse> Get(Guid id, CancellationToken ct)
    {
        var @event = await getEvent.ExecuteAsync(new GetEventQuery(id, User.IsOrganizer()), ct);
        return EventResponse.From(@event);
    }

    [HttpPost]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request,
        CancellationToken ct)
    {
        var @event = await createEvent.ExecuteAsync(new CreateEventCommand(
            User.UserId(), request.Title, request.Description, request.Location,
            request.StartsAt, request.EndsAt, request.XpTarget), ct);
        return StatusCode(StatusCodes.Status201Created, EventResponse.From(@event));
    }

    [HttpPatch("{id:guid}")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<EventResponse> Update(Guid id, [FromBody] UpdateEventRequest request, CancellationToken ct)
    {
        var @event = await updateEvent.ExecuteAsync(new UpdateEventCommand(id, new EventPatch(
            request.Title, request.Description, request.Location,
            request.StartsAt, request.EndsAt, request.XpTarget)), ct);
        return EventResponse.From(@event);
    }

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<EventResponse> Publish(Guid id, CancellationToken ct)
    {
        var @event = await publishEvent.ExecuteAsync(new PublishEventCommand(id), ct);
        return EventResponse.From(@event);
    }
}
