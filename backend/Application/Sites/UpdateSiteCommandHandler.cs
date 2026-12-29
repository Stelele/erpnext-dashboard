using Application.Abstractions;
using Domain.Exceptions;
using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Application.Sites;

public class UpdateSiteCommandHandler(DashboardDbContext db) : ICommandHandler<UpdateSiteCommand>
{
    public async Task Handle(UpdateSiteCommand request, CancellationToken ct)
    {
        var site = await db.Sites.FirstOrDefaultAsync(s => s.Id == request.Id, ct)
            ?? throw new NotFoundException($"Site not found: {request.Id}");

        var urlExists = await db.Sites
            .AnyAsync(s => s.Url == request.Url && s.Id != request.Id, ct);

        if (urlExists)
            throw new DuplicateDomainMemberException($"A site with the url already exists: {request.Url}");

        site.Name = request.Name;
        site.Url = request.Url;
        site.Description = request.Description ?? "";
        site.ApiToken = request.ApiToken ?? "";
        site.UpdatedOn = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);
    }
}
