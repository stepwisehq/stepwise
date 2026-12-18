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
[Route("api/v1/[controller]")]
[ApiController]
public class AuthController(
    StepWiseDbContext db,
    AuthService auth,
    AuthSetupService setup,
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IUserStore<ApplicationUser> userStore,
    ILogger<AuthController> logger,
    IMailService mail,
    HttpContextLinkGenerator linkGen,
    IWebHostEnvironment environment,
    IOptions<AuthOptions> options) : ControllerBase
{
    private readonly AuthOptions _options = options.Value;

    [AllowAnonymous]
    [HttpGet(Name = "AuthGet")]
    public async Task<ActionResult<AuthInfoDto>> GetAuth() {
        var isSetupRequired = await setup.IsRequiredAsync();
        var authInfo = new AuthInfoDto {
            IsSetupRequired = !DevelopmentAuthentication.IsAvailable(environment) && isSetupRequired,
            IsRegistrationAllowed = _options.AllowRegistration && !isSetupRequired,
        };

        authInfo.Methods.Add(new() { Provider = "Password"});
        if (_options.Google is not null)
            authInfo.Methods.Add(new() { Provider = "Google", Entry = $"{Request.Scheme}://{Request.Host}/api/v1/auth/login-external?provider=Google"});

        if (DevelopmentAuthentication.IsAvailable(environment)) {
            var personaIds = DevelopmentAuthentication.Users.Select(persona => persona.Id).ToArray();
            var users = await db.Users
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

    [HttpPost("setup", Name = "AuthSetup")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(typeof(ErrorDto), 409)]
    [ProducesResponseType(typeof(ErrorDto), 422)]
    public async Task<ActionResult<UserDto>> PostSetup(
        [BindRequired] AuthSetupDto? dto,
        [FromServices] IValidator<AuthSetupDto> validator) {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (dto is null) return BadRequest();

        if (!DevelopmentAuthentication.IsSameOrigin(Request)) return StatusCode(StatusCodes.Status403Forbidden);
        if (DevelopmentAuthentication.IsAvailable(environment)) return SetupUnavailable();

        var validation = validator.Validate(dto);
        if (!validation.IsValid) return UnprocessableEntity(new ErrorDto {
            Message = "Validation failed",
            Code = "SetupFailed",
            Errors = ValidationErrorDto.FromFluentResult(validation),
        });

        var (user, result) = await setup.CreateAsync(dto);
        if (result is null) return SetupUnavailable();
        if (!result.Succeeded) return UnprocessableEntity(new ErrorDto {
            Message = "Administrator creation failed",
            Code = "SetupFailed",
            Errors = result.Errors.Select(error => new ValidationErrorDto {
                Property = error.Code.Contains("Password") ? "password" : "email",
                Code = error.Code,
                Message = error.Description,
            }).ToList(),
        });

        await signInManager.SignInAsync(user!, isPersistent: false);
        return Ok(UserDto.FromEntity(user!));
    }

    private ConflictObjectResult SetupUnavailable() => Conflict(new ErrorDto {
        Message = "Setup is no longer available. Sign in to continue.",
        Code = "SetupUnavailable",
    });

    [AllowAnonymous]
    [HttpPost("dev-login", Name = "AuthDevelopmentLogin")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<UserDto>> PostDevelopmentLogin([FromBody, BindRequired]DevelopmentLoginDto? dto) {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (dto is null) return BadRequest();

        if (!DevelopmentAuthentication.IsAvailable(environment) ||
            !DevelopmentAuthentication.IsAllowedUser(dto.UserId)) {
            return NotFound();
        }

        if (!DevelopmentAuthentication.IsSameOrigin(Request)) {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var user = await userManager.FindByIdAsync(dto.UserId.ToString());
        if (user is null) return NotFound();

        await signInManager.SignInAsync(user, isPersistent: false);
        return Ok(UserDto.FromEntity(user));
    }

    [AllowAnonymous]
    [HttpPost("login", Name = "AuthLogin")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(typeof(bool), 401)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<ActionResult<UserDto>> PostLogin([BindRequired]AuthLoginDto dto) {
        var user = await userManager.FindByNameAsync(dto.UserName);
        if (user is null) return Unauthorized(false);

        var result = await signInManager.PasswordSignInAsync(dto.UserName, dto.Password, dto.RememberMe, lockoutOnFailure: false);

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
        await signInManager.SignOutAsync();
        return Ok(true);
    }

    private string LocalReturnUrl(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");

    [AllowAnonymous]
    [HttpPost("login-external", Name = "AuthLoginExternal")]
    public ActionResult PostLoginExternal([FromQuery]string? provider, [FromQuery]string? returnUrl = null) {
        // Request a redirect to the external login provider.
        var redirectUrl = linkGen.GetUriByAction(action: nameof(GetExternalCallback), values: new { returnUrl = LocalReturnUrl(returnUrl) });
        var properties = signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return new ChallengeResult(GoogleDefaults.AuthenticationScheme, properties);
    }

    [HttpGet("external-callback", Name = "AuthRemoteCallback")]
    public async Task<ActionResult> GetExternalCallback(string? returnUrl = null) {
        returnUrl = LocalReturnUrl(returnUrl);
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null) return RedirectToPage("/auth/login");
        var result = await signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (result.Succeeded)
        {
            var picture = info.Principal.FindFirst("picture")?.Value;
            var profile = info.Principal.FindFirst("profile")?.Value;
            var dbUser = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            dbUser!.AvatarUrl = picture ?? profile;
            await userManager.UpdateAsync(dbUser);
            logger.LogInformation("{Name} logged in with {LoginProvider} provider.", info.Principal?.Identity?.Name, info.LoginProvider);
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
            var dbUser = string.IsNullOrEmpty(email) ? null : await userManager.FindByEmailAsync(email);
            if (dbUser is { EmailConfirmed: true }) {
                dbUser.AvatarUrl = picture ?? profile;
                await userManager.AddLoginAsync(dbUser, info);
                return Redirect(Request.GetEncodedUrl());
            }
            return Redirect(_options.AllowRegistration && !await setup.IsRequiredAsync() ? "/auth/register" : "/auth/login");
        }
    }

    [HttpPost("registration", Name = "AuthRegister")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> PostRegister(
        [BindRequired]AuthRegisterDto dto,
        [FromServices]IValidator<AuthRegisterDto> validator)
    {
        if (!_options.AllowRegistration || await setup.IsRequiredAsync()) return UnprocessableEntity(new ErrorDto {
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

        return await auth.RegisterUser(dto.Email, dto.Password, $"{Request.Scheme}://{Request.Host}", Url.Content("~/"));
    }

    [HttpGet("registration/confirmation", Name = "AuthEmailConfirm")]
    [ProducesResponseType(typeof(bool), 200)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> PostRegistrationConfirm(
        [Required]string userId,
        [Required]string code)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return NotFound(new ErrorDto {
                Message = "User not found",
                Code = "UserNotFound",
            });

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        var result = await userManager.ConfirmEmailAsync(user, code);

        if (!result.Succeeded)
            return NotFound(new ErrorDto {
                Message = "User not found",
                Code = "UserNotFound",
            });

        // await signInManager.SignInAsync(user, isPersistent: true);
        return Ok(true);
    }

    [HttpPost("password/forgot", Name = "AuthPasswordForgot")]
    public async Task<ActionResult<bool>> PostPasswordForgot([Required]string email) {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null || !await userManager.IsEmailConfirmedAsync(user)) {
            return Ok(true);
        }

        // For more information on how to enable account confirmation and password reset please
        // visit https://go.microsoft.com/fwlink/?LinkID=532713
        var code = await userManager.GeneratePasswordResetTokenAsync(user);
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

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress("StepWise", "notifications@stepwisehq.com"));
        message.ReplyTo.Add(new MailboxAddress("StepWise", "reply@reply.stepwisehq.com"));
        message.To.Add(new MailboxAddress("User", user.Email));
        message.Subject = "Reset password";
        message.Body = new TextPart("html") {
            Text = bodyText
        };

        await mail.Send(message, new CancellationToken());

        return Ok(true);
    }

    [HttpPost("password/reset", Name = "AuthPasswordReset")]
    public async Task<ActionResult<bool>> PostPasswordReset(
        [Required]string email,
        [Required]string code,
        [Required]string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null) return Ok(true);

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));

        var result = await userManager.ResetPasswordAsync(user, code, password);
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
        if (!userManager.SupportsUserEmail) {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }
        return (IUserEmailStore<ApplicationUser>)userStore;
    }
}
