namespace StepWise.Data.Models;

public class Job {
    public int OrgId { get; init; }
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Key { get; init; }
    public required string Kind { get; init; }
    public Guid Reservation { get; set; }
    public DateTime VisibleAt { get; set; } = DateTime.UtcNow;
}