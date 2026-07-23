using MediatR;
using Microsoft.Extensions.Logging;
using ProjectCore.Application.Interfaces;
using ProjectCore.Application.Logging;
using ProjectCore.Application.UseCases.Tenants.Commands;
using ProjectCore.Application.UseCases.Tenants.Queries;
using ProjectCore.Domain.Abstractions;
using ProjectCore.Domain.Entities.Tenant;
using ProjectCore.Domain.Exceptions;
using ProjectCore.Domain.Interfaces.TenantRepository;

namespace ProjectCore.Application.UseCases.Tenants.Handlers;

public sealed class CreateTenantHandler : IRequestHandler<CreateTenantCommand, Guid>
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantHierarchyService _hierarchyService;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CreateTenantHandler> _logger;

    public CreateTenantHandler(
        ITenantRepository tenantRepository,
        ITenantHierarchyService hierarchyService,
        IAuditLogWriter auditLogWriter,
        IUnitOfWork unitOfWork,
        ILogger<CreateTenantHandler> logger)
    {
        _tenantRepository = tenantRepository;
        _hierarchyService = hierarchyService;
        _auditLogWriter = auditLogWriter;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Guid> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        if (await _tenantRepository.ExistsByCodeAsync(request.Code, cancellationToken))
            throw new DomainException($"Tenant code '{request.Code}' already exists.");

        await TenantValidation.ValidateParentAsync(
            _tenantRepository,
            request.ParentId,
            Guid.Empty,
            cancellationToken);

        var tenant = new Tenant(
            Guid.NewGuid(),
            request.Code,
            request.Name,
            request.CreatedBy,
            request.ParentId);

        await _tenantRepository.AddAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _hierarchyService.RebuildAsync(cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLogWriter.WriteAsync(
            entityName: nameof(Tenant),
            action: "CREATE",
            performedBy: request.CreatedBy,
            entityId: tenant.Id.ToString(),
            after: new { tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, tenant.Left, tenant.Right, tenant.Level },
            cancellationToken: cancellationToken);

        _logger.LogInformation(LogEvents.TenantCreated,
            "Tenant created. TenantId={TenantId} Code={Code} Name={Name} ParentId={ParentId} CreatedBy={CreatedBy}",
            tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, request.CreatedBy);

        return tenant.Id;
    }
}

