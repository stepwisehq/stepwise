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

namespace StepWise.Controllers;

[AllowAnonymous]
[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase {
    private readonly StepWiseDbContext _db;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserStore<ApplicationUser> _userStore;
    private readonly IUserEmailStore<ApplicationUser> _emailStore;
    private readonly IMailService _mail;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        StepWiseDbContext db,
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IUserStore<ApplicationUser> userStore,
        ILogger<AuthController> logger,
        IMailService mail,
        HttpContextLinkGenerator linkGen) {
        _db = db;
        _signInManager = signInManager;
        _userManager = userManager;
        _userStore = userStore;
        _emailStore = GetEmailStore();
        _mail = mail;
        _linkGen = linkGen;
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
    [HttpPost("registration", Name = "AuthRegister")]
    [ProducesResponseType(typeof(bool), 201)]
    [ProducesDefaultResponseType(typeof(ErrorDto))]
    public async Task<ActionResult<bool>> PostRegister(
        [BindRequired]AuthRegisterDto dto,
        [FromServices]IValidator<AuthRegisterDto> validator) {

        var validation = validator.Validate(dto);

        if (!validation.IsValid) {
            Console.WriteLine(validation.Dump());
            return UnprocessableEntity(new ErrorDto {
                Message = "Validation failed",
                Code = "RegistrationFailed",
                Errors = ValidationErrorDto.FromFluentResult(validation)
            });
        }

        var emailAddress = MailboxAddress.Parse(dto.Email);

        var org = await _db.Orgs.Where(o => o.EmailDomain == emailAddress.Domain).FirstOrDefaultAsync();

        if (org is null) {
            org = new Organization {
                Name = dto.Email,
                EmailDomain = emailAddress.Domain,
            };
            _db.Orgs.Add(org);
            await _db.SaveChangesAsync();
        }

        var returnUrl = Url.Content("~/");
        var user = CreateUser();

        user.OrgId = org.Id;

        await _userStore.SetUserNameAsync(user, dto.Email, CancellationToken.None);
        await _emailStore.SetEmailAsync(user, dto.Email, CancellationToken.None);
        var result = await _userManager.CreateAsync(user, dto.Password);

        if (result.Succeeded) {

            var userId = await _userManager.GetUserIdAsync(user);
            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);


            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var callbackUrl = $"{Request.Scheme}://{Request.Host}/auth/confirm-email?userId={userId}&code={code}";

            _logger.LogCritical(result.Dump());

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

            return Ok(true);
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

    // [AllowAnonymous]
    [HttpGet("registration/confirmation", Name = "AuthEmailConfirm")]
    public async Task<ActionResult<bool>> PostRegistrationConfirm(string userId, string code) {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return NotFound($"Unable to load user with ID '{userId}'.");

        code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        var result = await _userManager.ConfirmEmailAsync(user, code);

        if (!result.Succeeded)
            return NotFound($"Error confirming email address");

        await _signInManager.SignInAsync(user, isPersistent: true);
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