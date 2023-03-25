using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Data.Models;

namespace StepWise.Authorization;

public class RunbookOperationRequirement: OperationAuthorizationRequirement {}

public static class RunbookOperations {
    public static readonly RunbookOperationRequirement
    Create = new() { Name=RunbookOperationNames.CreateOperationName};
    public static readonly RunbookOperationRequirement
    Read =  new () {Name=RunbookOperationNames.ReadOperationName};
    public static readonly RunbookOperationRequirement
    Update = new (){Name=RunbookOperationNames.UpdateOperationName};
    public static readonly RunbookOperationRequirement
    Delete = new () {Name=RunbookOperationNames.DeleteOperationName};
    // public static OperationAuthorizationRequirement Approve =
    //   new OperationAuthorizationRequirement {Name=Constants.ApproveOperationName};
    // public static OperationAuthorizationRequirement Reject =
    //   new OperationAuthorizationRequirement {Name=Constants.RejectOperationName};
}

public class RunbookOperationNames {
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


        return Task.CompletedTask;
    }
}
