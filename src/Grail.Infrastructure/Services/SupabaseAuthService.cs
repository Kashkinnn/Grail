using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Grail.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Grail.Infrastructure.Services;

/// <summary>
/// Public Supabase configuration (URL + publishable anon key only; never stores secret keys).
/// </summary>
public sealed class SupabaseOptions
{
    public string Url { get; }
    public string PublishableKey { get; }
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Url) && !string.IsNullOrWhiteSpace(PublishableKey);

    public SupabaseOptions(IConfiguration configuration)
    {
        Url = FirstNonEmpty(
            configuration["SUPABASE_URL"],
            configuration["Supabase:Url"])?.TrimEnd('/') ?? string.Empty;

        PublishableKey = FirstNonEmpty(
            configuration["SUPABASE_PUBLISHABLE_KEY"],
            configuration["SUPABASE_ANON_KEY"],
            configuration["Supabase:PublishableKey"]) ?? string.Empty;
    }

    private static string? FirstNonEmpty(params string?[] candidates)
        => candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c));
}

/// <summary>
/// Authenticates users against Supabase GoTrue using the public publishable key.
/// </summary>
public sealed class SupabaseAuthService(IHttpClientFactory httpClientFactory, SupabaseOptions options) : ISupabaseAuthService
{
    public bool IsConfigured => options.IsConfigured;

    public async Task<SupabaseAuthResult> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        if (!IsConfigured)
            return new SupabaseAuthResult(false, ErrorMessage: "Supabase Auth is not configured in this environment.");

        try
        {
            var client = CreateClient();
            using var resp = await client.PostAsJsonAsync(
                $"{options.Url}/auth/v1/token?grant_type=password",
                new { email = email.Trim(), password },
                ct);

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new SupabaseAuthResult(false, ErrorMessage: ExtractErrorMessage(json, "Invalid email or password."));

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var token = root.TryGetProperty("access_token", out var tokProp) ? tokProp.GetString() : null;
            string? userId = null;
            string? userEmail = email.Trim();

            if (root.TryGetProperty("user", out var userEl))
            {
                userId = userEl.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                userEmail = userEl.TryGetProperty("email", out var emProp) ? emProp.GetString() : userEmail;
            }

            if (string.IsNullOrWhiteSpace(userId))
                return new SupabaseAuthResult(false, ErrorMessage: "Supabase returned an incomplete user session.");

            return new SupabaseAuthResult(true, userId, userEmail, token);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new SupabaseAuthResult(false, ErrorMessage: "Could not reach Supabase authentication service. Please try again.");
        }
    }

    public async Task<SupabaseAuthResult> SignUpAsync(string email, string password, CancellationToken ct = default)
    {
        if (!IsConfigured)
            return new SupabaseAuthResult(false, ErrorMessage: "Supabase Auth is not configured in this environment.");

        try
        {
            var client = CreateClient();
            using var resp = await client.PostAsJsonAsync(
                $"{options.Url}/auth/v1/signup",
                new { email = email.Trim(), password },
                ct);

            var json = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new SupabaseAuthResult(false, ErrorMessage: ExtractErrorMessage(json, "Unable to create account."));

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var token = root.TryGetProperty("access_token", out var tokProp) ? tokProp.GetString() : null;

            string? userId = null;
            string? userEmail = email.Trim();
            if (root.TryGetProperty("user", out var userEl))
            {
                userId = userEl.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                userEmail = userEl.TryGetProperty("email", out var emProp) ? emProp.GetString() : userEmail;
            }
            else if (root.TryGetProperty("id", out var idProp))
            {
                userId = idProp.GetString();
                userEmail = root.TryGetProperty("email", out var emProp) ? emProp.GetString() : userEmail;
            }

            var needsConfirmation = string.IsNullOrWhiteSpace(token);
            return new SupabaseAuthResult(true, userId, userEmail, token, RequiresEmailConfirmation: needsConfirmation);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return new SupabaseAuthResult(false, ErrorMessage: "Could not reach Supabase authentication service. Please try again.");
        }
    }

    public async Task SignOutAsync(string? accessToken, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(accessToken))
            return;

        try
        {
            var client = CreateClient();
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{options.Url}/auth/v1/logout");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            await client.SendAsync(req, ct);
        }
        catch
        {
            // Local cookie sign-out still proceeds even if remote revoke fails
        }
    }

    public async Task<bool> CheckHealthAsync(CancellationToken ct = default)
    {
        if (!IsConfigured)
            return false;

        try
        {
            var client = CreateClient();
            using var resp = await client.GetAsync($"{options.Url}/auth/v1/health", ct);
            return resp.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private HttpClient CreateClient()
    {
        var client = httpClientFactory.CreateClient("Supabase");
        client.Timeout = TimeSpan.FromSeconds(10);
        if (!client.DefaultRequestHeaders.Contains("apikey"))
            client.DefaultRequestHeaders.Add("apikey", options.PublishableKey);
        return client;
    }

    private static string ExtractErrorMessage(string json, string fallback)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("error_description", out var desc) && !string.IsNullOrWhiteSpace(desc.GetString()))
                return desc.GetString()!;
            if (root.TryGetProperty("msg", out var msg) && !string.IsNullOrWhiteSpace(msg.GetString()))
                return msg.GetString()!;
            if (root.TryGetProperty("message", out var message) && !string.IsNullOrWhiteSpace(message.GetString()))
                return message.GetString()!;
        }
        catch
        {
            // Ignore malformed JSON
        }

        return fallback;
    }
}
