using Application.Requests;
using Application.DTOs;
using Application.Sites;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Api.Endpoints;

public static class SitesEndpoints
{
    public static WebApplication MapSitesEndpoints(this WebApplication app)
    {
        app.MapDelete("/sites/{id:guid}", async (Guid id, ISender mediator) =>
        {
            await mediator.Send(new DeleteSiteCommand(id));
            return Results.NoContent();
        })
         .WithName("DeleteSite")
         .WithDisplayName("DeleteSite")
         .Produces(StatusCodes.Status204NoContent)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Sites)
         .RequireAuthorization(Permissions.DeleteSites);

        app.MapGet("/sites/{id:guid}", async (Guid id, ISender mediator) =>
        {
            var site = await mediator.Send(new GetSiteByIdQuery(id));
            return site is not null ? Results.Ok(site) : Results.NotFound();
        })
         .WithName("GetSiteById")
         .WithDisplayName("GetSiteById")
         .Produces<SiteResponse>(StatusCodes.Status200OK)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Sites)
         .RequireAuthorization(Permissions.ReadSites);

        app.MapGet("/sites", async (Guid[]? siteIds, ISender mediator) =>
        {
            var sites = await mediator.Send(new GetSitesQuery(siteIds));
            return Results.Ok(sites);
        })
         .WithName("GetAllSites")
         .WithDisplayName("GetAllSites")
         .Produces<List<SiteResponse>>(StatusCodes.Status200OK)
         .WithTags(Tags.Sites)
         .RequireAuthorization(Permissions.ReadSites);

        app.MapPost("/sites", async (CreateSiteRequest request, ISender mediator) =>
        {
            var command = new CreateSiteCommand(request.Name, request.Url, request.Description, request.ApiToken);
            var siteId = await mediator.Send(command);
            return Results.Created($"/sites/{siteId}", new { id = siteId });
        })
         .WithName("CreateSite")
         .WithDisplayName("CreateSite")
         .Accepts<CreateSiteRequest>("application/json")
         .Produces<Guid>(StatusCodes.Status201Created)
         .WithTags(Tags.Sites)
         .RequireAuthorization(Permissions.CreateSites);

        app.MapPut("/sites/{id:guid}", async (Guid id, UpdateSiteRequest request, ISender mediator) =>
        {
            var command = new UpdateSiteCommand(id, request.Name, request.Url, request.Description, request.ApiToken);
            await mediator.Send(command);
            return Results.NoContent();
        })
         .WithName("UpdateSite")
         .WithDisplayName("UpdateSite")
         .Accepts<UpdateSiteRequest>("application/json")
         .Produces(StatusCodes.Status204NoContent)
         .Produces(StatusCodes.Status400BadRequest)
         .Produces(StatusCodes.Status404NotFound)
         .Produces(StatusCodes.Status409Conflict)
         .WithTags(Tags.Sites)
         .RequireAuthorization(Permissions.UpdateSites);

        app.MapGet("/sites/{siteId:guid}/logo", async (
            Guid siteId,
            string? company,
            ISender mediator) =>
        {
            if (string.IsNullOrEmpty(company))
                return Results.NotFound();

            var logo = await mediator.Send(new GetCompanyLogoQuery(siteId, company));
            return logo is not null ? Results.Ok(logo) : Results.NotFound();
        })
         .WithName("GetCompanyLogo")
         .WithDisplayName("GetCompanyLogo")
         .Produces<LogoResponse>(StatusCodes.Status200OK)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Sites)
         .RequireAuthorization(Permissions.ReadSites);

        return app;
    }
}
