using System.Text.Json;
using DatabaseExtensions.Domain.Modules.Events;
using DatabaseExtensions.Domain.Modules.Identity;
using DatabaseExtensions.Domain.Modules.Media;
using DatabaseExtensions.Domain.Modules.Notifications;
using DatabaseExtensions.Domain.Modules.Quests;
using DatabaseExtensions.Domain.Modules.Xp;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DevFest.Infrastructure.Data;

internal static class ConfigHelpers
{
    public static void AsTimestamptz<T>(this PropertyBuilder<T> property) => property.HasColumnType("timestamptz");
}

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private static readonly ValueConverter<List<Role>, string[]> RolesConverter = new(
        roles => roles.Select(r => r.ToString()).ToArray(),
        values => values.Select(Enum.Parse<Role>).ToList());

    private static readonly ValueComparer<List<Role>> RolesComparer = new(
        (a, b) => a != null && b != null && a.SequenceEqual(b),
        roles => roles.Aggregate(0, (hash, role) => HashCode.Combine(hash, role.GetHashCode())),
        roles => roles.ToList());

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("User");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnType("uuid");
        builder.Property(u => u.Email).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.DisplayName).IsRequired();
        builder.Property(u => u.Roles)
            .HasColumnType("text[]")
            .HasConversion(RolesConverter, RolesComparer);
        builder.Property(u => u.CreatedAt).AsTimestamptz();
    }
}

public sealed class EventConfiguration : IEntityTypeConfiguration<EventEntity>
{
    public void Configure(EntityTypeBuilder<EventEntity> builder)
    {
        builder.ToTable("Event");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnType("uuid");
        builder.Property(e => e.Title).IsRequired();
        builder.Property(e => e.StartsAt).AsTimestamptz();
        builder.Property(e => e.EndsAt).AsTimestamptz();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(e => e.CreatedBy).HasColumnType("uuid");
        builder.Property(e => e.CreatedAt).AsTimestamptz();
        builder.HasIndex(e => new { e.Status, e.StartsAt });
    }
}

public sealed class QuestConfiguration : IEntityTypeConfiguration<Quest>
{
    public void Configure(EntityTypeBuilder<Quest> builder)
    {
        builder.ToTable("Quest");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).HasColumnType("uuid");
        builder.Property(q => q.EventId).HasColumnType("uuid");
        builder.Property(q => q.Title).IsRequired();
        builder.Property(q => q.Deadline).AsTimestamptz();
        builder.Property(q => q.CreatedAt).AsTimestamptz();
        builder.HasIndex(q => q.EventId);
    }
}

public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submission");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnType("uuid");
        builder.Property(s => s.UserId).HasColumnType("uuid");
        builder.Property(s => s.QuestId).HasColumnType("uuid");
        builder.Property(s => s.EventId).HasColumnType("uuid");
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(s => s.MediaIds).HasColumnType("uuid[]");
        builder.Property(s => s.ReviewedBy).HasColumnType("uuid");
        builder.Property(s => s.SubmittedAt).AsTimestamptz();
        builder.Property(s => s.ReviewedAt).AsTimestamptz();
        builder.HasIndex(s => new { s.UserId, s.QuestId });
        builder.HasIndex(s => new { s.EventId, s.Status });
    }
}

public sealed class XpBarConfiguration : IEntityTypeConfiguration<XpBar>
{
    public void Configure(EntityTypeBuilder<XpBar> builder)
    {
        builder.ToTable("XpBar");
        builder.HasKey(b => b.EventId);
        builder.Property(b => b.EventId).HasColumnType("uuid");
        builder.Property(b => b.Title).IsRequired();
    }
}

