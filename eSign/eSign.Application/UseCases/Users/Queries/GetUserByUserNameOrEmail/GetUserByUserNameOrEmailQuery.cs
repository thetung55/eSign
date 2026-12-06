using MediatR;
using eSign.Application.Dtos.Users;

namespace eSign.Application.UseCases.Users.Queries.GetUserByUserNameOrEmail;

public sealed class GetUserByUserNameOrEmailQuery : IRequest<UserDto>
{
    public string UserNameOrEmail { get; init; } = default!;
}
