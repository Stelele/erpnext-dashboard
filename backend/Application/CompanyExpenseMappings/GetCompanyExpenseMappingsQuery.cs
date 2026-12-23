using Application.Abstractions;
using Application.Caching;
using Application.DTOs;
using Application.Users;
using Infrastructure.Models;
using Shared.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.CompanyExpenseMappings;

[Cache(DurationMinutes = 10, KeyPrefix = "expense_mappings")]
public record GetCompanyExpenseMappingsQuery(Guid CompanyId) : IQuery<List<CompanyExpenseMappingResponse>>;

internal class GetCompanyExpenseMappingsQueryHandler(DashboardDbContext db, IUserContext userContext) : IQueryHandler<GetCompanyExpenseMappingsQuery, List<CompanyExpenseMappingResponse>>
{
    public async Task<List<CompanyExpenseMappingResponse>> Handle(GetCompanyExpenseMappingsQuery request, CancellationToken ct)
    {
        if (!userContext.IsAdmin && !userContext.HasCompany(request.CompanyId))
            return [];

        return await db.CompanyExpenseMappings
            .Include(m => m.ExpenseType)
            .Where(m => m.CompanyId == request.CompanyId)
            .Select(m => CompanyExpenseMappingResponse.FromDomain(m, m.ExpenseType.Name))
            .ToListAsync(ct);
    }
}
