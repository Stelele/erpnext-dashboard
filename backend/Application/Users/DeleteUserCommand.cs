using Application.Abstractions;
using Shared.Mediator;

namespace Application.Users;

public record DeleteUserCommand(Guid Id) : ICommand<Unit>;
