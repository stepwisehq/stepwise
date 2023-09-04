using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;



public record OrgKey(int? Id);

public class OrgOperationRequirement: OperationAuthorizationRequirement {}

public class OrgListRequirement : IAuthorizationRequirement {}
public class OrgCreateRequirement : IAuthorizationRequirement {}

public static class OrgOperations {
    public static readonly OrgCreateRequirement
    Create = new();
    public static readonly OrgOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly OrgOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly OrgOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly OrgListRequirement
    List = new () ;
}

public class OrgListHandler : AuthorizationHandler<OrgOperationRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrgOperationRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class OrgCreateHandler : AuthorizationHandler<OrgCreateRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrgCreateRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class OrgAuthorizationHandler : AuthorizationHandler<OrgOperationRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrgOperationRequirement requirement,
        OrgKey orgKey) {
        if (context.User == null || orgKey.Id == null) {
            return Task.CompletedTask;
        }

        // If we're not asking for a specific operation, return.
        if (requirement.Name != CrudlOperationNames.Create &&
            requirement.Name != CrudlOperationNames.Read &&
            requirement.Name != CrudlOperationNames.Update &&
            requirement.Name != CrudlOperationNames.Delete &&
            requirement.Name != CrudlOperationNames.List) {
            return Task.CompletedTask;
        }

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? "")) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
