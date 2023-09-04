using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization;

using StepWise.Security;
using StepWise.Data.Models;

namespace StepWise.Authorization;

public class FileOperationRequirement: OperationAuthorizationRequirement {}

public class FileLisRequirement : IAuthorizationRequirement {}
public class FileCreateRequirement : IAuthorizationRequirement {}

public static class FileOperations {
    public static readonly FileCreateRequirement
    Create = new();
    public static readonly FileOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly FileOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly FileOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly FileLisRequirement
    List = new ();
}

public class FileListHandler : AuthorizationHandler<FileLisRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        FileLisRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class FileCreateHandler : AuthorizationHandler<FileLisRequirement, OrgKey> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        FileLisRequirement requirement,
        OrgKey orgKey) {

        if (context.User == null || orgKey.Id == null)
            return Task.CompletedTask;

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, orgKey.Id.ToString() ?? ""))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public class FileAuthorizationHandler : AuthorizationHandler<FileOperationRequirement, Blob> {
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        FileOperationRequirement requirement,
        Blob resource) {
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
