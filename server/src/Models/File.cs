using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;


public class File {
    public required Guid
    Id { get; init; }

    public required byte[]
    Content { get; init; }
}
