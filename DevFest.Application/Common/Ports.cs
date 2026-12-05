using DatabaseExtensions.Domain.Common;

namespace DatabaseExtensions.Application.Common;

/// <summary>Publishes domain events to in-process handlers (swap for a broker without touching use cases).</summary>
public interface IEventPublisher
{
    Task PublishAsync(IReadOnlyCollection<DomainEvent> events, CancellationToken ct = default);
}

public interface IDomainEventHandler
{
    Type EventType { get; }
    Task HandleAsync(DomainEvent domainEvent, CancellationToken ct = default);
}

public abstract class DomainEventHandler<TEvent> : IDomainEventHandler where TEvent : DomainEvent
{
    public Type EventType => typeof(TEvent);

    public abstract Task HandleAsync(TEvent domainEvent, CancellationToken ct = default);

    Task IDomainEventHandler.HandleAsync(DomainEvent domainEvent, CancellationToken ct) =>
        HandleAsync((TEvent)domainEvent, ct);
}

public sealed record RateLimitRule(int Capacity, double RefillPerSecond);

public sealed record RateLimitResult(bool Allowed, int RetryAfterSeconds);

public interface IRateLimiter
{
    Task<RateLimitResult> ConsumeAsync(string key, RateLimitRule rule, CancellationToken ct = default);
}

/// <summary>Minimal service result used by the API to translate business outcomes into HTTP codes.</summary>
public enum ResultStatus
{
    Ok,
    Created,
    NotFound,
    Conflict,
    Invalid,
}

public class ServiceResult
{
    protected ServiceResult(ResultStatus status, string? error)
    {
        Status = status;
        Error = error;
    }

    public ResultStatus Status { get; }
    public string? Error { get; }
    public bool IsSuccess => Status is ResultStatus.Ok or ResultStatus.Created;

    public static ServiceResult Ok() => new(ResultStatus.Ok, null);
    public static ServiceResult NotFound(string error) => new(ResultStatus.NotFound, error);
    public static ServiceResult Conflict(string error) => new(ResultStatus.Conflict, error);
    public static ServiceResult Invalid(string error) => new(ResultStatus.Invalid, error);
}

public sealed class ServiceResult<T> : ServiceResult
{
    private ServiceResult(ResultStatus status, T? value, string? error) : base(status, error) => Value = value;

    public T? Value { get; }

    public static ServiceResult<T> Ok(T value) => new(ResultStatus.Ok, value, null);
    public static ServiceResult<T> Created(T value) => new(ResultStatus.Created, value, null);
    public static new ServiceResult<T> NotFound(string error) => new(ResultStatus.NotFound, default, error);
    public static new ServiceResult<T> Conflict(string error) => new(ResultStatus.Conflict, default, error);
    public static new ServiceResult<T> Invalid(string error) => new(ResultStatus.Invalid, default, error);
}
