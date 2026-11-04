namespace Qubell.Application.ApiModels.OrderDtos;

public sealed record RunResponse(long Run, int LastNumber, long QueueRevision);
