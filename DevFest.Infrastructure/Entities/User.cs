using DevFest.Domain.Enums;

namespace DevFest.Infrastructure.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public List<Role> Roles { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
}
