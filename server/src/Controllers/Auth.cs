using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Scriban;

using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services.Mail;
using FluentValidation;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using StepWise.Services;
using Quartz;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Options;
using StepWise.Configuration.Options;
using Asp.Versioning;

namespace StepWise.Controllers;


[AllowAnonymous]
[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class AuthController : ControllerBase {
    private readonly StepWiseDbContext _db;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserStore<ApplicationUser> _userStore;
    private readonly IUserEmailStore<ApplicationUser> _emailStore;
    private readonly IMailService _mail;
    private readonly OrganizationService _orgs;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly ILogger<AuthController> _logger;
    private readonly AuthOptions _options;

    public AuthController(
        StepWiseDbContext db,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IUserStore<ApplicationUser> userStore,
        ILogger<AuthController> logger,
        IMailService mail,
        OrganizationService orgs,
        ISchedulerFactory schedulerFactory,
        HttpContextLinkGenerator linkGen,
        IOptions<AuthOptions> options)
    {
        _db = db;
        _signInManager = signInManager;
        _userManager = userManager;
        _userStore = userStore;
        _emailStore = GetEmailStore();
        _mail = mail;
        _orgs = orgs;
        _schedulerFactory = schedulerFactory;
        _linkGen = linkGen;
        _logger = logger;
        _options = options.Value;
    }

    [AllowAnonymous]
    [HttpGet(Name = "AuthGet")]
    public async Task<ActionResult<AuthInfoDto>> GetAuth([FromServices]ApiVersion apiVersion) {
        var authInfo = new AuthInfoDto();

        authInfo.Methods.Add(new() { Provider = "Password"});
        if (_options.Google is not null)
            authInfo.Methods.Add(new() { Provider = "Google", Entry = $"{Request.Scheme}://{Request.Host}/api/v1/auth/login-external"});

        return Ok(authInfo);
    }

    [AllowAnonymous]
    [HttpPost("login", Name = "AuthLogin")]
    [ProducesResponseType(typeof(UserDto), 200)]
    [ProducesResponseType(typeof(bool), 401)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<ActionResult<UserDto>> PostLogin([BindRequired]AuthLoginDto dto) {
        var scheduler = await _schedulerFactory.GetScheduler();
        var jobKey = new JobKey("SendEmailJob");
        await scheduler.TriggerJob(jobKey);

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
    public async Task<ActionResult> PostLoginExternal(string? returnUrl = null) {
        // Request a redirect to the external login provider.
        var redirectUrl = _linkGen.GetUriByAction(action: nameof(GetExternalCallback), values: new {returnUrl});
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(GoogleDefaults.AuthenticationScheme, redirectUrl);
        return new ChallengeResult(GoogleDefaults.AuthenticationScheme, properties);
    }

    [HttpGet("external-callback", Name = "AuthRemoteCallback")]
    public async Task<ActionResult> GetExternalCallback(string? returnUrl = null) {
        returnUrl = returnUrl ?? Url.Content("~/");
        var info = await _signInManager.GetExternalLoginInfoAsync();
        var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (result.Succeeded)
        {
            _logger.LogInformation("{Name} logged in with {LoginProvider} provider.", info.Principal.Identity.Name, info.LoginProvider);
            return LocalRedirect(returnUrl);
        }
        if (result.IsLockedOut)
        {
            return RedirectToPage("./Lockout");
        }
        else
        {
            var email = info.Principal.FindFirst("email")?.Value;
            var dbUser = await _userManager.FindByEmailAsync(email);
            if (dbUser is not null) {
                await _userManager.AddLoginAsync(dbUser, info);
                return Redirect(Request.GetEncodedUrl());
            }
            return Redirect(Request.GetEncodedUrl());
            // If the user does not have an account, then ask the user to create an account.
            // ReturnUrl = returnUrl;
            // ProviderDisplayName = info.ProviderDisplayName;
            // if (info.Principal.HasClaim(c => c.Type == ClaimTypes.Email))
            // {
            //     Input = new InputModel
            //     {
            //         Email = info.Principal.FindFirstValue(ClaimTypes.Email)
            //     };
            // }
            // return Page();
        }
    }

    [HttpPost("registration", Name = "AuthRegister")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<IActionResult> PostRegister(
        [BindRequired]AuthRegisterDto dto,
        [FromServices]IValidator<AuthRegisterDto> validator) {

        var validation = validator.Validate(dto);

        if (!validation.IsValid) {
            return UnprocessableEntity(new ErrorDto {
                Message = "Validation failed",
                Code = "RegistrationFailed",
                Errors = ValidationErrorDto.FromFluentResult(validation)
            });
        }

        var emailAddress = MailboxAddress.Parse(dto.Email);

        var dbOrg = await _db.Orgs.Where(o => o.EmailDomain == emailAddress.Domain).FirstOrDefaultAsync();

        await using var tx = await _db.Database.BeginTransactionAsync();

        dbOrg ??= await _orgs.CreateOrg(new OrgCreateDto {
            Name = emailAddress.Domain,
            Key = emailAddress.Domain.Split(".")[0],
            EmailDomain = emailAddress.Domain,
        });

        var returnUrl = Url.Content("~/");
        var user = CreateUser();

        user.OrgId = dbOrg.Id;

        var claims = new[] { new Claim("org", user.OrgId.ToString()) };

        await _userStore.SetUserNameAsync(user, dto.Email, CancellationToken.None);
        await _emailStore.SetEmailAsync(user, dto.Email, CancellationToken.None);
        var result = await _userManager.CreateAsync(user, dto.Password);
        await _userManager.AddClaimsAsync(user, claims);

        if (result.Succeeded) {
            await tx.CommitAsync();

            var userId = await _userManager.GetUserIdAsync(user);
            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);


            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var callbackUrl = $"{Request.Scheme}://{Request.Host}/auth/confirm-email?userId={userId}&code={code}";

            var bodyTemplate = Template.Parse(@"
                <p>Click the following link to confirm your email address: <a href='{{callback_url}}'>{{callback_url}}</a></p>
                <p>Thanks,</p>
                <p>StepWise</p>
            ");
            var bodyText = bodyTemplate.Render(new {
                CallbackUrl = callbackUrl
            });

            var mail = new MimeMessage();
            mail.From.Add(new MailboxAddress("StepWise", "notifications@stepwisehq.com"));
            mail.ReplyTo.Add(new MailboxAddress("StepWise", "reply@reply.stepwisehq.com"));
            mail.To.Add(new MailboxAddress("User", dto.Email));
            mail.Body = new TextPart("html") {
                Text = bodyText
            };
            mail.Subject = "New user";

            await _mail.Send(mail, new CancellationToken());

            return new ObjectResult(true) {
                StatusCode = 201,
            };
        } else {
            var error = new ErrorDto {
                Message = "Registration failed",
                Code = "RegistrationFailed",
            };

            foreach (var err in result.Errors) {
                var property = "";

                if (err.Code == "DuplicateUserName")
                    property = "email";

                error.Errors.Add(new ValidationErrorDto {
                    Property = property,
                    Message = err.Description,
                    Code = err.Code,
                });
            }
            return UnprocessableEntity(error);
        }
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

        var callbackUrl = $"{Request.Scheme}://{Request.Host}/auth/reset-password?email={email}&code={code}";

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
        mail.To.Add(new MailboxAddress("User", email));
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