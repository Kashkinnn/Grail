using Grail.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Grail.Tests;

public sealed class PostgresConnectionStringHelperTests
{
    [Fact]
    public void ResolveConnectionSettings_DetectsSqliteByDefault()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:GrailDb"] = "Data Source=grail.db"
            })
            .Build();

        var settings = PostgresConnectionStringHelper.ResolveConnectionSettings(config);

        Assert.False(settings.IsPostgres);
        Assert.Equal("Data Source=grail.db", settings.RuntimeConnectionString);
    }

    [Fact]
    public void ResolveConnectionSettings_ParsesSupabaseTransactionPoolerAndDecodesPassword()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DATABASE_URL"] = "postgresql://postgres.projref:p%40ss%23word%21@aws-1-ap-southeast-1.pooler.supabase.com:6543/postgres?pgbouncer=true",
                ["DIRECT_URL"] = "postgresql://postgres.projref:p%40ss%23word%21@aws-1-ap-southeast-1.pooler.supabase.com:5432/postgres"
            })
            .Build();

        var settings = PostgresConnectionStringHelper.ResolveConnectionSettings(config);

        Assert.True(settings.IsPostgres);

        var runtime = new NpgsqlConnectionStringBuilder(settings.RuntimeConnectionString);
        Assert.Equal("aws-1-ap-southeast-1.pooler.supabase.com", runtime.Host);
        Assert.Equal(6543, runtime.Port);
        Assert.Equal("postgres", runtime.Database);
        Assert.Equal("postgres.projref", runtime.Username);
        Assert.Equal("p@ss#word!", runtime.Password);
        Assert.Equal(SslMode.Require, runtime.SslMode);
        Assert.Equal(0, runtime.MaxAutoPrepare);
        Assert.True(runtime.NoResetOnClose);

        var direct = new NpgsqlConnectionStringBuilder(settings.DirectConnectionString);
        Assert.Equal(5432, direct.Port);
        Assert.Equal(SslMode.Require, direct.SslMode);
        Assert.False(direct.NoResetOnClose);
    }

    [Fact]
    public void NormalizePostgresConnectionString_EnforcesSslForSupabaseHostKeyValueFormat()
    {
        var raw = "Host=db.example.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=secret";
        var normalized = PostgresConnectionStringHelper.NormalizePostgresConnectionString(raw);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal(SslMode.Require, builder.SslMode);
    }
}
