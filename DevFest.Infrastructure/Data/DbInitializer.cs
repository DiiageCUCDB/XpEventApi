using DevFest.Domain.Enums;
using DevFest.Infrastructure.Entities;
using DevFest.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DevFest.Infrastructure.Data;

public static class DbInitializer
{
    /// <summary>Applies pending migrations and seeds an organizer when configured (idempotent).</summary>
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        var db = provider.GetRequiredService<AppDbContext>();
        logger.LogInformation("Applying database migrations…");
        await db.Database.MigrateAsync();

        var email = config["Seed:OrganizerEmail"];
        var password = config["Seed:OrganizerPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("No organizer seed configured (Seed:OrganizerEmail/Password)");
            return;
        }

        var users = provider.GetRequiredService<IUserRepository>();
        var normalized = email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(normalized) is not null)
        {
            logger.LogInformation("Organizer {Email} already exists", normalized);
            return;
        }

        var hasher = provider.GetRequiredService<IPasswordHasher>();
        var organizer = new User
        {
            Id = Guid.NewGuid(),
            Email = normalized,
            PasswordHash = await hasher.HashAsync(password),
            DisplayName = config["Seed:OrganizerDisplayName"] ?? "Organizer",
            Roles = [Role.ORGANIZER],
            CreatedAt = DateTimeOffset.UtcNow,
        };

        await users.SaveAsync(organizer);
        logger.LogInformation("Seeded organizer {Email}", organizer.Email);
    }
}
