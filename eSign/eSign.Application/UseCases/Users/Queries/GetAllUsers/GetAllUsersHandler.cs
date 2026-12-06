using eSign.Application.Dtos.Users;
using eSign.Application.Mappings;
using eSign.Domain.Interfaces.UserRepository;
using eSign.Domain.ValueObjects.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace eSign.Application.UseCases.Users.Queries.GetAllUsers
{
    public sealed class GetAllUsersHandler
    {
        private readonly IUserRepository _userRepository;

        public GetAllUsersHandler(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<IEnumerable<UserDto>> Handle(CancellationToken cancellationToken)
        {
            var users = await _userRepository.GetAllAsync(cancellationToken);            
            return users.Select(UserMapper.ToDto);
        }
    }
}
