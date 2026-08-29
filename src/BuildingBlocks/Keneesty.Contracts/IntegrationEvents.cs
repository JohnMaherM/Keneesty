namespace Keneesty.Contracts;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAtUtc { get; }
}

public abstract record IntegrationEvent(Guid EventId, DateTimeOffset OccurredAtUtc) : IIntegrationEvent;

public sealed record ChurchActivationRequested(Guid EventId, DateTimeOffset OccurredAtUtc, Guid RequestId, Guid ChurchDirectoryId)
    : IntegrationEvent(EventId, OccurredAtUtc);
public sealed record ChurchActivationApproved(Guid EventId, DateTimeOffset OccurredAtUtc, Guid RequestId, string HostingModel)
    : IntegrationEvent(EventId, OccurredAtUtc);
public sealed record TenantProvisioned(Guid EventId, DateTimeOffset OccurredAtUtc, Guid RequestId, Guid TenantId)
    : IntegrationEvent(EventId, OccurredAtUtc);
public sealed record ActivationConfirmed(Guid EventId, DateTimeOffset OccurredAtUtc, Guid RequestId, Guid TenantId)
    : IntegrationEvent(EventId, OccurredAtUtc);
public sealed record NotificationRequested(Guid EventId, DateTimeOffset OccurredAtUtc, string TemplateCode, string RecipientReference)
    : IntegrationEvent(EventId, OccurredAtUtc);
