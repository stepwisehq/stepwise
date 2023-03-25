using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class OrgOperationRequirement: OperationAuthorizationRequirement {}

public class OrgListRunbooksRequirement : IAuthorizationRequirement {}

public static class OrgOperations {
    public static readonly OrgOperationRequirement
    Create = new() { Name=OrgOperationNames.CreateOperationName};
    public static readonly OrgOperationRequirement
    Read =  new () {Name=OrgOperationNames.ReadOperationName};
    public static readonly OrgOperationRequirement
    Update = new (){Name=OrgOperationNames.UpdateOperationName};
    public static readonly OrgOperationRequirement
    Delete = new () {Name=OrgOperationNames.DeleteOperationName};
    public static readonly OrgListRunbooksRequirement ListRunbooks = new();
    // public static OperationAuthorizationRequirement Approve =
    //   new OperationAuthorizationRequirement {Name=Constants.ApproveOperationName};
    // public static OperationAuthorizationRequirement Reject =
    //   new OperationAuthorizationRequirement {Name=Constants.RejectOperationName};
}

public class OrgOperationNames {
    public static readonly string CreateOperationName = "Create";
    public static readonly string ReadOperationName = "Read";

    public static readonly string UpdateOperationName = "Update";
    public static readonly string DeleteOperationName = "Delete";
    public static readonly string ListOrgRunbooksOperationName = "List";
    // public static readonly string ApproveOperationName = "Approve";
    // public static readonly string RejectOperationName = "Reject";

    public static readonly string ContactAdministratorsRole =
                                                            "ContactAdministrators";
    public static readonly string ContactManagersRole = "ContactManagers";
}

public class OrgListRunbooksHandler : AuthorizationHandler<OrgListRunbooksRequirement, int> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrgListRunbooksRequirement requirement,
        int resource) {

        if (context.User == null || resource == null) {
            return Task.CompletedTask;
        }

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.ToString())) {
            context.Succeed(requirement);
        }

        // if (context.User.IsInRole(Constants.ContactManagersRole)) {
        //     context.Succeed(requirement);
        // }

        return Task.CompletedTask;
    }
}
