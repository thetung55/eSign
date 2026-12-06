using MediatR;
using Microsoft.Extensions.Logging;
using eSign.Application.Interfaces;
using eSign.Application.Logging;
using eSign.Domain.Exceptions;
using eSign.Domain.Interfaces.UserRepository;

namespace eSign.Application.UseCases.Users.Commands.DeleteUser;

public sealed class DeleteUserHandler : IRequestHandler<DeleteUserCommand, Unit>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DeleteUserHandler> _logger;

    public DeleteUserHandler(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ILogger<DeleteUserHandler> logger)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Unit> Handle(DeleteUserCommand command, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new UserNotFoundException();

        var userName = user.UserName.ToString();
        _userRepository.Remove(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(LogEvents.UserDeleted,
            "User deleted. UserId={UserId} UserName={UserName}",
            command.Id, userName);

        return Unit.Value;
    }
}
