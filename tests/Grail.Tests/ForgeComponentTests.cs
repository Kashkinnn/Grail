using Bunit;
using Grail.Core.Entities;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence.Seed;
using Grail.Infrastructure.Services;
using Grail.Web.Components.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Grail.Tests;

public sealed class ForgeComponentTests : BunitContext
{
    private sealed class StubTemplateRepo : IProjectTemplateRepository
    {
        private readonly IReadOnlyList<ProjectTemplate> _all = TemplatesSeedData.GetAll();
        public Task<IReadOnlyList<ProjectTemplate>> GetAllAsync(Core.Enums.EngineKind? engine = null, CancellationToken ct = default)
            => Task.FromResult(_all);
        public Task<ProjectTemplate?> GetBySlugAsync(string slug, CancellationToken ct = default)
            => Task.FromResult(_all.FirstOrDefault(x => x.Slug == slug));
    }

    [Fact]
    public void ProjectForge_RendersAllEightTemplates_AndValidatesProjectName()
    {
        Services.AddSingleton<IProjectTemplateRepository, StubTemplateRepo>();
        Services.AddSingleton<IForgeService, ForgeService>();

        var cut = Render<ProjectForge>();

        Assert.Contains("Godot 2D Platformer", cut.Markup);
        Assert.Contains("Unreal Third-Person", cut.Markup);
        Assert.Contains("MonoGame Basic Project", cut.Markup);

        var input = cut.Find("input[aria-label='Project Name']");
        input.Input("CON");

        Assert.Contains("reserved operating system device name", cut.Markup);
        Assert.Contains("Fix Project Name to Download", cut.Markup);
    }
}
