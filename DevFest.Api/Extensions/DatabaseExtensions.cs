using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DevFest.Api.Extensions;

public static class DatabaseExtensions
{
    /// <summary>
    /// Registers <c>AppDbContext</c> (scoped) on PostgreSQL with the <c>DefaultConnection</c> connection string.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The connection string is missing; it is read when the context is first resolved, not at startup.
    /// Set it with the <c>ConnectionStrings__DefaultConnection</c> environment variable.
    /// </exception>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            var connectionString = config.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Connection string missing: set the ConnectionStrings__DefaultConnection environment variable.");
            }

            options.UseNpgsql(connectionString);
            options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        return services;
    }
}
