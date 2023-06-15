using LexoAlgorithm;
using StepWise.Data.Extensions;

namespace StepWise.Data.Models;

public class RankContainer : IRankContainer {
    public required Guid Id { get; set; }
    public string Max { get; set; } = LexoRank.Max().ToString();
    public string Min { get; set; } = LexoRank.Min().ToString();
}