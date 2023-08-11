namespace StepWise.Data.Extensions;

public interface IParentable<TEntity, TId> {
    public TEntity? Parent { get; set; }
    public TId? ParentId { get; set; }
}


public static class ParentableExtensions {

}