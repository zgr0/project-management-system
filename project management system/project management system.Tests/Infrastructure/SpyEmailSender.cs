using project_management_system.Services;

namespace project_management_system.Tests.Infrastructure;

/// <summary>Thread-safe spy — records all emails sent during a test.</summary>
public sealed class SpyEmailSender : IEmailSender
{
    private readonly List<SentEmail> _sent = new();

    public IReadOnlyList<SentEmail> SentEmails
    {
        get { lock (_sent) return _sent.ToList(); }
    }

    public Task SendAsync(string to, string subject, string htmlBody)
    {
        lock (_sent) _sent.Add(new SentEmail(to, subject, htmlBody));
        return Task.CompletedTask;
    }

    public void Clear() { lock (_sent) _sent.Clear(); }
}

public record SentEmail(string To, string Subject, string Body);
