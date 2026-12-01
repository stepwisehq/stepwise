using System.Security.Claims;
using StepWise.Security;

public static class ClaimsPrincipalExtensions {
    public static Guid GetId(this ClaimsPrincipal principal) {
        var idStr = principal.FindFirstValue(SWClaimTypes.Id);
        return idStr is not null ? Guid.Parse(idStr) : new Guid();
    }
}