using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace StepWise.Data.Models;

public class ApplicationUser : IdentityUser<Guid> {
    public Organization?
    Org { get; init; }
    public required int OrgId { get; set; }
}