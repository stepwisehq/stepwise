using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using Scriban;
using System.ComponentModel.DataAnnotations;
using System.Text;

using StepWise.Configuration.Options;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services.Mail;
using StepWise.Services;
using StepWise.Auth;


namespace StepWise.Server.Controllers;

[AllowAnonymous]
[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class AuthController(
    StepWiseDbContext db,
    AuthService auth,
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IUserStore<ApplicationUser> userStore,
    ILogger<AuthController> logger,
    IMailService mail,
    OrganizationService orgs,
    HttpContextLinkGenerator linkGen,
    IWebHostEnvironment environment,
    IOptions<AuthOptions> options) : ControllerBase
{
    private readonly StepWiseDbContext _db = db;
    private readonly AuthService _auth = auth;
    private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly IUserStore<ApplicationUser> _userStore = userStore;
    private readonly IMailService _mail = mail;
    private readonly OrganizationService _orgs = orgs;
    private readonly HttpContextLinkGenerator _linkGen = linkGen;
    private readonly IWebHostEnvironment _environment = environment;
    private readonly ILogger<AuthController> _logger = logger;
    private readonly AuthOptions _options = options.Value;

    [AllowAnonymous]
    [HttpGet(Name = "AuthGet")]
    public async Task<ActionResult<AuthInfoDto>> GetAuth([FromServices]ApiVersion apiVersion) {
        var authInfo = new AuthInfoDto();

        authInfo.Methods.Add(new() { Provider = "Password"});
        if (_options.Google is not null)
            authInfo.Methods.Add(new() { Provider = "Google", Entry = $"{Request.Scheme}://{Request.Host}/api/v1/auth/login-external?provider=Google"});

        if (DevelopmentAuthentication.IsAvailable(_environment)) {
            var personaIds = DevelopmentAuthentication.Users.Select(persona => persona.Id).ToArray();
            var users = await _db.Users
                .AsNoTracking()
                .Where(user => personaIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id);

            authInfo.DevelopmentUsers = DevelopmentAuthentication.Users
                .Where(persona => users.ContainsKey(persona.Id))
                .Select(persona => {
                    var user = users[persona.Id];
                    return new DevelopmentUserDto {
                        Id = user.Id,
                        DisplayName = persona.DisplayName,
                        UserName = user.UserName!,
                        IsSysAdmin = user.IsSysAdmin,
                    };
                })
                .ToList();
        }

        return Ok(authInfo);
    }

    [AllowAnonymous]
    [HttpPost("dev-login", Name = "AuthDevelopmentLogin")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<UserDto>> PostDevelopmentLogin([FromBody, BindRequired]DevelopmentLoginDto? dto) {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (dto is null) return BadRequest();

        if (!DevelopmentAuthentication.IsAvailable(_environment) ||
            !DevelopmentAuthentication.IsAllowedUser(dto.UserId)) {
            return NotFound();
        }

        if (!DevelopmentAuthentication.IsSameOrigin(Request)) {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var user = await _userManager.FindByIdAsync(dto.UserId.ToString());
        if (user is null) return NotFound();

        await _signInManager.SignInAsync(user, isPersistent: false);
        return Ok(UserDto.FromEntity(user));
    }

    [AllowAnonymous]
    [HttpPost("login", Name = "AuthLogin")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(typeof(bool), 401)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<ActionResult<UserDto>> PostLogin([BindRequired]AuthLoginDto dto) {
        var user = await _userManager.FindByNameAsync(dto.UserName);
        if (user is null) return Unauthorized(false);

        var result = await _signInManager.PasswordSignInAsync(dto.UserName, dto.Password, dto.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded) return Unauthorized(false);

        var resp = new UserDto {
            Id = user.Id,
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

    [AllowAnonymous]
    [HttpPost("login-external", Name = "AuthLoginExternal")]
    public ActionResult PostLoginExternal([FromQuery]string? provider, [FromQuery]string? returnUrl = null) {
        // Request a redirect to the external login provider.
        var redirectUrl = _linkGen.GetUriByAction(action: nameof(GetExternalCallback), values: new {returnUrl});
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return new ChallengeResult(GoogleDefaults.AuthenticationScheme, properties);
    }

    [HttpGet("external-callback", Name = "AuthRemoteCallback")]
    public async Task<ActionResult> GetExternalCallback(string? returnUrl = null) {
        returnUrl = returnUrl ?? Url.Content("~/");
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info is null) return RedirectToPage("/auth/login");
        var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (result.Succeeded)
        {
            var email = info.Principal.FindFirst("email")?.Value;
            var picture = info.Principal.FindFirst("picture")?.Value;
            var profile = info.Principal.FindFirst("profile")?.Value;
            var dbUser = await _userManager.FindByEmailAsync(email!);
            dbUser!.AvatarUrl = picture ?? profile;
            await _userManager.UpdateAsync(dbUser);
            _logger.LogInformation("{Name} logged in with {LoginProvider} provider.", info.Principal?.Identity?.Name, info.LoginProvider);
            return LocalRedirect(returnUrl);
        }
        if (result.IsLockedOut)
        {
            return RedirectToPage("./Lockout");
        }
        else
        {
            var email = info.Principal.FindFirst("email")?.Value;
            var picture = info.Principal.FindFirst("picture")?.Value;
            var profile = info.Principal.FindFirst("profile")?.Value;
            var dbUser = await _userManager.FindByEmailAsync(email!);
            if (dbUser is not null) {
                dbUser.AvatarUrl = picture ?? profile;
                await _userManager.AddLoginAsync(dbUser, info);
                return Redirect(Request.GetEncodedUrl());
            }
            return Redirect("/auth/register");
        }
    }

    [HttpPost("registration", Name = "AuthRegister")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> PostRegister(
        [BindRequired]AuthRegisterDto dto,
        [FromServices]IValidator<AuthRegisterDto> validator)
    {
        if (!_options.AllowRegistration) return UnprocessableEntity(new ErrorDto {
            Message = "Registration is disabled",
            Code = "RegistrationDisabled"
        });

        var validation = validator.Validate(dto);

        if (!validation.IsValid) {
            return UnprocessableEntity(new ErrorDto {
                Message = "Validation failed",
                Code = "RegistrationFailed",
                Errors = ValidationErrorDto.FromFluentResult(validation)
            });
        }

        return await _auth.RegisterUser(dto.Email, dto.Password, $"{Request.Scheme}://{Request.Host}", Url.Content("~/"));
    }

    [HttpGet("registration/confirmation", Name = "AuthEmailConfirm")]
    [ProducesResponseType(typeof(bool), 200)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> PostRegistrationConfirm(
        [Required]string userId,
        [Required]string code)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return NotFound(new ErrorDto {
                Message = "User not found",
                Code = "UserNotFound",
            });

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        var result = await _userManager.ConfirmEmailAsync(user, code);

        if (!result.Succeeded)
            return NotFound(new ErrorDto {
                Message = "User not found",
                Code = "UserNotFound",
            });

        // await _signInManager.SignInAsync(user, isPersistent: true);
        return Ok(true);
    }

    [HttpPost("password/forgot", Name = "AuthPasswordForgot")]
    public async Task<ActionResult<bool>> PostPasswordForgot([Required]string email) {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null || !await _userManager.IsEmailConfirmedAsync(user)) {
            return Ok(true);
        }

        // For more information on how to enable account confirmation and password reset please
        // visit https://go.microsoft.com/fwlink/?LinkID=532713
        var code = await _userManager.GeneratePasswordResetTokenAsync(user);
        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

        var callbackUrl = $"{Request.Scheme}://{Request.Host}/auth/reset-password?email={user.Email}&code={code}";

        var bodyTemplate = Template.Parse(@"
            <p>Click the following link to reset your password: <a href='{{callback_url}}'>{{callback_url}}</a></p>
            <p>Thanks,</p>
            <p>StepWise</p>
        ");
        var bodyText = bodyTemplate.Render(new {
            CallbackUrl = callbackUrl
        });

        var mail = new MimeMessage();
        mail.From.Add(new MailboxAddress("StepWise", "notifications@stepwisehq.com"));
        mail.ReplyTo.Add(new MailboxAddress("StepWise", "reply@reply.stepwisehq.com"));
        mail.To.Add(new MailboxAddress("User", user.Email));
        mail.Subject = "Reset password";
        mail.Body = new TextPart("html") {
            Text = bodyText
        };

        await _mail.Send(mail, new CancellationToken());

        return Ok(true);
    }

    [HttpPost("password/reset", Name = "AuthPasswordReset")]
    public async Task<ActionResult<bool>> PostPasswordReset(
        [Required]string email,
        [Required]string code,
        [Required]string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return Ok(true);

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));

        var result = await _userManager.ResetPasswordAsync(user, code, password);
        if (result.Succeeded) return Ok(true);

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
