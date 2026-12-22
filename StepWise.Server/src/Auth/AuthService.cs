using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using Scriban;
using StepWise.Configuration.Options;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services.Mail;


namespace StepWise.Services;

public class AuthService(
    IOptions<AuthOptions> opts,
    StepWiseDbContext db,
    OrganizationService orgs,
    UserManager<ApplicationUser> userM,
    SignInManager<ApplicationUser> signIn,
    IUserStore<ApplicationUser> userStore,
    IMailService mail)
{
    private readonly AuthOptions opts = opts.Value;
    private IUserEmailStore<ApplicationUser> _emailStore => GetEmailStore();

    public async Task<ApplicationUser?> GetBrowserUserAsync(HttpContext context) {
        // The application scheme can forward to a different handler.
        var result = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        return result.Ticket?.AuthenticationScheme == IdentityConstants.ApplicationScheme
            ? await signIn.ValidateSecurityStampAsync(result.Principal)
            : null;
    }

    public async Task<bool> CanSignInAsync(Guid userId) => await GetEligibleUserAsync(userId) is not null;

    public async Task<ClaimsPrincipal?> GetEligiblePrincipalAsync(Guid userId) =>
        await GetEligibleUserAsync(userId) is { } user ? await signIn.CreateUserPrincipalAsync(user) : null;

    private async Task<ApplicationUser?> GetEligibleUserAsync(Guid userId) {
        var user = await userM.FindByIdAsync(userId.ToString());
        return user is not null && await signIn.CanSignInAsync(user) && !await userM.IsLockedOutAsync(user) ? user : null;
    }

    public async Task<ClaimsPrincipal> GetClaimsPrincipalFor(Guid userId) {
        var user = await userM.FindByIdAsync(userId.ToString()) ?? throw new Exception("User not found!");
        var claims = await signIn.CreateUserPrincipalAsync(user);
        return claims;
    }

    public async Task<IActionResult> RegisterUser(string email, string password, string callbackBase, string? returnUrl) {
        var emailAddress = MailboxAddress.Parse(email);

        var dbOrg = await db.Orgs.Where(o => o.EmailDomain == emailAddress.Domain && o.EmailDomain != null).FirstOrDefaultAsync();

        await using var tx = await db.Database.BeginTransactionAsync();

        if (opts.AutoCreateUserOrg) {
            dbOrg ??= await orgs.CreateOrg(new Dto.OrgCreateDto {
                Name = emailAddress.Domain,
                Key = emailAddress.Domain.Split(".")[0],
                EmailDomain = emailAddress.Domain,
            });
        }

        var user = CreateUser();

        // Set primary org if we've found or created and org for the user.
        if (dbOrg?.Id is not null) {
            user.OrgId = dbOrg?.Id;
            user.OrgMemberships.Add(new() {OrgId = dbOrg!.Id, IsPrimary = true });
        }

        await userStore.SetUserNameAsync(user, email, CancellationToken.None);
        await _emailStore.SetEmailAsync(user, email, CancellationToken.None);
        var result = await userM.CreateAsync(user, password);

        if (result.Succeeded) {
            await tx.CommitAsync();

            var userId = await userM.GetUserIdAsync(user);
            var code = await userM.GenerateEmailConfirmationTokenAsync(user);


            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            var callbackUrl = $"{callbackBase}/auth/confirm-email?userId={userId}&code={code}";

            var bodyTemplate = Template.Parse(@"
                <p>Click the following link to confirm your email address: <a href='{{callback_url}}'>{{callback_url}}</a></p>
                <p>Thanks,</p>
                <p>StepWise</p>
            ");
            var bodyText = bodyTemplate.Render(new {
                CallbackUrl = callbackUrl
            });

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("StepWise", "notifications@stepwisehq.com"));
            message.ReplyTo.Add(new MailboxAddress("StepWise", "reply@reply.stepwisehq.com"));
            message.To.Add(new MailboxAddress("User", email));
            message.Body = new TextPart("html") {
                Text = bodyText
            };
            message.Subject = "New user";

            await mail.Send(message, new CancellationToken());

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
            return new UnprocessableEntityObjectResult(error);
        }
    }

    private IUserEmailStore<ApplicationUser> GetEmailStore() {
        if (!userM.SupportsUserEmail) {
            throw new NotSupportedException("The default UI requires a user store with email support.");
        }
        return (IUserEmailStore<ApplicationUser>)userStore;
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
}