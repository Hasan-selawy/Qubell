namespace Qubell.Application.ApiModels.OrderDtos;

public sealed record SetNextNumberRequest(long ExpectedRun, int NextNumber);
