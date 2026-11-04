using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Shared.Common;
namespace Qubell.Application.Services.Abstractions;

public interface IGuestService { Task<ServiceResult<GuestResponse>> GetAsync(string token, CancellationToken ct); }
