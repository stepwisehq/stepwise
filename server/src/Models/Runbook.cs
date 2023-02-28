using System.ComponentModel.DataAnnotations;


namespace StepWise.Data.Models;

public class Runbook {
    [Required]public required int
    Id { get; set; }

    [Required]public required string
    Name { get; set; }

    public Doc
    Doc { get; set; } = new Doc();

    public int
    DocId { get; set; }
}