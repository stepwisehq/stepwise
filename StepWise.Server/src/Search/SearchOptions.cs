namespace StepWise.Search;

public class SearchOptions
{
    public const string SectionName = "Search";

    public bool SemanticEnabled { get; set; }

    // Pages that match by meaning only are hidden below this cosine similarity (0–1); keyword matches always show.
    public double MinSemanticSimilarity { get; set; }
}
