using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class RunbookOperationRequirement: OperationAuthorizationRequirement {}

public class RunbookListRequirement : IAuthorizationRequirement {}
public class RunbookCreateRequirement : IAuthorizationRequirement {}

public static class RunbookOperations {
    public static readonly RunbookCreateRequirement
    Create = new();
    public static readonly RunbookOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly RunbookOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly RunbookOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly RunbookListRequirement
    List = new ();
}

public class RunbookListHandler : AuthorizationHandler<RunbookListRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RunbookListRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class RunbookCreateHandler : AuthorizationHandler<RunbookCreateRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RunbookCreateRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class RunbookAuthorizationHandler : AuthorizationHandler<RunbookOperationRequirement, Runbook> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RunbookOperationRequirement requirement,
        Runbook resource) {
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
