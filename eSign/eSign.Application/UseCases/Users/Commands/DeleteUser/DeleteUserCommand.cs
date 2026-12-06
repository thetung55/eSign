using MediatR;

namespace eSign.Application.UseCases.Users.Commands.DeleteUser;

public sealed class DeleteUserCommand : IRequest<Unit>
{
    public Guid Id { get; init; }
}
