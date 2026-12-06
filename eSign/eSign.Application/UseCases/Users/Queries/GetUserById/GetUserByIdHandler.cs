using MediatR;
using eSign.Application.Dtos.Users;
using eSign.Application.Mappings;
using eSign.Domain.Exceptions;
using eSign.Domain.Interfaces.UserRepository;

namespace eSign.Application.UseCases.Users.Queries.GetUserById;

public sealed class GetUserByIdHandler : IRequestHandler<GetUserByIdQuery, UserDto>
{
    private readonly IUserRepository _userRepository;

    public GetUserByIdHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserDto> Handle(GetUserByIdQuery query, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByIdAsync(query.UserId, cancellationToken)
            ?? throw new UserNotFoundException();

        return UserMapper.ToDto(user);
    }
}
