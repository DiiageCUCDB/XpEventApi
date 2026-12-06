namespace DevFest.Redis.Models;

public enum RotateStatus
{
    Ok,
    Reused,
    Unknown,
}

public sealed record RotateResult(RotateStatus Status, Guid UserId, Guid FamilyId);
