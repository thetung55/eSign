using Microsoft.Extensions.Logging;
using ProjectCore.Application.Common.Configuration;
using ProjectCore.Application.Common.Security;
using ProjectCore.Application.Interfaces;
using ProjectCore.Application.Logging;
using ProjectCore.Application.UseCases.Permissions.Scan;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.Interfaces.PermissionRepository;
using ProjectCore.Domain.Interfaces.UserRepository;
using ProjectCore.Domain.ValueObjects.User;

namespace ProjectCore.Application.UseCases.SeedData;

public sealed class SeedDataHandler(
    ILogger<SeedDataHandler> logger,
    IUserRepository users,
    IPermissionRepository permissions,
    IPermissionScanner scanner,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IAdminSeedConfig config)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var systemId = SystemAccount.Id;
            foreach (var permission in scanner.Scan().DistinctBy(x => (x.Module, x.Action)))
            {
                if (!await permissions.ExistsAsync(permission.Module, permission.Action, cancellationToken))
                    await permissions.AddAsync(new Permission(Guid.NewGuid(), permission.Module, permission.Action, systemId),
                        cancellationToken);
            }

            var userName = new UserName(config.UserName);
            var email = new Email(config.Email);
            var admin = await users.GetByUserNameAsync(userName, cancellationToken);
            if (admin is not null)
            {
                if (admin.Email != email)
                    throw new InvalidOperationException("The configured Host Admin account email does not match.");
                admin.MarkAsSystemAdmin();
            }
            else
            {
                admin = new User(Guid.NewGuid(), userName, email, passwordHasher.Hash(config.Password), systemId);
                admin.MarkAsSystemAdmin();
                if (!string.IsNullOrWhiteSpace(config.FullName))
                    admin.UpdateProfile(new FullName(config.FullName), null, null, null, null, null, systemId);

                await users.AddAsync(admin, cancellationToken);
            }

            await unitOfWork.CommitAsync(cancellationToken);
            logger.LogInformation(LogEvents.BootstrapCompleted, "Host Admin and permission catalog initialized");
        }
        catch (Exception ex)
        {
            logger.LogError(LogEvents.BootstrapFailed, ex, "Host bootstrap failed");
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
