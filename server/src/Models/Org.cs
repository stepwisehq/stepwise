using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace StepWise.Data.Models;

[Table("Orgs")]
public class Organization {
    public int
    Id { get; init; }

    required public string
    Name { get; init; }
}