using DevFest.Domain.Modules.Events;
using DevFest.Domain.Modules.Identity;
using DevFest.Domain.Modules.Media;
using DevFest.Domain.Modules.Notifications;
using DevFest.Domain.Modules.Quests;
using DevFest.Domain.Modules.Xp;
using DevFest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DevFest.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<EventEntity> Events => Set<EventEntity>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<XpBar> XpBars => Set<XpBar>();
    public DbSet<XpTransaction> XpTransactions => Set<XpTransaction>();
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<UserNotification> Notifications => Set<UserNotification>();
    public DbSet<ScheduledAnnouncement> ScheduledAnnouncements => Set<ScheduledAnnouncement>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
        configurationBuilder.Properties<DateTimeOffset?>().HaveConversion<NullableUtcDateTimeOffsetConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}
