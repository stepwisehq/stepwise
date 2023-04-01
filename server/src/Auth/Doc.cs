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
    Read =  new () {Name=DocOperationNames.ReadOperationName};
    public static readonly DocOperationRequirement
    Update = new (){Name=DocOperationNames.UpdateOperationName};
    public static readonly DocOperationRequirement
    Delete = new () {Name=DocOperationNames.DeleteOperationName};
    public static readonly DocListRequirement
    List = new ();
}

public class DocOperationNames {
    public static readonly string CreateOperationName = "Create";
    public static readonly string ReadOperationName = "Read";

    public static readonly string UpdateOperationName = "Update";
    public static readonly string DeleteOperationName = "Delete";
    public static readonly string ListWorkspaceRunbooksOperationName = "List";
}

public class DocListHandler : AuthorizationHandler<DocOperationRequirement, int?> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocOperationRequirement requirement,
        int? org) {

        if (context.User == null || org == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, org.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class DocCreateHandler : AuthorizationHandler<DocListRequirement, int?> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DocListRequirement requirement,
        int? org) {

        if (context.User == null || org == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, org.ToString() ?? ""))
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
        if (requirement.Name != DocOperationNames.CreateOperationName &&
            requirement.Name != DocOperationNames.ReadOperationName &&
            requirement.Name != DocOperationNames.UpdateOperationName &&
            requirement.Name != DocOperationNames.DeleteOperationName &&
            requirement.Name != DocOperationNames.ListWorkspaceRunbooksOperationName) {
            return Task.CompletedTask;
        }

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.OrgId.ToString())) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
