namespace DevFest.Firebase.Models;

public sealed record PushMessage(string Title, string Body, Dictionary<string, string> Data);

public enum PushJobKind
{
    User,
    Topic,
}

public sealed record PushJob(PushJobKind Kind, Guid? UserId, string? Topic, string Title, string Body,
    Dictionary<string, string> Data)
{
    public static PushJob ToUser(Guid userId, string title, string body, Dictionary<string, string> data) =>
        new(PushJobKind.User, userId, null, title, body, data);

    public static PushJob ToTopic(string topic, string title, string body, Dictionary<string, string> data) =>
        new(PushJobKind.Topic, null, topic, title, body, data);
}
