using DatabaseExtensions.Application.Common;
using DatabaseExtensions.Application.Modules.Events;
using DatabaseExtensions.Application.Modules.Identity;
using DatabaseExtensions.Application.Modules.Media;
using DatabaseExtensions.Application.Modules.Notifications;
using DatabaseExtensions.Application.Modules.Quests;
using DatabaseExtensions.Application.Modules.Xp;

namespace DevFest.Api.Extensions;

public static class ApplicationInjection
{
    /// <summary>Registers use cases and domain-event handlers (all scoped: they depend on the request DbContext).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // identity
        services.AddScoped<SessionService>();
        services.AddScoped<Register>();
        services.AddScoped<Login>();
        services.AddScoped<RefreshSession>();
        services.AddScoped<Logout>();
        services.AddScoped<GetCurrentUser>();

        // events
        services.AddScoped<CreateEvent>();
        services.AddScoped<UpdateEvent>();
        services.AddScoped<PublishEvent>();
        services.AddScoped<ListEvents>();
        services.AddScoped<GetEvent>();
        services.AddScoped<EventExists>();
        services.AddScoped<FilterPublishedEvents>();

        // quests
        services.AddScoped<CreateQuest>();
        services.AddScoped<ListEventQuests>();
        services.AddScoped<ListEventSubmissions>();
        services.AddScoped<SubmitDeliverable>();
        services.AddScoped<ReviewSubmission>();
        services.AddScoped<FindQuestsDueSoon>();
        services.AddScoped<FindActiveSubmitters>();

        // xp
        services.AddScoped<AwardXp>();
        services.AddScoped<GetXpProgress>();
        services.AddScoped<UpsertXpBar>();
        services.AddScoped<GetLeaderboard>();

        // media
        services.AddScoped<RequestUpload>();
        services.AddScoped<ConfirmUpload>();
        services.AddScoped<GetDownloadUrl>();
        services.AddScoped<VerifyOwnedMedia>();

        // notifications
        services.AddScoped<RegisterDevice>();
        services.AddScoped<UnregisterDevice>();
        services.AddScoped<NotifyUser>();
        services.AddScoped<DeliverPush>();
        services.AddScoped<SendAnnouncement>();
        services.AddScoped<ListNotifications>();
        services.AddScoped<MarkNotificationRead>();
        services.AddScoped<MarkAllNotificationsRead>();
        services.AddScoped<ScheduleAnnouncement>();
        services.AddScoped<ListScheduledAnnouncements>();
        services.AddScoped<CancelScheduledAnnouncement>();
        services.AddScoped<DispatchDueAnnouncements>();
        services.AddScoped<SendDeadlineReminders>();
        services.AddScoped<RunReminderTick>();

        AddHandler<EventCreatedXpHandler>(services);
        AddHandler<EventUpdatedXpHandler>(services);
        AddHandler<SubmissionValidatedXpHandler>(services);
        AddHandler<XpAwardedNotificationHandler>(services);
        AddHandler<SubmissionRejectedNotificationHandler>(services);
        AddHandler<EventPublishedNotificationHandler>(services);

        return services;
    }

    private static void AddHandler<THandler>(IServiceCollection services) where THandler : class, IDomainEventHandler
    {
        services.AddScoped<THandler>();
        services.AddScoped<IDomainEventHandler>(sp => sp.GetRequiredService<THandler>());
    }
}
