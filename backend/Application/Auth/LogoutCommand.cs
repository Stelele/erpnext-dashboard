using Application.Abstractions;
using Shared.Mediator;

namespace Application.Auth;

public record LogoutCommand(string Token) : ICommand<Unit>;
