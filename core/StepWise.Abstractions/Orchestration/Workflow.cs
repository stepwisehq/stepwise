namespace StepWise.Orchestration;


public enum StepType {
    Task = 0,
    Prompt = 1,
    Pass = 2,
    Success = 3,
    Fail = 4,
    Group = 5,
}

public enum PromptMode {
    UiOnly = 0,
    ApiOnly = 1,
    ApiAndUi = 2,
}

public enum PromptType {
    Boolean = 0,
    Text = 1,
    Doc = 2,
    Number = 3,
    Date = 4,
    File = 5,
    Approval = 6,
    Ack = 7,
}

public interface IPrompt<T> {
    public PromptType
    Type { get; }
    public PromptMode
    Mode { get; init; }
    public string?
    Name { get; init; }
    public string?
    Description { get; init; }
    public T Default { get; init; }
}