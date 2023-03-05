using System.ComponentModel.DataAnnotations;


namespace StepWise.Data.Models;

public class Workspace {
    public int
    Id { get; init; }

    required public string
    Name { get; init; }

    required public Org
    Org { get; init; }
    public int OrgId { get; set; }
}