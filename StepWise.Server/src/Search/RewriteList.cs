
namespace StepWise.Services.FullTextSearch;


public static class RewriteList {
    public static Dictionary<string, string> Synonyms { get; } = new() {
        ["database"] = "db",
        ["golang"] = "go",
        ["kubernetes"] = "k8s",
        ["typescript"] = "ts",
    };
}