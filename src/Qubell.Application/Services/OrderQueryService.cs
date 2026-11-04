using FluentValidation;
using Qubell.Application.ApiModels.OrderDtos;
using Qubell.Application.Mappers;
using Qubell.Application.Services.Abstractions;
using Qubell.Infrastructure.Repositories.Abstractions;
using Qubell.Shared.Common;
namespace Qubell.Application.Services;
public sealed class OrderQueryService(IOrderRepository orders,IAccountRepository accounts,IBranchRepository branches,ICurrentTenant tenant,ICurrentUser current,IValidator<OrderListRequest> validator) : IOrderQueryService
{
    public async Task<ServiceResult<PagedResponse<OrderResponse>>> ListAsync(OrderListRequest request,bool? active,CancellationToken ct)
    {
        if(tenant.RestaurantId is not {} rid || current.Kind is not ("Owner" or "Branch") || current.UserId is not {} uid) {return ServiceResult<PagedResponse<OrderResponse>>.Fail(ErrorType.Forbidden,"auth.forbidden","Access denied.");}
        if(await ServiceValidation.CheckAsync<OrderListRequest,PagedResponse<OrderResponse>>(request,validator,ct) is {} invalid) {return invalid;}
        if(current.Kind=="Owner" && !await accounts.BelongsAsync(uid,rid,ct)) {return ServiceResult<PagedResponse<OrderResponse>>.Fail(ErrorType.NotFound,"restaurant.not_found","Not found.");}
        var bid=current.Kind=="Branch" ? current.BranchId : request.BranchId;
        if((current.Kind=="Branch" && bid is null) || (bid is {} b && await branches.FindAsync(rid,b,false,ct) is null)) {return ServiceResult<PagedResponse<OrderResponse>>.Fail(ErrorType.NotFound,"branch.not_found","Not found.");}
        var items=await orders.ListAsync(rid,bid,active,request.Status,(request.Page-1)*request.PageSize,request.PageSize,ct);
        var count=await orders.CountAsync(rid,bid,active,request.Status,ct);
        return ServiceResult<PagedResponse<OrderResponse>>.Success(new(items.Select(OrderMapper.Map).ToArray(),request.Page,request.PageSize,count));
    }
}
