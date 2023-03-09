using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class OrgsController : ControllerBase {

    private readonly ILogger<OrgsController> _logger;

    public OrgsController(
        ILogger<OrgsController> logger) {
        _logger = logger;
    }
}