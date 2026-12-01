using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class JobOperationRequirement: OperationAuthorizationRequirement {}

public class JobListRequirement : IAuthorizationRequirement {}
public class JobCreateRequirement : IAuthorizationRequirement {}

public static class JobOperations {
    public static readonly JobCreateRequirement
    Create = new();
    public static readonly JobOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly JobOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly JobOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly JobListRequirement
    List = new ();
}

public class JobListHandler : AuthorizationHandler<JobListRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        JobListRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(SWClaimTypes.Org, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class JobCreateHandler : AuthorizationHandler<JobCreateRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        JobCreateRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(SWClaimTypes.Org, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class JobAuthorizationHandler : AuthorizationHandler<JobOperationRequirement, Job> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        JobOperationRequirement requirement,
        Job resource) {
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

        if (context.User.HasClaim(SWClaimTypes.Org, resource.OrgId.ToString())) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
