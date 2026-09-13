namespace StepWise.Server;

public interface IOrgAccessor {
    public int Id { get; }
}

public record OrgAccessor : IOrgAccessor {
    public int Id { get; set; }
}