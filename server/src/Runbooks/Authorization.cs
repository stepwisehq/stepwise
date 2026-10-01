using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class PageOperationRequirement: OperationAuthorizationRequirement {}

public class PageListRequirement : IAuthorizationRequirement {}
public class PageCreateRequirement : IAuthorizationRequirement {}

public static class PageOperations {
    public static readonly PageCreateRequirement
    Create = new();
    public static readonly PageOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly PageOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly PageOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly PageListRequirement
    List = new ();
}

public class PageListHandler : AuthorizationHandler<PageListRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PageListRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(SWClaimTypes.Org, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class PageCreateHandler : AuthorizationHandler<PageCreateRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PageCreateRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(SWClaimTypes.Org, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class PageAuthorizationHandler : AuthorizationHandler<PageOperationRequirement, Page> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PageOperationRequirement requirement,
        Page resource) {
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
