namespace Qubell.Application.ApiModels.OrderDtos;

public sealed record OrderResponse(Guid Id, Guid BranchId, long Run, int Number, string Status, long Revision, long QueueSequence, DateTimeOffset CreatedAt, DateTimeOffset? ReadyAt, DateTimeOffset? CollectedAt, DateTimeOffset? CancelledAt);
