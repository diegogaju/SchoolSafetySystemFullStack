using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

namespace SchoolSafetyManagementSystem.Data;

public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        var connectionString = "Server=localhost;Port=3306;Database=SchoolSafetyManagementSystem;User=root;Password=;";

        optionsBuilder.UseMySql(
            connectionString,
            new MariaDbServerVersion(new Version(10, 4, 32)));

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
