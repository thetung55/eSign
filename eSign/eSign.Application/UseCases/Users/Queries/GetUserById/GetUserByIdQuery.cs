using MediatR;
using eSign.Application.Dtos.Users;

namespace eSign.Application.UseCases.Users.Queries.GetUserById;

public sealed class GetUserByIdQuery : IRequest<UserDto>
{
    public Guid UserId { get; init; }
}
