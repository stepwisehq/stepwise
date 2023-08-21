
namespace StepWise.Services.FullTextSearch;


public static class RewriteList {
    public static Dictionary<string, string> Synonyms { get; } = new() {
        ["database"] = "db",
        ["kubernetes"] = "k8s",
    };
}