public sealed class UpdateTenantHandler : IRequestHandler<UpdateTenantCommand, Unit>
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantHierarchyService _hierarchyService;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateTenantHandler> _logger;

    public UpdateTenantHandler(
        ITenantRepository tenantRepository,
        ITenantHierarchyService hierarchyService,
        IAuditLogWriter auditLogWriter,
        IUnitOfWork unitOfWork,
        ILogger<UpdateTenantHandler> logger)
    {
        _tenantRepository = tenantRepository;
        _hierarchyService = hierarchyService;
        _auditLogWriter = auditLogWriter;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Unit> Handle(UpdateTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await _tenantRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new DomainException($"Tenant '{request.Id}' not found.");

        await TenantValidation.ValidateParentAsync(
            _tenantRepository,
            request.ParentId,
            request.Id,
            cancellationToken);

        var before = new { tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, tenant.Left, tenant.Right, tenant.Level };
        tenant.UpdateDetails(request.Code, request.Name, request.ParentId, request.UpdatedBy);
        _tenantRepository.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _hierarchyService.RebuildAsync(cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLogWriter.WriteAsync(
            entityName: nameof(Tenant),
            action: "UPDATE",
            performedBy: request.UpdatedBy,
            entityId: tenant.Id.ToString(),
            before: before,
            after: new { tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, tenant.Left, tenant.Right, tenant.Level },
            cancellationToken: cancellationToken);

        _logger.LogInformation(LogEvents.TenantUpdated,
            "Tenant updated. TenantId={TenantId} Code={Code} Name={Name} ParentId={ParentId} UpdatedBy={UpdatedBy}",
            tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, request.UpdatedBy);

        return Unit.Value;
    }
}

public sealed class SoftDeleteTenantHandler : IRequestHandler<SoftDeleteTenantCommand, Unit>
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantHierarchyService _hierarchyService;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<SoftDeleteTenantHandler> _logger;

    public SoftDeleteTenantHandler(
        ITenantRepository tenantRepository,
        ITenantHierarchyService hierarchyService,
        IAuditLogWriter auditLogWriter,
        IUnitOfWork unitOfWork,
        ILogger<SoftDeleteTenantHandler> logger)
    {
        _tenantRepository = tenantRepository;
        _hierarchyService = hierarchyService;
        _auditLogWriter = auditLogWriter;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Unit> Handle(SoftDeleteTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await _tenantRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new DomainException($"Tenant '{request.Id}' not found.");

        tenant.MarkDeleted(request.DeletedBy);
        _tenantRepository.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _hierarchyService.RebuildAsync(cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLogWriter.WriteAsync(
            entityName: nameof(Tenant),
            action: "DELETE",
            performedBy: request.DeletedBy,
            entityId: tenant.Id.ToString(),
            after: new { tenant.Id, tenant.Code, tenant.Name, DeletedAt = tenant.DeletedAt },
            cancellationToken: cancellationToken);

        _logger.LogInformation(LogEvents.TenantDeleted,
            "Tenant soft deleted. TenantId={TenantId} DeletedBy={DeletedBy}",
            tenant.Id, request.DeletedBy);

        return Unit.Value;
    }
}

public sealed class RestoreTenantHandler : IRequestHandler<RestoreTenantCommand, Unit>
{
    private readonly ITenantRepository _tenantRepository;
    private readonly ITenantHierarchyService _hierarchyService;
    private readonly IAuditLogWriter _auditLogWriter;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RestoreTenantHandler> _logger;

    public RestoreTenantHandler(
        ITenantRepository tenantRepository,
        ITenantHierarchyService hierarchyService,
        IAuditLogWriter auditLogWriter,
        IUnitOfWork unitOfWork,
        ILogger<RestoreTenantHandler> logger)
    {
        _tenantRepository = tenantRepository;
        _hierarchyService = hierarchyService;
        _auditLogWriter = auditLogWriter;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Unit> Handle(RestoreTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await _tenantRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new DomainException($"Tenant '{request.Id}' not found.");

        tenant.Restore(request.RestoredBy);
        _tenantRepository.Update(tenant);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _hierarchyService.RebuildAsync(cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLogWriter.WriteAsync(
            entityName: nameof(Tenant),
            action: "RESTORE",
            performedBy: request.RestoredBy,
            entityId: tenant.Id.ToString(),
            after: new { tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, tenant.Left, tenant.Right, tenant.Level, tenant.DeletedAt },
            cancellationToken: cancellationToken);

        _logger.LogInformation(LogEvents.TenantRestored,
            "Tenant restored. TenantId={TenantId} RestoredBy={RestoredBy}",
            tenant.Id, request.RestoredBy);

        return Unit.Value;
    }
}

public sealed class GetTenantTreeHandler : IRequestHandler<GetTenantTreeQuery, IReadOnlyList<TenantTreeItemDto>>
{
    private readonly ITenantRepository _tenantRepository;

    public GetTenantTreeHandler(ITenantRepository tenantRepository)
    {
        _tenantRepository = tenantRepository;
    }

    public async Task<IReadOnlyList<TenantTreeItemDto>> Handle(GetTenantTreeQuery request, CancellationToken cancellationToken)
    {
        var tenants = await _tenantRepository.GetTreeAsync(cancellationToken);
        var nodes = tenants.Select(t => new TenantTreeItemDto
        {
            Id = t.Id,
            Code = t.Code,
            Name = t.Name,
            ParentId = t.ParentId,
            Left = t.Left,
            Right = t.Right,
            Level = t.Level,
            IsDeleted = t.DeletedAt.HasValue
        }).ToList();

        var lookup = nodes.ToLookup(x => x.ParentId);
        foreach (var node in nodes)
        {
            node.Children = lookup[node.Id].ToList();
        }

        return lookup[null].ToList();
    }
}
