using ProjectCore.Domain.Exceptions;
using ProjectCore.Domain.Interfaces.TenantRepository;

namespace ProjectCore.Application.UseCases.Tenants.Handlers;

internal static class TenantValidation
{
    public static async Task ValidateParentAsync(
        ITenantRepository tenantRepository,
        Guid? parentId,
        Guid currentTenantId,
        CancellationToken cancellationToken)
    {
        if (!parentId.HasValue)
            return;

        if (parentId.Value == currentTenantId)
            throw new DomainException("Tenant cannot be its own parent.");

        var parent = await tenantRepository.GetByIdAsync(parentId.Value, cancellationToken)
            ?? throw new DomainException($"Parent tenant '{parentId}' not found.");

        if (parent.DeletedAt.HasValue)
            throw new DomainException("Parent tenant is deleted.");
    }
}
