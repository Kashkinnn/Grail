using Grail.Application.Models;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence;
using Grail.Infrastructure.Persistence.Repositories;
using Grail.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Grail.Infrastructure;

internal sealed record GrailDatabaseInfo(bool IsPostgres, string ProviderDisplayName, string SearchDisplayName) : IGrailDatabaseInfo;

internal sealed class GuestUserContext : IGrailUserContext
{
    public Task<GrailUserInfo> GetCurrentUserAsync(CancellationToken ct = default)
        => Task.FromResult(GrailUserInfo.Guest);
}

public static class DependencyInjection
{
    public static IServiceCollection AddGrailInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var dbSettings = PostgresConnectionStringHelper.ResolveConnectionSettings(configuration);

        if (dbSettings.IsPostgres)
        {
            services.AddSingleton<IGrailDatabaseInfo>(
                new GrailDatabaseInfo(true, "Supabase PostgreSQL", "POSTGRES FTS"));

            services.AddDbContextFactory<GrailDbContext>(options =>
            {
                options.UseNpgsql(dbSettings.RuntimeConnectionString, b =>
                {
                    b.MigrationsAssembly(typeof(GrailDbContext).Assembly.FullName);
                    b.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
                });
            });
            services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<GrailDbContext>>().CreateDbContext());

            services.AddScoped<PostgresSearchService>();
            services.AddScoped<ISearchService>(sp => sp.GetRequiredService<PostgresSearchService>());
            services.AddScoped<ISearchIndexer>(sp => sp.GetRequiredService<PostgresSearchService>());
        }
        else
        {
            services.AddSingleton<IGrailDatabaseInfo>(
                new GrailDatabaseInfo(false, "SQLite", "SQLITE FTS5"));
            services.AddSingleton<SqlitePragmaInterceptor>();

            services.AddDbContextFactory<GrailDbContext>((sp, options) =>
            {
                options.UseSqlite(dbSettings.RuntimeConnectionString, b => b.MigrationsAssembly(typeof(GrailDbContext).Assembly.FullName));
                options.AddInterceptors(sp.GetRequiredService<SqlitePragmaInterceptor>());
            });
            services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<GrailDbContext>>().CreateDbContext());

            services.AddScoped<SqliteFtsSearchService>();
            services.AddScoped<ISearchService>(sp => sp.GetRequiredService<SqliteFtsSearchService>());
            services.AddScoped<ISearchIndexer>(sp => sp.GetRequiredService<SqliteFtsSearchService>());
        }

        services.AddSingleton<IResourceCatalogService, ResourceCatalogService>();
        services.AddSingleton<SupabaseOptions>();
        services.AddHttpClient("Supabase");
        services.AddScoped<ISupabaseAuthService, SupabaseAuthService>();
        services.AddScoped<IGrailUserContext, GuestUserContext>();

        services.AddScoped<ICodexRepository, CodexRepository>();
        services.AddScoped<IMechanicRepository, MechanicRepository>();
        services.AddScoped<IBlueprintRepository, BlueprintRepository>();
        services.AddScoped<IDemonstrationRepository, DemonstrationRepository>();
        services.AddScoped<IProjectTemplateRepository, ProjectTemplateRepository>();
        services.AddScoped<ISnippetRepository>(sp => new SnippetRepository(
            sp.GetRequiredService<IDbContextFactory<GrailDbContext>>(),
            sp.GetService<IGrailUserContext>()));
        services.AddScoped<IPersonalizationRepository>(sp => new PersonalizationRepository(
            sp.GetRequiredService<IDbContextFactory<GrailDbContext>>(),
            sp.GetService<IGrailUserContext>()));

        services.AddScoped<IForgeService, ForgeService>();
        services.AddSingleton<IMarkdownService, MarkdownService>();

        return services;
    }
}
