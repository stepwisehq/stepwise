using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;

public class ApplicationUser : IdentityUser<Guid> {}