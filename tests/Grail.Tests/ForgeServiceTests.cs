using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using Grail.Core.Entities;
using Grail.Core.Interfaces;
using Grail.Infrastructure.Persistence.Seed;
using Grail.Infrastructure.Services;

namespace Grail.Tests;

public sealed class ForgeServiceTests
{
    private sealed class FakeTemplateRepo : IProjectTemplateRepository
    {
        private readonly IReadOnlyList<ProjectTemplate> _all = TemplatesSeedData.GetAll();
        public Task<IReadOnlyList<ProjectTemplate>> GetAllAsync(Core.Enums.EngineKind? engine = null, CancellationToken ct = default)
            => Task.FromResult(_all);
        public Task<ProjectTemplate?> GetBySlugAsync(string slug, CancellationToken ct = default)
            => Task.FromResult(_all.FirstOrDefault(x => x.Slug == slug));
    }

    [Theory]
    [InlineData("MyGame", true)]
    [InlineData("Space_Shooter_2D", true)]
    [InlineData("", false)]
    [InlineData("1Game", false)]
    [InlineData("My-Game", false)]
    [InlineData("../evil", false)]
    [InlineData("CON", false)]
    [InlineData("con", false)]
    [InlineData("PRN", false)]
    [InlineData("AUX", false)]
    [InlineData("NUL", false)]
    [InlineData("COM1", false)]
    [InlineData("LPT9", false)]
    public void ValidateProjectName_EnforcesAllowlistAndReservedNames(string name, bool expectedValid)
    {
        var forge = new ForgeService(new FakeTemplateRepo());
        var valid = forge.ValidateProjectName(name, out _);
        Assert.Equal(expectedValid, valid);
    }

    [Fact]
    public async Task BuildArchiveAsync_IsDeterministicAcrossRepeatedCalls()
    {
        var forge = new ForgeService(new FakeTemplateRepo());
        var r1 = await forge.BuildArchiveAsync("godot-2d-platformer", "GrailHero");
        var r2 = await forge.BuildArchiveAsync("godot-2d-platformer", "GrailHero");

        Assert.True(r1.Success);
        Assert.Equal(r1.Sha256, r2.Sha256);
        Assert.Equal(r1.Content, r2.Content);
    }

    [Fact]
    public async Task BuildArchiveAsync_AllEightTemplatesProduceValidArchives()
    {
        var forge = new ForgeService(new FakeTemplateRepo());
        var all = TemplatesSeedData.GetAll();
        Assert.Equal(8, all.Count);

        foreach (var tpl in all)
        {
            var result = await forge.BuildArchiveAsync(tpl.Slug, "GrailCheck");
            Assert.True(result.Success, $"Failed to build {tpl.Slug}: {result.ErrorMessage}");
            Assert.NotEmpty(result.Content);

            using var ms = new MemoryStream(result.Content);
            using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
            var names = zip.Entries.Select(e => e.FullName).ToList();

            Assert.Contains("GrailCheck/README.md", names);
            Assert.Contains("GrailCheck/LICENSE", names);
            Assert.All(names, n => Assert.DoesNotContain("..", n));
        }
    }

    [Fact]
    public async Task UnityArchive_HasCompleteUniqueMetaGuids()
    {
        var forge = new ForgeService(new FakeTemplateRepo());
        var result = await forge.BuildArchiveAsync("unity-2d-platformer", "UnityCheck");
        Assert.True(result.Success);

        using var ms = new MemoryStream(result.Content);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var entries = zip.Entries.ToDictionary(e => e.FullName, e => e);

        var assetScripts = entries.Keys.Where(k => k.StartsWith("UnityCheck/Assets/") && !k.EndsWith(".meta")).ToList();
        Assert.NotEmpty(assetScripts);

        var guids = new HashSet<string>();
        foreach (var script in assetScripts)
        {
            Assert.True(entries.ContainsKey($"{script}.meta"), $"Missing .meta for {script}");
            using var reader = new StreamReader(entries[$"{script}.meta"].Open());
            var text = await reader.ReadToEndAsync();
            var guidLine = text.Split('\n').First(l => l.StartsWith("guid:"));
            var guid = guidLine["guid:".Length..].Trim();
            Assert.Matches("^[0-9a-f]{32}$", guid);
            Assert.True(guids.Add(guid), $"Duplicate GUID {guid}");
        }
    }

    [Fact]
    public async Task UnrealArchive_HasValidUprojectAndGeneratedHeaderOrder()
    {
        var forge = new ForgeService(new FakeTemplateRepo());
        var result = await forge.BuildArchiveAsync("unreal-third-person", "UnrealCheck");
        Assert.True(result.Success);

        using var ms = new MemoryStream(result.Content);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var uprojectEntry = zip.GetEntry("UnrealCheck/UnrealCheck.uproject");
        Assert.NotNull(uprojectEntry);

        using (var sr = new StreamReader(uprojectEntry!.Open()))
        {
            var json = await sr.ReadToEndAsync();
            using var doc = JsonDocument.Parse(json);
            Assert.Equal("UnrealCheck", doc.RootElement.GetProperty("Modules")[0].GetProperty("Name").GetString());
        }

        var headerEntry = zip.GetEntry("UnrealCheck/Source/UnrealCheck/GrailCharacter.h");
        Assert.NotNull(headerEntry);
        using (var sr = new StreamReader(headerEntry!.Open()))
        {
            var headerText = await sr.ReadToEndAsync();
            var includes = headerText.Split('\n').Where(l => l.TrimStart().StartsWith("#include")).ToList();
            Assert.Contains("GrailCharacter.generated.h", includes[^1]);
            Assert.Contains("UNREALCHECK_API", headerText);
        }
    }

    [Fact]
    public async Task CSharpFsmArchive_CompilesWithDotnetBuild()
    {
        var forge = new ForgeService(new FakeTemplateRepo());
        var result = await forge.BuildArchiveAsync("csharp-finite-state-machine", "FsmVerify");
        Assert.True(result.Success);

        var tempDir = Path.Combine(Path.GetTempPath(), $"grail-fsm-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var zipPath = Path.Combine(tempDir, "fsm.zip");
            await File.WriteAllBytesAsync(zipPath, result.Content);
            ZipFile.ExtractToDirectory(zipPath, tempDir);

            var projDir = Path.Combine(tempDir, "FsmVerify");
            var psi = new ProcessStartInfo("dotnet", "build --nologo")
            {
                WorkingDirectory = projDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            using var proc = Process.Start(psi)!;
            await proc.WaitForExitAsync();
            Assert.Equal(0, proc.ExitCode);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
