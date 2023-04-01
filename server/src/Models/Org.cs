using System.ComponentModel.DataAnnotations;


namespace StepWise.Data.Models;

public class Org {
    public int
    Id { get; init; }

    required public string
    Name { get; init; }
}