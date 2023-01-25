using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data;

public class StepWiseDbContext : IdentityDbContext
{

    public DbSet<Runbook> Runbooks { get; set; } = null!;
    public DbSet<Company> Companies { get; set; } = null!;

    public StepWiseDbContext(DbContextOptions<StepWiseDbContext> options)
        : base(options)
    {
    }
}

public class Runbook {
    public int RunbookId { get; set; }
    public string? Name { get; set; }

}

public class Company {
    public int CompanyId { get; set; }
    public string? Name { get; set; }

}