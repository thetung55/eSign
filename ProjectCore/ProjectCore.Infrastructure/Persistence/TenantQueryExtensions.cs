using ProjectCore.Domain.Abstractions;

namespace ProjectCore.Infrastructure.Persistence;

public static class TenantQueryExtensions
{
    public static IQueryable<T> ForTenant<T>(this IQueryable<T> query, Guid? tenantId)
        where T : class, ITenantScoped
    {
        if (!tenantId.HasValue)
        {
            return query.Where(x => false);
        }

        return query.Where(x => x.TenantId == tenantId.Value);
    }
}
