using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class OrgController : ControllerBase {

    private readonly ILogger<AuthController> _logger;

    public OrgController(
        ILogger<AuthController> logger) {
        _logger = logger;
    }

}