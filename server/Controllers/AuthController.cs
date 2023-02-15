using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using StepWise.Data;
using StepWise.Dto;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase {
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IUserStore<IdentityUser> _userStore;
    private readonly IUserEmailStore<IdentityUser> _emailStore;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        IUserStore<IdentityUser> userStore,
        ILogger<AuthController> logger) {
        _signInManager = signInManager;
        _userManager = userManager;
        _userStore = userStore;
        _emailStore = GetEmailStore();
        _logger = logger;
    }

    [HttpPost("login", Name = "AuthLogin")]
    public async Task<ActionResult<bool>> PostLogin([BindRequired]AuthLoginDto dto) {
        var result = await _signInManager.PasswordSignInAsync(dto.UserName, dto.Password, dto.RememberMe, lockoutOnFailure: false);

        _logger.LogCritical(result.Dump());
        
        return true;
    }

    [HttpPost("logout", Name = "AuthLogout")]
    public async Task<ActionResult<bool>> PostLogout() {
        await _signInManager.SignOutAsync();
        return true;
    }

    [HttpPost("register", Name = "AuthRegister")]
    public async Task<ActionResult<bool>> PostRegister([BindRequired]AuthRegisterDto dto) {
        var user = CreateUser();

        user.EmailConfirmed = true;

        await _userStore.SetUserNameAsync(user, dto.Email, CancellationToken.None);
        await _emailStore.SetEmailAsync(user, dto.Email, CancellationToken.None);
        var result = await _userManager.CreateAsync(user, dto.Password);

        _logger.LogCritical(result.Dump());

        return true;
    }

    private IdentityUser CreateUser() {
        try {
            return Activator.CreateInstance<IdentityUser>();
        }
        catch {
            throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
        }
    }

    private IUserEmailStore<IdentityUser> GetEmailStore() {
        if (!_userManager.SupportsUserEmail) {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }
        return (IUserEmailStore<IdentityUser>)_userStore;
    }
}