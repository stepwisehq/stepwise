using System.ComponentModel.DataAnnotations.Schema;
using StepWise.Server.Orchestration;

namespace StepWise.Data.Models;


public class Workflow {
    public int
    Id { get; set; }
    
    public Org?
    Org { get; init; }
    public required int OrgId { get; set; }
    
    public required string
    Name { get; init; }
    
    [Column(TypeName = "json")]
    public required string
    Definition { get; init; }
}

