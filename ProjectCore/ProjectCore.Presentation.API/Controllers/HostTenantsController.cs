using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProjectCore.Domain.Entities;
using ProjectCore.Domain.ValueObjects.User;
using ProjectCore.Infrastructure.Persistence;
using ProjectCore.Presentation.API.Models.Responses;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Authorize(Policy = "HostAdmin")]
[Route("api/host/tenants")]
public sealed class HostTenantsController(ApplicationDbContext master) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var tenants = await master.Tenants.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new HostTenantInfo(x.Id, x.Name, x.ConnectionString != null))
            .ToListAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<HostTenantInfo>>.Ok(tenants));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTenantRequest request, CancellationToken cancellationToken)
    {
        var adminEmail = new Email(request.AdminEmail).Value;
        var adminId = await master.Users.Where(x => x.Email.Value == adminEmail)
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(cancellationToken);
        if (!adminId.HasValue)
            return NotFound(ApiResponse.Fail("No active account found for this email"));

        string? connectionString = null;
        if (!string.IsNullOrWhiteSpace(request.ConnectionString))
        {
            try
            {
                var sql = new SqlConnectionStringBuilder(request.ConnectionString);
                if (string.IsNullOrWhiteSpace(sql.DataSource) || string.IsNullOrWhiteSpace(sql.InitialCatalog))
                    return BadRequest(ApiResponse.Fail("The isolated connection must identify a SQL Server and database"));
                connectionString = sql.ConnectionString;
            }
            catch (ArgumentException)
            {
                return BadRequest(ApiResponse.Fail("Invalid SQL Server connection string"));
            }
        }

        var actorId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var tenant = new Tenant(Guid.NewGuid(), request.Name, actorId, connectionString);
        master.Tenants.Add(tenant);
        master.UserTenants.Add(new UserTenant(adminId.Value, tenant.Id, isTenantAdmin: true));
        await master.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<HostTenantInfo>.Ok(new(tenant.Id, tenant.Name, connectionString is not null)));
    }

    public sealed record CreateTenantRequest(
        [Required, MaxLength(200)] string Name,
        [Required, EmailAddress] string AdminEmail,
        string? ConnectionString);

    public sealed record HostTenantInfo(Guid Id, string Name, bool IsIsolated);
}
