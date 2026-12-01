
namespace StepWise.Data.Models.Intefaces;


public interface ITemporal {
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
