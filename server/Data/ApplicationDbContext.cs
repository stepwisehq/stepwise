using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data;

public class ApplicationDbContext : IdentityDbContext
{

    public DbSet<Runbook> Runbooks { get; set; }
    public DbSet<Company> Companies { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
}

public class Runbook {
    public int RunbookId { get; set; }
    public string Name { get; set; }

}

public class Company {
    public int CompanyId { get; set; }
    public string Name { get; set; }

}