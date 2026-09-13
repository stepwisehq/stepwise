using System.ComponentModel.DataAnnotations;

namespace StepWise.Data.Models;

public class FtsRewrite {
    [Key]public required string
    Target { get; set; }
    public required string
    Substitute { get; set; }
}