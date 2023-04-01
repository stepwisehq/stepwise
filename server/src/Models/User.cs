using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace StepWise.Data.Models;

public class ApplicationUser : IdentityUser<Guid> {
    public Org?
    Org { get; init; }
    public required int OrgId { get; set; }
}