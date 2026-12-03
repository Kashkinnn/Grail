using Grail.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Grail.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddGrailInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("GrailDb") ?? "Data Source=grail.db";

        services.AddSingleton<SqlitePragmaInterceptor>();

        services.AddDbContext<GrailDbContext>((sp, options) =>
        {
            options.UseSqlite(connectionString, b => b.MigrationsAssembly(typeof(GrailDbContext).Assembly.FullName));
            options.AddInterceptors(sp.GetRequiredService<SqlitePragmaInterceptor>());
        });

        return services;
    }
}
