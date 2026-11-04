using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Qubell.Application.ApiModels.AuthDtos;
using Qubell.Application.Services.Abstractions;
namespace Qubell.API.Controllers.V1;
public sealed class AuthController(IAuthService auth) : BaseApiController
{
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct) => ApiResponse(await auth.LoginAsync(request, ct));
    [HttpPost("2fa/verify")]
    public async Task<IActionResult> Verify(TwoFactorRequest request, CancellationToken ct) => ApiResponse(await auth.VerifyAsync(request, ct));
    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct) => ApiResponse(await auth.LogoutAsync(ct));
    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) => ApiResponse(await auth.MeAsync(ct));
}
