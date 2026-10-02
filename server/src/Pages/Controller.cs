using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Orchestration;
using StepWise.Server;
using StepWise.Services;

namespace StepWise.Server.Controllers;

[ApiController]
public class PagesController(
    StepWiseDbContext db,
    PageService pages,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService auth,
    DocService docs) : ControllerBase {

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages", Name = "PageListByOrg")]
    public async Task<ActionResult<IEnumerable<PageDto>>> ListByOrg(int orgId) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var results = await db.Pages.Where(page => page.OrgId == orgId)
            .Include(page => page.CurrentPublication).OrderByRank().ToListAsync();
        return results.Select(PageDto.FromEntity).ToList();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/{workspaceId:int}/pages", Name = "PageListByOrgAndWorkspace")]
    public async Task<ActionResult<IEnumerable<PageDto>>> ListByOrgAndWorkspace(int orgId, int workspaceId) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var results = await db.Pages.Where(page => page.OrgId == orgId && page.WorkspaceId == workspaceId)
            .Include(page => page.CurrentPublication).OrderByRank().ToListAsync();
        return results.Select(PageDto.FromEntity).ToList();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}", Name = "PageGet")]
    public async Task<ActionResult<PageDto>> Get(int orgId, Guid pageId) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Read)).Succeeded) return Forbid();
        return PageDto.FromEntity(page);
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/{workspaceId:int}/pages", Name = "PageCreate")]
    [ProducesResponseType(typeof(PageDto), 201)]
    public async Task<ActionResult<PageDto>> Create(int orgId, int workspaceId, [Required] PageCreateDto dto) {
        if (!await IsAuthorized(orgId, PageOperations.Create)) return Forbid();
        var workspace = await db.Workspaces.SingleOrDefaultAsync(candidate => candidate.OrgId == orgId && candidate.Id == workspaceId);
        if (workspace is null) return NotFound("Workspace not found.");

        Page? parent = null;
        if (dto.ParentId is Guid parentId) {
            parent = await db.Pages.SingleOrDefaultAsync(candidate =>
                candidate.OrgId == orgId && candidate.WorkspaceId == workspaceId && candidate.Id == parentId);
            if (parent is null) return NotFound("Parent page not found.");
        }

        var userId = Guid.Parse(userManager.GetUserId(User)!);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var containerId = parent?.ItemContainerId ?? workspace.PageContainerId;
        var page = new Page {
            ParentId = parent?.Id,
            AuthorId = userId,
            OrgId = orgId,
            Workspace = workspace,
            Name = dto.Name,
            Rank = await db.NextRankAsync(db.Pages, containerId),
            RankContainerId = containerId,
            ItemContainer = new(),
            Doc = await docs.CreateDoc(orgId, userId, workspace.Id),
            Workflow = dto.IsRunbook ? CreateWorkflow(orgId, userId, dto.Name) : null,
        };
        db.Pages.Add(page);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return CreatedAtAction(nameof(Get), new { orgId, pageId = page.Id }, PageDto.FromEntity(page));
    }

    [HttpPut("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}", Name = "PageUpdate")]
    public async Task<ActionResult<PageDto>> Update(int orgId, Guid pageId, [Required] PageUpdateDto dto, CancellationToken cancellationToken) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Update)).Succeeded) return Forbid();
        if (dto.Name is not null) page.Name = dto.Name;
        await db.SaveChangesAsync(cancellationToken);
        await pages.IndexPage(page, cancellationToken: cancellationToken);
        return PageDto.FromEntity(page);
    }

    [HttpDelete("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}", Name = "PageDelete")]
    public async Task<IActionResult> Delete(int orgId, Guid pageId, CancellationToken cancellationToken) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Delete)).Succeeded) return Forbid();
        await pages.Delete(page, cancellationToken);
        return Ok();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}/path", Name = "PagePath")]
    public async Task<ActionResult<object>> GetPath(int orgId, Guid pageId) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        return await db.Pages.Ancestors(pageId,
            ancestor => ancestor.OrgId == orgId && ancestor.WorkspaceId == page.WorkspaceId);
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}/move", Name = "PageMove")]
    public async Task<ActionResult<PageDto>> Move(int orgId, Guid pageId, [Required] PageMoveDto dto) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Update)).Succeeded) return Forbid();
        var target = await db.Pages.SingleOrDefaultAsync(candidate =>
            candidate.Id == dto.TargetId && candidate.WorkspaceId == page.WorkspaceId && candidate.OrgId == page.OrgId);
        if (target is null) return NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var ancestors = await db.Pages.Ancestors(target.Id,
            ancestor => ancestor.OrgId == page.OrgId && ancestor.WorkspaceId == page.WorkspaceId);
        if (ancestors.Any(ancestor => ancestor.Id == page.Id)) return BadRequest("Cannot move to a child.");

        switch (dto.Operation) {
            case PageMoveOp.InsertInto:
                if (ancestors.Count > 2) return BadRequest("Cannot move more than three levels deep.");
                page.ParentId = target.Id;
                page.RankContainerId = target.ItemContainerId;
                page.Rank = await db.NextRankAsync(db.Pages, page.RankContainerId);
                break;
            case PageMoveOp.InsertAfter:
                page.ParentId = target.ParentId;
                page.RankContainerId = target.RankContainerId;
                page.Rank = await db.RankAfterAsync(db.Pages, target.RankContainerId, target);
                break;
            case PageMoveOp.InsertBefore:
                page.ParentId = target.ParentId;
                page.RankContainerId = target.RankContainerId;
                page.Rank = await db.RankBeforeAsync(db.Pages, target.RankContainerId, target);
                break;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return PageDto.FromEntity(page);
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}/publish", Name = "PagePublish")]
    public async Task<ActionResult<PagePublicationDto>> Publish(int orgId, Guid pageId, CancellationToken cancellationToken) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Update)).Succeeded) return Forbid();
        try {
            return PagePublicationDto.FromEntity(await pages.Publish(page, User.GetId(), cancellationToken));
        } catch (InvalidOperationException exception) {
            return BadRequest(exception.Message);
        }
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}/execute", Name = "PageExecute")]
    public async Task<ActionResult<RunbookExecutionDto>> Execute(int orgId, Guid pageId, CancellationToken cancellationToken) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var page = await FindPage(orgId, pageId);
        if (page is null) return NotFound();
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Update)).Succeeded) return Forbid();
        if (page.WorkflowId is null) return BadRequest("Documents cannot be executed.");
        try {
            return RunbookExecutionDto.FromEntity(await pages.Execute(page, cancellationToken));
        } catch (InvalidOperationException exception) {
            return BadRequest(exception.Message);
        }
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbook-executions/{executionId:Guid}", Name = "RunbookExecutionGet")]
    public async Task<ActionResult<RunbookExecutionDto>> GetRunbookExecution(int orgId, Guid executionId) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        var execution = await db.RunbookExecutions
            .Where(candidate => candidate.Id == executionId && candidate.OrgId == orgId &&
                candidate.Run.OrgId == orgId && candidate.Page!.OrgId == orgId)
            .Include(candidate => candidate.Publication)
            .Include(candidate => candidate.Run).ThenInclude(run => run.Author)
            .FirstOrDefaultAsync();
        return execution is null ? NotFound() : RunbookExecutionDto.FromEntity(execution);
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/{pageId:Guid}/executions", Name = "RunbookExecutionList")]
    public async Task<ActionResult<List<RunbookExecutionDto>>> ListRunbookExecutions(int orgId, Guid pageId) {
        if (!await IsAuthorized(orgId, PageOperations.List)) return Forbid();
        if (await FindPage(orgId, pageId) is null) return NotFound();
        var executions = await db.RunbookExecutions.Where(execution => execution.OrgId == orgId && execution.PageId == pageId)
            .Include(execution => execution.Publication)
            .Include(execution => execution.Run).ThenInclude(run => run.Author)
            .OrderByDescending(execution => execution.CreatedAt).ToListAsync();
        return executions.Select(RunbookExecutionDto.FromEntity).ToList();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/pages/search", Name = "PageSearch")]
    public Task<List<PageFtsDto>> Search(int orgId, [Required, FromQuery] string search, CancellationToken cancellationToken) =>
        pages.Search(orgId, search, cancellationToken);

    private Task<Page?> FindPage(int orgId, Guid pageId) => db.Pages
        .Include(page => page.CurrentPublication)
        .SingleOrDefaultAsync(page => page.OrgId == orgId && page.Id == pageId);

    private async Task<bool> IsAuthorized(int orgId, IAuthorizationRequirement requirement) =>
        (await auth.AuthorizeAsync(User, new OrgKey(orgId), requirement)).Succeeded;

    private static Workflow CreateWorkflow(int orgId, Guid authorId, string name) => new() {
        OrgId = orgId,
        AuthorId = authorId,
        Name = name,
        Revisions = [new() {
            OrgId = orgId,
            AuthorId = authorId,
            Name = name,
            Definition = new() { StartAt = null },
        }],
    };
}
