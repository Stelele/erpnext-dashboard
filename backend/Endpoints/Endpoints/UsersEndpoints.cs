using Application.Requests;
using Application.DTOs;
using Application.Users;
using Shared.Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Api.Endpoints;

public static class UsersEndpoints
{
    public static WebApplication MapUsersEndpoints(this WebApplication app)
    {
        app.MapGet("/users/{id}", async (Guid id, ISender mediator) =>
        {
            var user = await mediator.Send(new GetUserByIdQuery(id));
            return user is not null ? Results.Ok(user) : Results.NotFound();
        })
         .WithName("GetUserById")
         .WithDisplayName("GetUserById")
         .Produces<UserResponse>(StatusCodes.Status200OK)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.ReadUsers);

        app.MapGet("/users", async (Guid[]? ids, ISender mediator) =>
        {
            var users = await mediator.Send(new GetUsersQuery(ids));
            return Results.Ok(users);
        })
         .WithName("GetUsers")
         .Produces<List<UserResponse>>(StatusCodes.Status200OK)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.ReadUsers);

        app.MapPost("/users", async (CreateUserRequest request, ISender mediator) =>
        {
            var command = new CreateUserCommand(request.Name, request.Email, request.Role, request.Companies);
            var userId = await mediator.Send(command);
            return Results.Created($"/users/{userId}", new { Id = userId });
        })
         .WithName("CreateUser")
         .WithDisplayName("CreateUser")
         .Accepts<CreateUserRequest>("application/json")
         .Produces<Guid>(StatusCodes.Status201Created)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.CreateUsers);

        app.MapPatch("/users/{id}/role", async (Guid id, UpdateUserRoleRequest request, ISender mediator) =>
        {
            await mediator.Send(new UpdateUserRoleCommand(id, request.Role));
            return Results.NoContent();
        })
         .WithName("UpdateUserRole")
         .WithDisplayName("UpdateUserRole")
         .Accepts<UpdateUserRoleRequest>("application/json")
         .Produces(StatusCodes.Status204NoContent)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.UpdateUsers);

        app.MapDelete("/users/{id}", async (Guid id, ISender mediator) =>
        {
            await mediator.Send(new DeleteUserCommand(id));
            return Results.NoContent();
        })
         .WithName("DeleteUser")
         .WithDisplayName("DeleteUser")
         .Produces(StatusCodes.Status204NoContent)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.DeleteUsers);

        app.MapPost("/users/{userId}/companies/{companyId}", async (Guid userId, Guid companyId, ISender mediator) =>
        {
            await mediator.Send(new AddUserToCompanyCommand(userId, companyId));
            return Results.NoContent();
        })
         .WithName("AddUserToCompany")
         .WithDisplayName("AddUserToCompany")
         .Produces(StatusCodes.Status204NoContent)
         .Produces(StatusCodes.Status404NotFound)
         .Produces(StatusCodes.Status409Conflict)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.UpdateUsers);

        app.MapDelete("/users/{userId}/companies/{companyId}", async (Guid userId, Guid companyId, ISender mediator) =>
        {
            await mediator.Send(new RemoveUserFromCompanyCommand(userId, companyId));
            return Results.NoContent();
        })
         .WithName("RemoveUserFromCompany")
         .WithDisplayName("RemoveUserFromCompany")
         .Produces(StatusCodes.Status204NoContent)
         .Produces(StatusCodes.Status404NotFound)
         .WithTags(Tags.Users)
         .RequireAuthorization(Permissions.UpdateUsers);

        return app;
    }
}
