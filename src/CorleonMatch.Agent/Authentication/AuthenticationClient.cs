using CorleonMatch.Agent.Artifacts;
using CorleonMatch.Agent.Updates;
using CorleonMatch.Realtime.Contracts.Models;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace CorleonMatch.Agent.Authentication;

/// <summary>Handles backend authentication and authenticated API requests.</summary>
public sealed record AgentUser(string Id, string Name, IReadOnlyList<string> Roles);

public sealed class AuthenticationClient : IDisposable
{
    private CookieContainer _cookies = new();
    private HttpClient _http;
    private Uri? _endpoint;
    private bool _disposed;
    public event Action<string>? PersistenceWarning;

    public AuthenticationClient() => _http = CreateClient();

    private HttpClient CreateClient() => new(new HttpClientHandler
    {
        CookieContainer = _cookies,
        AllowAutoRedirect = false
    })
    { Timeout = TimeSpan.FromSeconds(15) };

    public string Origin => Endpoint().GetLeftPart(UriPartial.Authority);
    internal CookieContainer SessionCookies => _cookies;

    private Uri Endpoint()
    {
        if (_endpoint is not null) return _endpoint;
        var configured = PortableAgent.ConfiguredEndpoint;
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttps && !(endpoint.Scheme == Uri.UriSchemeHttp && endpoint.IsLoopback)) ||
            !string.IsNullOrEmpty(endpoint.UserInfo))
            throw new InvalidOperationException("Configure CORLEONMATCH_API_URL with an HTTPS server or local HTTP endpoint.");
        return _endpoint = endpoint;
    }

    private async Task<string> GetCsrfAsync(CancellationToken cancellationToken)
    {
        var csrf = await _http.GetFromJsonAsync<CsrfResponse>(new Uri(Endpoint(), "/api/auth/csrf"), cancellationToken);
        if (string.IsNullOrWhiteSpace(csrf?.Token)) throw new InvalidOperationException("The server did not return a security token.");
        return csrf.Token;
    }

    public async Task<AgentUser> SignInAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        ClearSession();
        try
        {
            var csrf = await GetCsrfAsync(cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint(), "/api/auth/login"));
            request.Headers.Add("X-CSRF-TOKEN", csrf);
            request.Content = JsonContent.Create(new { userName, password });
            using var response = await _http.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new InvalidOperationException("Invalid username or password.");
            response.EnsureSuccessStatusCode();
            return await GetCurrentUserAsync(cancellationToken)
                ?? throw new InvalidOperationException("Unable to verify the signed-in session.");
        }
        catch
        {
            ClearSession();
            throw;
        }
    }

    public async Task<AgentUser?> RestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        if (!SessionStore.Restore(Endpoint(), _cookies)) return null;
        var user = await GetCurrentUserAsync(cancellationToken);
        if (user is null) ClearSession();
        return user;
    }

    private static bool IsPersistenceError(Exception ex) => ex is System.IO.IOException or UnauthorizedAccessException
        or System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException or CookieException
        or InvalidOperationException or ArgumentException;

    public async Task<AgentUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _http.GetAsync(new Uri(Endpoint(), "/api/auth/me"), cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<AgentUser>(cancellationToken);
        if (user is null || string.IsNullOrWhiteSpace(user.Id) || string.IsNullOrWhiteSpace(user.Name) || user.Roles is null)
            throw new InvalidOperationException("Unable to verify the signed-in session.");
        if (!_disposed)
        {
            try { SessionStore.Save(Endpoint(), _cookies); }
            catch (Exception ex) when (IsPersistenceError(ex)) { PersistenceWarning?.Invoke("Session could not be saved securely."); }
        }
        return user;
    }

    public async Task<AgentRelease?> GetLatestReleaseAsync(CancellationToken token) =>
        (await _http.GetFromJsonAsync<AgentReleaseCatalog>(new Uri(Endpoint(), "/api/agent/releases/latest"), token))?.Latest;

    public Task<HttpResponseMessage> DownloadReleaseAsync(CancellationToken token) =>
        _http.GetAsync(new Uri(Endpoint(), "/api/agent/releases/download"), HttpCompletionOption.ResponseHeadersRead, token);

    public async Task<IReadOnlyList<AgentTournamentSummary>> GetTournamentsAsync(CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<AgentTournamentSummary[]>(new Uri(Endpoint(), "/api/agent/tournaments"), cancellationToken)
        ?? throw new InvalidOperationException("Missing tournament list.");

    public async Task<AgentTournamentDetail> GetTournamentAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<AgentTournamentDetail>(new Uri(Endpoint(), $"/api/agent/tournaments/{id:D}?useGameNames=true"), cancellationToken)
        ?? throw new InvalidOperationException("Missing tournament details.");

    public async Task<TournamentRunState?> GetRunAsync(Guid tournamentId, CancellationToken token = default)
    {
        using var response = await _http.GetAsync(new Uri(Endpoint(), $"/api/agent/runs/{tournamentId}"), token);
        if (response.StatusCode == HttpStatusCode.NoContent) return null;
        response.EnsureSuccessStatusCode(); return await response.Content.ReadFromJsonAsync<TournamentRunState>(token);
    }

    public async Task<GameAdmissionResult?> RedeemGameLinkCodeAsync(Guid runId, int mapIndex, string gameId, string proof, CancellationToken token)
    {
        var csrf = await GetCsrfAsync(token);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint(), $"/api/agent/runs/{runId:D}/game-link-code"));
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { runId, mapIndex, gameId, proof });
        using var response = await _http.SendAsync(request, token);
        if ((int)response.StatusCode is >= 400 and < 500) return new(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<GameAdmissionResult>(token);
    }

    public sealed record GameAdmissionResult(bool Linked);

    public async Task<string?> CreateGameAdmissionUrlAsync(Guid runId, int mapIndex, string gameId, CancellationToken token)
    {
        var csrf = await GetCsrfAsync(token);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint(), $"/api/agent/runs/{runId:D}/game-admission"));
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { runId, mapIndex, gameId });
        using var response = await _http.SendAsync(request, token);
        if (response.StatusCode == HttpStatusCode.Conflict) return null;
        response.EnsureSuccessStatusCode();
        var receipt = await response.Content.ReadFromJsonAsync<GameAdmissionReceipt>(token);
        if (receipt?.Ticket is not { Length: 48 } code || !code.All(char.IsAsciiHexDigit)) throw new InvalidOperationException("Invalid game admission receipt.");
        return new Uri(Endpoint(), "/game-link#" + code).AbsoluteUri;
    }

    public async Task<string?> UploadDemoAsync(Guid runId, int mapIndex, string sha256, long bytes, System.IO.Stream stream, CancellationToken token, string? artifactName = null, Action<long>? progress = null)
    {
        var csrf = await GetCsrfAsync(token);
        using var client = new HttpClient(new HttpClientHandler { CookieContainer = _cookies, AllowAutoRedirect = false })
        { Timeout = TimeSpan.FromMinutes(15) };
        var suffix = artifactName is null ? "demo" : "evidence/" + Uri.EscapeDataString(artifactName);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint(), $"/api/agent/runs/{runId:D}/maps/{mapIndex}/{suffix}"));
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(sha256), "sha256");
        HttpContent content = progress is null ? new StreamContent(stream) : new UploadStreamContent(stream, bytes, progress);
        content.Headers.ContentLength = bytes;
        form.Add(content, "file", artifactName ?? "match.dem");
        request.Content = form;
        using var response = await client.SendAsync(request, token);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadAsStringAsync(token);
        using var json = System.Text.Json.JsonDocument.Parse(result);
        var root = json.RootElement;
        if (root.GetProperty("runId").GetGuid() != runId || root.GetProperty("mapIndex").GetInt32() != mapIndex ||
            root.GetProperty("bytes").GetInt64() != bytes || !string.Equals(root.GetProperty("sha256").GetString(), sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Demo upload receipt does not match.");
        return result;
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var csrf = await GetCsrfAsync(cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint(), "/api/auth/logout"));
            request.Headers.Add("X-CSRF-TOKEN", csrf);
            using var response = await _http.SendAsync(request, cancellationToken);
            if (response.StatusCode != HttpStatusCode.Unauthorized) response.EnsureSuccessStatusCode();
        }
        finally { ClearSession(); }
    }

    // Explicit logout, rejection or new sign-in discards the saved session.
    public void ClearSession()
    {
        if (_disposed) return;
        try { SessionStore.Delete(); }
        catch (Exception ex) when (IsPersistenceError(ex)) { PersistenceWarning?.Invoke("Saved session could not be deleted. Check local permissions."); }
        _http.Dispose();
        _cookies = new CookieContainer();
        _http = CreateClient();
    }

    public void Dispose() { _disposed = true; _http.Dispose(); }
    private sealed record CsrfResponse(string Token);
    private sealed record GameAdmissionReceipt(string Ticket);
}
