using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Authorization;
using MimeKit;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services.Mail;

namespace StepWise.Controllers;

[AllowAnonymous]
[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase {
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserStore<ApplicationUser> _userStore;
    private readonly IUserEmailStore<ApplicationUser> _emailStore;
    private readonly IMailService _mail;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IUserStore<ApplicationUser> userStore,
        ILogger<AuthController> logger,
        IMailService mail) {
        _signInManager = signInManager;
        _userManager = userManager;
        _userStore = userStore;
        _emailStore = GetEmailStore();
        _mail = mail;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("login", Name = "AuthLogin")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(typeof(bool), 401)]
    public async Task<ActionResult<UserDto>> PostLogin([BindRequired]AuthLoginDto dto) {
        var result = await _signInManager.PasswordSignInAsync(dto.UserName, dto.Password, dto.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded) { return Unauthorized(false); }

        var user = await _userManager.FindByNameAsync(dto.UserName);

        if (user is null) { return Unauthorized(false); }

        Console.WriteLine(user.Dump());

        var resp = new UserDto {
            UserName = user.UserName!,
            OrgId = user.OrgId,
        };

        return Ok(resp);
    }

    [HttpPost("logout", Name = "AuthLogout")]
    public async Task<ActionResult<bool>> PostLogout() {
        await _signInManager.SignOutAsync();
        return Ok(true);
    }

    // [AllowAnonymous]
    [HttpPost("register", Name = "AuthRegister")]
    public async Task<ActionResult<bool>> PostRegister([BindRequired]AuthRegisterDto dto) {

        if (!ModelState.IsValid) {
            _logger.LogCritical(ModelState.Dump());
            return UnprocessableEntity(ModelState);
        }

        var user = CreateUser();

        user.OrgId = dto.OrgId;

        user.EmailConfirmed = true;

        await _userStore.SetUserNameAsync(user, dto.Email, CancellationToken.None);
        await _emailStore.SetEmailAsync(user, dto.Email, CancellationToken.None);
        var result = await _userManager.CreateAsync(user, dto.Password);

        _logger.LogCritical(result.Dump());



        var mail = new MimeMessage();
        mail.From.Add(new MailboxAddress("StepWise", "notifications@stepwisehq.com"));
        mail.ReplyTo.Add(new MailboxAddress("StepWise", "reply@reply.stepwisehq.com"));
        mail.To.Add(new MailboxAddress("User", dto.Email));
        mail.Body = new TextPart("plain") {
            Text = "Hello World!"
        };
        mail.Subject = "New user";

        await _mail.Send(mail, new CancellationToken());

        return Ok(true);
    }

    private ApplicationUser CreateUser() {
        try {
            return Activator.CreateInstance<ApplicationUser>();
        }
        catch {
            throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
        }
    }

    private IUserEmailStore<ApplicationUser> GetEmailStore() {
        if (!_userManager.SupportsUserEmail) {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }
        return (IUserEmailStore<ApplicationUser>)_userStore;
    }
}