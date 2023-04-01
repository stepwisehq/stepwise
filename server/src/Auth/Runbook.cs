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
    Read =  new () {Name=RunbookOperationNames.ReadOperationName};
    public static readonly RunbookOperationRequirement
    Update = new (){Name=RunbookOperationNames.UpdateOperationName};
    public static readonly RunbookOperationRequirement
    Delete = new () {Name=RunbookOperationNames.DeleteOperationName};
    public static readonly RunbookListRequirement
    List = new ();
}

public class RunbookOperationNames {
    public static readonly string CreateOperationName = "Create";
    public static readonly string ReadOperationName = "Read";

    public static readonly string UpdateOperationName = "Update";
    public static readonly string DeleteOperationName = "Delete";
    public static readonly string ListWorkspaceRunbooksOperationName = "List";
}

public class RunbookListHandler : AuthorizationHandler<RunbookListRequirement, int?> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RunbookListRequirement requirement,
        int? org) {

        if (context.User == null || org == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, org.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class RunbookCreateHandler : AuthorizationHandler<RunbookCreateRequirement, int?> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RunbookCreateRequirement requirement,
        int? org) {

        if (context.User == null || org == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, org.ToString() ?? ""))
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
        if (requirement.Name != RunbookOperationNames.CreateOperationName &&
            requirement.Name != RunbookOperationNames.ReadOperationName &&
            requirement.Name != RunbookOperationNames.UpdateOperationName &&
            requirement.Name != RunbookOperationNames.DeleteOperationName &&
            requirement.Name != RunbookOperationNames.ListWorkspaceRunbooksOperationName) {
            return Task.CompletedTask;
        }

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.OrgId.ToString())) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