public sealed class XpTransactionConfiguration : IEntityTypeConfiguration<XpTransaction>
{
    public void Configure(EntityTypeBuilder<XpTransaction> builder)
    {
        builder.ToTable("XpTransaction");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnType("uuid");
        builder.Property(t => t.UserId).HasColumnType("uuid");
        builder.Property(t => t.EventId).HasColumnType("uuid");
        builder.Property(t => t.Reason).IsRequired();
        builder.Property(t => t.SourceType).HasConversion<string>().HasMaxLength(32);
        builder.Property(t => t.SourceId).HasColumnType("uuid");
        builder.Property(t => t.AwardedBy).HasColumnType("uuid");
        builder.Property(t => t.CreatedAt).AsTimestamptz();
        builder.HasIndex(t => new { t.SourceType, t.SourceId }).IsUnique();
        builder.HasIndex(t => new { t.EventId, t.UserId });
    }
}

public sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.ToTable("MediaFile");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnType("uuid");
        builder.Property(m => m.OwnerId).HasColumnType("uuid");
        builder.Property(m => m.ObjectKey).IsRequired();
        builder.HasIndex(m => m.ObjectKey).IsUnique();
        builder.Property(m => m.OriginalName).IsRequired();
        builder.Property(m => m.ContentType).IsRequired();
        builder.Property(m => m.Kind).HasConversion<string>().HasMaxLength(32);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(m => m.CreatedAt).AsTimestamptz();
        builder.Property(m => m.ConfirmedAt).AsTimestamptz();
        builder.HasIndex(m => m.OwnerId);
    }
}

public sealed class DeviceTokenConfiguration : IEntityTypeConfiguration<DeviceToken>
{
    public void Configure(EntityTypeBuilder<DeviceToken> builder)
    {
        builder.ToTable("DeviceToken");
        builder.HasKey(d => d.Token);
        builder.Property(d => d.UserId).HasColumnType("uuid");
        builder.Property(d => d.Platform).HasConversion<string>().HasMaxLength(32);
        builder.Property(d => d.UpdatedAt).AsTimestamptz();
        builder.HasIndex(d => d.UserId);
    }
}

public sealed class UserNotificationConfiguration : IEntityTypeConfiguration<UserNotification>
{
    private static readonly ValueConverter<Dictionary<string, string>, string> DataConverter = new(
        data => JsonSerializer.Serialize(data, (JsonSerializerOptions?)null),
        json => JsonSerializer.Deserialize<Dictionary<string, string>>(json, (JsonSerializerOptions?)null)
                ?? new Dictionary<string, string>());

    public void Configure(EntityTypeBuilder<UserNotification> builder)
    {
        builder.ToTable("Notification");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnType("uuid");
        builder.Property(n => n.UserId).HasColumnType("uuid");
        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(32);
        builder.Property(n => n.Title).IsRequired();
        builder.Property(n => n.Body).IsRequired();
        builder.Property(n => n.Data).HasColumnType("jsonb").HasConversion(DataConverter);
        builder.Property(n => n.CreatedAt).AsTimestamptz();
        builder.Property(n => n.ReadAt).AsTimestamptz();
        builder.HasIndex(n => new { n.UserId, n.CreatedAt });
        builder.HasIndex(n => new { n.UserId, n.ReadAt });
    }
}

public sealed class ScheduledAnnouncementConfiguration : IEntityTypeConfiguration<ScheduledAnnouncement>
{
    public void Configure(EntityTypeBuilder<ScheduledAnnouncement> builder)
    {
        builder.ToTable("ScheduledAnnouncement");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnType("uuid");
        builder.Property(a => a.EventId).HasColumnType("uuid");
        builder.Property(a => a.Title).IsRequired();
        builder.Property(a => a.Body).IsRequired();
        builder.Property(a => a.SendAt).AsTimestamptz();
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(a => a.CreatedBy).HasColumnType("uuid");
        builder.Property(a => a.CreatedAt).AsTimestamptz();
        builder.Property(a => a.SentAt).AsTimestamptz();
        builder.HasIndex(a => new { a.Status, a.SendAt });
    }
}

public sealed class ReminderDispatchConfiguration : IEntityTypeConfiguration<ReminderDispatch>
{
    public void Configure(EntityTypeBuilder<ReminderDispatch> builder)
    {
        builder.ToTable("ReminderDispatch");
        builder.HasKey(r => r.Key);
        builder.Property(r => r.SentAt).AsTimestamptz();
    }
}
