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
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly WorkspaceOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly WorkspaceOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly WorkspaceListRequirement
    List = new ();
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

public class WorkspaceCreateHandler : AuthorizationHandler<WorkspaceCreateRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WorkspaceCreateRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class WorkspaceListHandler : AuthorizationHandler<WorkspaceListRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        WorkspaceListRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}