using DevFest.Application.Modules.Identity;
using DevFest.Domain.Modules.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DevFest.Infrastructure.Data;

public static class DatabaseExtensions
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
        if (await users.FindByEmailAsync(User.NormalizeEmail(email)) is not null)
        {
            logger.LogInformation("Organizer {Email} already exists", email);
            return;
        }

        var hasher = provider.GetRequiredService<IPasswordHasher>();
        var organizer = User.CreateOrganizer(
            Guid.NewGuid(),
            email,
            await hasher.HashAsync(password),
            config["Seed:OrganizerDisplayName"] ?? "Organizer",
            DateTimeOffset.UtcNow);

        await users.SaveAsync(organizer);
        logger.LogInformation("Seeded organizer {Email}", organizer.Email);
    }
}
