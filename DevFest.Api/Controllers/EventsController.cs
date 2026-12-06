using DevFest.Api.Extensions;
using DevFest.Application.Interfaces;
using DevFest.Domain.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevFest.Api.Controllers;

[Authorize]
[Route("events")]
public sealed class EventsController(IEventService events) : BaseController
{
    [HttpGet]
    public Task<IReadOnlyList<EventResponse>> List(CancellationToken ct) =>
        events.ListAsync(User.IsOrganizer(), ct);

    [HttpGet("{id:guid}")]
    public Task<EventResponse> Get(Guid id, CancellationToken ct) =>
        events.GetAsync(id, User.IsOrganizer(), ct);

    [HttpPost]
    [Authorize(Roles = "ORGANIZER")]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await events.CreateAsync(User.UserId(), request, ct));

    [HttpPatch("{id:guid}")]
    [Authorize(Roles = "ORGANIZER")]
    public Task<EventResponse> Update(Guid id, [FromBody] UpdateEventRequest request, CancellationToken ct) =>
        events.UpdateAsync(id, request, ct);

    [HttpPost("{id:guid}/publish")]
    [Authorize(Roles = "ORGANIZER")]
    public Task<EventResponse> Publish(Guid id, CancellationToken ct) => events.PublishAsync(id, ct);
}
