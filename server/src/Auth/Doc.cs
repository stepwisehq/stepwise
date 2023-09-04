using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class DocOperationRequirement: OperationAuthorizationRequirement {}

public class DocListRequirement : IAuthorizationRequirement {}
public class DocCreateRequirement : IAuthorizationRequirement {}

public static class DocOperations {
    public static readonly DocCreateRequirement
    Create = new();
    public static readonly DocOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly DocOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly DocOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly DocListRequirement
    List = new ();
}

public class DocListHandler : AuthorizationHandler<DocOperationRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocOperationRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class DocCreateHandler : AuthorizationHandler<DocListRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocListRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class DocAuthorizationHandler : AuthorizationHandler<DocOperationRequirement, Doc> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocOperationRequirement requirement,
        Doc resource) {
        if (context.User == null || resource == null) {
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

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.OrgId.ToString())) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
