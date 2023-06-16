using LexoAlgorithm;
using StepWise.Data.Extensions;

namespace StepWise.Data.Models;

public class ItemContainer : IRankContainer {
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Max { get; set; } = LexoRank.Max().ToString();
    public string Min { get; set; } = LexoRank.Min().ToString();
}