namespace Qubell.Shared.Events;

public sealed record OrderReadyPayload(Guid OrderId, long Revision, int OrderNumber);
