using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using StepWise.Data.Models;


namespace StepWise.Services;

public class AuthService(StepWiseDbContext db, UserManager<ApplicationUser> userM, SignInManager<ApplicationUser> signIn) {
    private readonly StepWiseDbContext _db = db;
    private readonly UserManager<ApplicationUser> _userM = userM;
    private readonly SignInManager<ApplicationUser> _signIn = signIn;

    public async Task<ClaimsPrincipal> GetClaimsPrincipalFor(Guid userId) {
        var user = await _userM.FindByIdAsync(userId.ToString());
        var claims = await _signIn.CreateUserPrincipalAsync(user);
        return claims;
    }
}