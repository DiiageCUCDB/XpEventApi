using DevFest.Domain.Enums;

namespace DevFest.Infrastructure.Entities;

public class DeviceToken
{
    public string Token { get; set; } = null!;
    public Guid UserId { get; set; }
    public DevicePlatform Platform { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public bool IsOrganizer { get; set; }
}
