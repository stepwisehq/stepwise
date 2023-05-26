namespace StepWise.Configuration.Options;

public record StepWiseOptions
{
    public StepWiseDataOptions
    Data { get; set; } = new();
}

public record StepWiseDataOptions {
    public bool
    AutoMigrate { get; set; }
    public string?
    DbHost { get; set; }
    public string?
    DbUsername { get; set; }
    public string?
    DbPassword { get; set; }
}