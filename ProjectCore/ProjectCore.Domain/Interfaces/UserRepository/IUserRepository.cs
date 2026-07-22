using ProjectCore.Domain.Entities;
using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Domain.Interfaces.UserRepository;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<User?> GetByUserNameAsync(
        UserName userName,
        CancellationToken cancellationToken = default);

    Task<User?> GetByEmailAsync(
        Email email,
        CancellationToken cancellationToken = default);

    Task<User?> GetByUserNameOrEmailAsync(
        string userNameOrEmail,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        Email email,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByUserNameAsync(
        UserName userName,
        CancellationToken cancellationToken = default);


    Task AddAsync(User user, CancellationToken cancellationToken = default);

    void Update(User user);

    void Remove(User user);
    
    Task<IEnumerable<User>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<(IEnumerable<User> Data, int TotalCount)> GetDataAsync(UserSearch seach, CancellationToken cancellationToken = default);
}
