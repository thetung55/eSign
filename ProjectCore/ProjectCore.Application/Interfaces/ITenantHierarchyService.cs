namespace ProjectCore.Application.Interfaces;

public interface ITenantHierarchyService
{
    Task RebuildAsync(CancellationToken cancellationToken = default);
}
