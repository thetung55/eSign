using MediatR;
using Microsoft.Extensions.Logging;
using ProjectCore.Application.Common.Security;
using ProjectCore.Application.Logging;
using ProjectCore.Domain.Exceptions;
using ProjectCore.Domain.Interfaces.UserRepository;

namespace ProjectCore.Application.UseCases.Users.Commands.Login;

public sealed class LoginUserHandler : IRequestHandler<LoginUserCommand, LoginUserResult>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<LoginUserHandler> _logger;

    public LoginUserHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ILogger<LoginUserHandler> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<LoginUserResult> Handle(LoginUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUserNameOrEmailAsync(command.UserNameOrEmail, cancellationToken);

        if (user is null || !_passwordHasher.Verify(user.PasswordHash, command.Password))
        {
            _logger.LogWarning(LogEvents.AuthLoginFailed,
                "Login failed. Identifier={Identifier}",
                command.UserNameOrEmail);
            throw new InvalidLoginException();
        }

        _logger.LogInformation(LogEvents.AuthLoginSuccess,
            "Credentials validated. UserId={UserId} UserName={UserName}", user.Id, user.UserName);

        return new LoginUserResult
        {
            UserId      = user.Id,
            UserName    = user.UserName.ToString(),
            Email       = user.Email.ToString(),
            IsSystemAdmin = user.IsSystemAdmin,
        };
    }
}
