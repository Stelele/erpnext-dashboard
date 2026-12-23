using Application.Abstractions;
using Application.Caching;
using Application.DTOs;
using Infrastructure.Models;
using Shared.Mediator;
using Microsoft.EntityFrameworkCore;

namespace Application.ExpenseTypes;

[Cache(DurationMinutes = 10, KeyPrefix = "expense_types")]
public record GetExpenseTypesQuery : IQuery<List<ExpenseTypeResponse>>;

internal class GetExpenseTypesQueryHandler(DashboardDbContext db) : IQueryHandler<GetExpenseTypesQuery, List<ExpenseTypeResponse>>
{
    public async Task<List<ExpenseTypeResponse>> Handle(GetExpenseTypesQuery request, CancellationToken ct)
    {
        return await db.ExpenseTypes
            .OrderBy(e => e.Name)
            .Select(e => ExpenseTypeResponse.FromDomain(e))
            .ToListAsync(ct);
    }
}
