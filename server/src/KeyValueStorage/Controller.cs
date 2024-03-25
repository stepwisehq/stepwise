using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.KeyValueStorage;


namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class VariablesController(
        IOrgAccessor org,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        ILogger<OrgsController> logger,
        HttpContextLinkGenerator linkGen,
        KeyValueService variables) : ControllerBase {
    private readonly IOrgAccessor _org = org;
    private readonly ILogger<OrgsController> _logger = logger;
    private readonly HttpContextLinkGenerator _linkGen = linkGen;
    private readonly UserManager<ApplicationUser> _userM = userManager;
    private readonly IAuthorizationService _auth = authorizationService;
    private readonly KeyValueService _variables = variables;


    [HttpGet("/api/v{apiVersion:apiVersion}/variables", Name="VariableListInOrg")]
    public async Task<ActionResult<List<KeyValueDto>>> ListOrgVariables(CreateKeyValueDto dto)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var variables = await _variables.List(orgId, null, false);

        return variables.Select(s => s.ToDto()).ToList();
    }


    [HttpGet("/api/v{apiVersion:apiVersion}/secrets", Name="SecretListInOrg")]
    public async Task<ActionResult<List<KeyValueDto>>> ListOrgSecrets(CreateKeyValueDto dto)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var variables = await _variables.List(orgId, null, true);

        return variables.Select(s => s.ToDto()).ToList();
    }


    [HttpPost("/api/v{apiVersion:apiVersion}/variables", Name="VariableCreateInOrg")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> CreateOrgVariable([Required]CreateKeyValueDto dto) =>
        await _CreateVariable(dto, null, false);

    [HttpPost("/api/v{apiVersion:apiVersion}/secrets", Name="SecretCreateInOrg")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> CreateOrgSecret([Required]CreateKeyValueDto dto) =>
        await _CreateVariable(dto, null, true);

    [HttpDelete("/api/v{apiVersion:apiVersion}/variables/{name:required}", Name="VariableDeleteInOrg")]
    public async Task<ActionResult<bool>> DeleteOrgVariable([FromRoute]string name)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        await _variables.Delete(orgId, null, name);

        return true;
    }

    private async Task<IActionResult> _CreateVariable(CreateKeyValueDto dto, int? workspaceId, bool encrypt) {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        try {
            var result = dto.Validate();
            if (!result.IsValid) return UnprocessableEntity(new ErrorDto {
                Message = "Validation has failed",
                Code = "ValidationFailed",
                Errors = result.ToDto()
            });

            var variable = await _variables.Create(orgId, workspaceId, dto.Name, dto.Value, encrypt);
            return Created((Uri?)null, variable.ToDto());

        } catch (DbUpdateException ex) {
            if (ex.InnerException is DbException dbEx) {
                if (dbEx.SqlState == "23505")
                    return UnprocessableEntity(new ErrorDto {
                        Message = "Variable exists",
                        Code = "VariableExists",
                        Errors = [
                            new() { Property = "name", Message = "Name must be unique", Code = "DuplicateIdentifier"}
                        ]
                    });
            }
            throw;
        }
    }
}