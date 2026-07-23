using Microsoft.EntityFrameworkCore;
using ProjectCore.Application.Interfaces;
using ProjectCore.Domain.Entities.Tenant;

namespace ProjectCore.Infrastructure.Persistence;

public sealed class TenantHierarchyService : ITenantHierarchyService
{
    private readonly ApplicationDbContext _context;

    public TenantHierarchyService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task RebuildAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await _context.Tenants
            .IgnoreQueryFilters()
            .OrderBy(x => x.ParentId)
            .ThenBy(x => x.Code)
            .ToListAsync(cancellationToken);

        var roots = tenants.Where(x => x.ParentId == null).ToList();
        var index = 1;

        foreach (var root in roots)
        {
            index = Assign(root, tenants, index, 0);
        }
    }

    private int Assign(Tenant node, List<Tenant> all, int index, int level)
    {
        node.SetHierarchy(index++, 0, level, node.CreatedBy);
        var children = all.Where(x => x.ParentId == node.Id).ToList();
        foreach (var child in children)
        {
            index = Assign(child, all, index, level + 1);
        }

        node.SetHierarchy(node.Left, index++, level, node.CreatedBy);
        return index;
    }
}
