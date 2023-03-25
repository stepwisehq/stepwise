using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class WorkspaceOperationRequirement: OperationAuthorizationRequirement {}

public static class WorkspaceOperations {
    public static readonly WorkspaceOperationRequirement
    Create = new() { Name=WorkspaceOperationNames.CreateOperationName};
    public static readonly WorkspaceOperationRequirement
    Read =  new () {Name=WorkspaceOperationNames.ReadOperationName};
    public static readonly WorkspaceOperationRequirement
    Update = new (){Name=WorkspaceOperationNames.UpdateOperationName};
    public static readonly WorkspaceOperationRequirement
    Delete = new () {Name=WorkspaceOperationNames.DeleteOperationName};
    public static readonly WorkspaceOperationRequirement
    ListWorkspaceRunbooks = new () {Name=WorkspaceOperationNames.ListWorkspaceRunbooksOperationName};
    // public static OperationAuthorizationRequirement Approve =
    //   new OperationAuthorizationRequirement {Name=Constants.ApproveOperationName};
    // public static OperationAuthorizationRequirement Reject =
    //   new OperationAuthorizationRequirement {Name=Constants.RejectOperationName};
}

public class WorkspaceOperationNames {
    public static readonly string CreateOperationName = "Create";
    public static readonly string ReadOperationName = "Read";

    public static readonly string UpdateOperationName = "Update";
    public static readonly string DeleteOperationName = "Delete";
    public static readonly string ListWorkspaceRunbooksOperationName = "List";
    // public static readonly string ApproveOperationName = "Approve";
    // public static readonly string RejectOperationName = "Reject";

    public static readonly string ContactAdministratorsRole =
                                                            "ContactAdministrators";
    public static readonly string ContactManagersRole = "ContactManagers";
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

        // if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.Id.ToString())) {
        //     context.Succeed(requirement);
        // }

        // if (context.User.IsInRole(Constants.ContactManagersRole)) {
        //     context.Succeed(requirement);
        // }

        return Task.CompletedTask;
    }
}
