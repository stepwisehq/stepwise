using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Secrets;


namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class SecretsController(
        IOrgAccessor org,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        ILogger<OrgsController> logger,
        HttpContextLinkGenerator linkGen,
        SecretService secrets) : ControllerBase {
    private readonly IOrgAccessor _org = org;
    private readonly ILogger<OrgsController> _logger = logger;
    private readonly HttpContextLinkGenerator _linkGen = linkGen;
    private readonly UserManager<ApplicationUser> _userM = userManager;
    private readonly IAuthorizationService _auth = authorizationService;
    private readonly SecretService _secrets = secrets;


    [HttpGet("/api/v{apiVersion:apiVersion}/secrets", Name="SecretListInOrg")]
    public async Task<ActionResult<List<SecretDto>>> ListOrgSecrets(CreateSecretDto dto)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var secrets = await _secrets.List(orgId, null);

        return secrets.Select(s => s.ToDto()).ToList();
    }


    [HttpPost("/api/v{apiVersion:apiVersion}/secrets", Name="SecretCreateInOrg")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> CreateOrgSecret([Required]CreateSecretDto dto)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        try {
            var validator = new CreateSecretDtoValidator();
            var result = validator.Validate(dto);
            if (!result.IsValid) return UnprocessableEntity(new ErrorDto {
                Message = "Validation has failed",
                Code = "ValidationFailed",
                Errors = result.ToDto()
            });

            var secret = await _secrets.Create(orgId, null, dto.Name, dto.Value);
            return Created((Uri?)null, secret.ToDto());

        } catch (DbUpdateException ex) {
            if (ex.InnerException is DbException dbEx) {
                if (dbEx.SqlState == "23505")
                    return UnprocessableEntity(new ErrorDto {
                        Message = "Secret exists",
                        Code = "SecretExists",
                        Errors = [
                            new() { Property = "name", Message = "Name must be unique", Code = "DuplicateIdentifier"}
                        ]
                    });
            }
            throw;
        }
    }

    [HttpDelete("/api/v{apiVersion:apiVersion}/secrets/{name:required}", Name="SecretDeleteInOrg")]
    public async Task<ActionResult<bool>> DeleteOrgSecret([FromRoute]string name)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        await _secrets.Delete(orgId, null, name);

        return true;
    }
}