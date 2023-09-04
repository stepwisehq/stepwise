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
    Read =  new () {Name=FileOperationNames.ReadOperationName};
    public static readonly FileOperationRequirement
    Update = new (){Name=FileOperationNames.UpdateOperationName};
    public static readonly FileOperationRequirement
    Delete = new () {Name=FileOperationNames.DeleteOperationName};
    public static readonly FileLisRequirement
    List = new ();
}

public class FileOperationNames {
    public static readonly string CreateOperationName = "Create";
    public static readonly string ReadOperationName = "Read";

    public static readonly string UpdateOperationName = "Update";
    public static readonly string DeleteOperationName = "Delete";
    public static readonly string ListWorkspaceRunbooksOperationName = "List";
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
        if (requirement.Name != FileOperationNames.CreateOperationName &&
            requirement.Name != FileOperationNames.ReadOperationName &&
            requirement.Name != FileOperationNames.UpdateOperationName &&
            requirement.Name != FileOperationNames.DeleteOperationName &&
            requirement.Name != FileOperationNames.ListWorkspaceRunbooksOperationName) {
            return Task.CompletedTask;
        }

        if (context.User.HasClaim(ClaimTypes.OrgIdentifier, resource.OrgId.ToString())) {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
