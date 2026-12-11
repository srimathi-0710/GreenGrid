using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GreenGrid.Infrastructure.Persistence;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GreenGridDbContext>
{
    public GreenGridDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<GreenGridDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("GREENGRID_CONNECTION_STRING")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=GreenGridSolarDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        optionsBuilder.UseSqlServer(connectionString);
        return new GreenGridDbContext(optionsBuilder.Options);
    }
}
