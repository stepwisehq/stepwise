using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;


using StepWise.Authorization;
using StepWise.Data.Models;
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
    public async Task<ActionResult<bool>> CreateOrgSecret([Required]CreateSecretDto dto)
    {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), OrgOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        await _secrets.Create(orgId, null, dto.Name, dto.Value);

        return true;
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