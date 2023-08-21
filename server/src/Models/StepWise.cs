

using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;

[Table("stepwise_system")]
public class StepWiseSystem {
    public int Id { get; init; }
    public bool IsInitialized { get; set; }
}