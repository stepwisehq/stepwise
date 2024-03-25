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


    [HttpGet("/api/v{apiVersion:apiVersion}/kv", Name="KeyValueList")]
    public async Task<ActionResult<List<KeyValueDto>>> List([FromQuery]KeyValueType? type)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var variables = await _variables.List(orgId, null, type);

        return variables.Select(s => s.ToDto()).ToList();
    }


    [HttpPost("/api/v{apiVersion:apiVersion}/kv", Name="KeyValueCreate")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> Create([Required]CreateKeyValueDto dto) =>
        await _CreateVariable(dto);

    [HttpDelete("/api/v{apiVersion:apiVersion}/kv", Name="KeyValueDelete")]
    public async Task<ActionResult<bool>> Delete([Required, FromBody]DeleteKeyValueDto dto)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        await _variables.Delete(orgId, null, dto.Name, dto.Type);

        return true;
    }

    private async Task<IActionResult> _CreateVariable(CreateKeyValueDto dto) {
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

            var variable = await _variables.Create(orgId, null, dto.Name, dto.Value, dto.Type);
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