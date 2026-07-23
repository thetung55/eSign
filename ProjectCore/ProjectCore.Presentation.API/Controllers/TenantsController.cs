using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectCore.Application.UseCases.Tenants.Commands;
using ProjectCore.Application.UseCases.Tenants.Queries;
using ProjectCore.Domain.Shared.RequestResponse;
using ProjectCore.Presentation.API.Models.Requests;

namespace ProjectCore.Presentation.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TenantsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TenantsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetTree(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetTenantTreeQuery(), cancellationToken);
        return Ok(new BaseResponse<IReadOnlyList<TenantTreeItemDto>>("TENANT:01000", result));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTenantRequest request, CancellationToken cancellationToken)
    {
        var id = await _mediator.Send(new CreateTenantCommand
        {
            Code = request.Code,
            Name = request.Name,
            ParentId = request.ParentId,
            CreatedBy = CurrentUserId
        }, cancellationToken);

        return Ok(new BaseResponse<Guid>("TENANT:01000", id));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTenantRequest request, CancellationToken cancellationToken)
    {
        await _mediator.Send(new UpdateTenantCommand
        {
            Id = id,
            Code = request.Code,
            Name = request.Name,
            ParentId = request.ParentId,
            UpdatedBy = CurrentUserId
        }, cancellationToken);

        return Ok(new BaseResponse("TENANT:01000"));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new SoftDeleteTenantCommand
        {
            Id = id,
            DeletedBy = CurrentUserId
        }, cancellationToken);

        return Ok(new BaseResponse("TENANT:01000"));
    }

    [HttpPatch("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new RestoreTenantCommand
        {
            Id = id,
            RestoredBy = CurrentUserId
        }, cancellationToken);

        return Ok(new BaseResponse("TENANT:01000"));
    }
}
