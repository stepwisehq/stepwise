namespace StepWise.Authorization;

public class CrudlOperationNames {
    public static readonly string Create = "Create";
    public static readonly string Read = "Read";

    public static readonly string Update = "Update";
    public static readonly string Delete = "Delete";
    public static readonly string List = "List";
}


public static class CrudlOperations {
    public static readonly OrgCreateRequirement
    Create = new();
    public static readonly OrgOperationRequirement
    Read =  new () {Name=CrudlOperationNames.Read};
    public static readonly OrgOperationRequirement
    Update = new (){Name=CrudlOperationNames.Update};
    public static readonly OrgOperationRequirement
    Delete = new () {Name=CrudlOperationNames.Delete};
    public static readonly OrgListRequirement
    List = new () ;
}