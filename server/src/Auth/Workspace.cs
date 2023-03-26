using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class WorkspaceOperationRequirement: OperationAuthorizationRequirement {}

public class WorkspaceListRequirement: OperationAuthorizationRequirement {}
public class WorkspaceCreateRequirement: OperationAuthorizationRequirement {}



public static class WorkspaceOperations {
    public static readonly WorkspaceCreateRequirement
    Create = new();
    public static readonly WorkspaceOperationRequirement
    Read =  new () {Name=WorkspaceOperationNames.ReadOperationName};
    public static readonly WorkspaceOperationRequirement
    Update = new (){Name=WorkspaceOperationNames.UpdateOperationName};
    public static readonly WorkspaceOperationRequirement
    Delete = new () {Name=WorkspaceOperationNames.DeleteOperationName};
    public static readonly WorkspaceListRequirement
    List = new ();
}

public class WorkspaceOperationNames {
    public static readonly string CreateOperationName = "Create";
    public static readonly string ReadOperationName = "Read";

    public static readonly string UpdateOperationName = "Update";
    public static readonly string DeleteOperationName = "Delete";
    public static readonly string ListWorkspaceRunbooksOperationName = "List";
}

public class WorkspaceAuthorizationHandler : AuthorizationHandler<WorkspaceOperationRequirement, Workspace> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WorkspaceOperationRequirement requirement,
        Workspace resource) {

        if (context.User == null || resource == null) {
            return Task.CompletedTask;
        }

        // If we're not asking for a specific operation, return.
        if (requirement.Name != WorkspaceOperationNames.CreateOperationName &&
            requirement.Name != WorkspaceOperationNames.ReadOperationName &&
            requirement.Name != WorkspaceOperationNames.UpdateOperationName &&
            requirement.Name != WorkspaceOperationNames.DeleteOperationName &&
            requirement.Name != WorkspaceOperationNames.ListWorkspaceRunbooksOperationName) {
            return Task.CompletedTask;
        }

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.OrgId.ToString())) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public class WorkspaceCreateHandler : AuthorizationHandler<WorkspaceCreateRequirement, int?> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WorkspaceCreateRequirement requirement,
        int? org) {

        if (context.User == null || org == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, org.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class WorkspaceListHandler : AuthorizationHandler<WorkspaceListRequirement, int?> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WorkspaceListRequirement requirement,
        int? org) {

        if (context.User == null || org == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, org.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}