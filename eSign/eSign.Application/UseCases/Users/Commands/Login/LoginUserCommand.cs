using MediatR;
using eSign.Application.UseCases.Users.Commands.Login;

namespace eSign.Application.UseCases.Users.Commands.Login;

public sealed class LoginUserCommand : IRequest<LoginUserResult>
{
    public string UserNameOrEmail { get; init; } = default!;
    public string Password { get; init; } = default!;
}
