using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Grail.Infrastructure.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<GrailDbContext>
{
    public GrailDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<GrailDbContext>();
        optionsBuilder.UseSqlite("Data Source=grail.db");
        return new GrailDbContext(optionsBuilder.Options);
    }
}
