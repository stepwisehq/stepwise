namespace StepWise.Orchestration;


public enum StepType {
    Task = 0,
    Input = 1,
    Pass = 2,
    Success = 3,
    Fail = 4,
    Group = 5,
}

public enum InputMode {
    UiOnly = 0,
    ApiOnly = 1,
    ApiAndUi = 2,
}

public enum InputType {
    Boolean = 0,
    Text = 1,
    Doc = 2,
    Number = 3,
    Date = 4,
    File = 5,
    Approval = 6,
    Ack = 7,
    String = 8,
    Float = 9,
    Int = 10,
}

public interface IInput<T> {
    public InputType
    Type { get; }
    public InputMode
    Mode { get; init; }
    public string?
    Name { get; init; }
    public string?
    Description { get; init; }
    public T Default { get; init; }
}