using System.Security.Claims;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Services;

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;
    public Guid? UserId => Parse(ClaimTypes.NameIdentifier);
    public Guid? SessionId => Parse("session_id");
    public Guid? BranchId => Parse("branch_id");
    public string? Kind => User?.FindFirstValue(ClaimTypes.Role);
    public string IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    private Guid? Parse(string type) => Guid.TryParse(User?.FindFirstValue(type), out var id) ? id : null;
}
