using Grail.Application.Models;
using Grail.Application.Services;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence;
using Grail.Infrastructure.Persistence.Repositories;
using Grail.Infrastructure.Services;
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

        services.AddSingleton<IResourceCatalogService, ResourceCatalogService>();
        services.AddScoped<ICodexRepository, CodexRepository>();
        services.AddScoped<IMechanicRepository, MechanicRepository>();
        services.AddScoped<IBlueprintRepository, BlueprintRepository>();
        services.AddScoped<IDemonstrationRepository, DemonstrationRepository>();
        services.AddScoped<IProjectTemplateRepository, ProjectTemplateRepository>();
        services.AddScoped<ISnippetRepository, SnippetRepository>();
        services.AddScoped<IPersonalizationRepository, PersonalizationRepository>();

        services.AddScoped<SqliteFtsSearchService>();
        services.AddScoped<ISearchService>(sp => sp.GetRequiredService<SqliteFtsSearchService>());
        services.AddScoped<IForgeService, ForgeService>();
        services.AddSingleton<IMarkdownService, MarkdownService>();
        services.AddScoped<DashboardService>();

        return services;
    }
}
