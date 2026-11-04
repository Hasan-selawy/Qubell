namespace Qubell.Application.Services.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? SessionId { get; }
    Guid? BranchId { get; }
    string? Kind { get; }
    string IpAddress { get; }
}
