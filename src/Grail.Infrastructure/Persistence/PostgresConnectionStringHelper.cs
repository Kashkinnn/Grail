using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Grail.Infrastructure.Persistence;

/// <summary>
/// Resolved database provider and normalized connection strings for runtime and migrations.
/// </summary>
public sealed record GrailConnectionSettings(
    bool IsPostgres,
    string RuntimeConnectionString,
    string DirectConnectionString);

/// <summary>
/// Resolves SQLite vs. Supabase PostgreSQL connection strings and normalizes PgBouncer/URI formats for Npgsql.
/// </summary>
public static class PostgresConnectionStringHelper
{
    public static GrailConnectionSettings ResolveConnectionSettings(IConfiguration configuration)
    {
        var rawRuntime = FirstNonEmpty(
            configuration["DATABASE_URL"],
            configuration.GetConnectionString("GrailDb"),
            "Data Source=grail.db")!;

        var rawDirect = FirstNonEmpty(
            configuration["DIRECT_URL"],
            rawRuntime)!;

        var isPostgres = IsPostgresConnectionString(rawRuntime);
        if (!isPostgres)
        {
            return new GrailConnectionSettings(false, rawRuntime, rawDirect);
        }

        return new GrailConnectionSettings(
            IsPostgres: true,
            RuntimeConnectionString: NormalizePostgresConnectionString(rawRuntime),
            DirectConnectionString: NormalizePostgresConnectionString(rawDirect));
    }

    public static bool IsPostgresConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return false;

        var trimmed = connectionString.Trim();
        return trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
               trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizePostgresConnectionString(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            throw new ArgumentException("PostgreSQL connection string cannot be empty.", nameof(raw));

        var trimmed = raw.Trim();
        NpgsqlConnectionStringBuilder builder;
        var hasPgBouncerFlag = false;

        if (trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(trimmed);
            builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
                SslMode = SslMode.Require,
                Timeout = 15,
                CommandTimeout = 30
            };

            if (string.IsNullOrWhiteSpace(builder.Database))
                builder.Database = "postgres";

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var sep = uri.UserInfo.IndexOf(':');
                if (sep >= 0)
                {
                    builder.Username = Uri.UnescapeDataString(uri.UserInfo[..sep]);
                    builder.Password = Uri.UnescapeDataString(uri.UserInfo[(sep + 1)..]);
                }
                else
                {
                    builder.Username = Uri.UnescapeDataString(uri.UserInfo);
                }
            }

            if (!string.IsNullOrEmpty(uri.Query))
            {
                var pairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
                foreach (var pair in pairs)
                {
                    var eq = pair.IndexOf('=');
                    var key = Uri.UnescapeDataString(eq >= 0 ? pair[..eq] : pair);
                    var val = eq >= 0 ? Uri.UnescapeDataString(pair[(eq + 1)..]) : "true";

                    if (key.Equals("pgbouncer", StringComparison.OrdinalIgnoreCase))
                    {
                        hasPgBouncerFlag = val.Equals("true", StringComparison.OrdinalIgnoreCase) || val == "1";
                    }
                    else if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                             Enum.TryParse<SslMode>(val, ignoreCase: true, out var sslMode))
                    {
                        builder.SslMode = sslMode;
                    }
                    else if (key.Equals("pooling", StringComparison.OrdinalIgnoreCase) &&
                             bool.TryParse(val, out var pooling))
                    {
                        builder.Pooling = pooling;
                    }
                }
            }
        }
        else
        {
            builder = new NpgsqlConnectionStringBuilder(trimmed);
            if (!trimmed.Contains("SslMode=", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(builder.Host) &&
                (builder.Host.EndsWith(".supabase.co", StringComparison.OrdinalIgnoreCase) ||
                 builder.Host.EndsWith(".supabase.com", StringComparison.OrdinalIgnoreCase)))
            {
                builder.SslMode = SslMode.Require;
            }
        }

        if (hasPgBouncerFlag || builder.Port == 6543)
        {
            // Supavisor transaction mode does not preserve session-scoped prepared statements
            builder.MaxAutoPrepare = 0;
            builder.NoResetOnClose = true;
        }

        return builder.ConnectionString;
    }

    private static string? FirstNonEmpty(params string?[] candidates)
        => candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));
}
