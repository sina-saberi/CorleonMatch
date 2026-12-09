using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace CorleonMatch.Agent.Services;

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
    }) { Timeout = TimeSpan.FromSeconds(15) };

    public string Origin => Endpoint().GetLeftPart(UriPartial.Authority);

    private Uri Endpoint()
    {
        if (_endpoint is not null) return _endpoint;
        var configured = Environment.GetEnvironmentVariable("CORLEONMATCH_API_URL");
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttps && !(endpoint.Scheme == Uri.UriSchemeHttp && endpoint.IsLoopback)) ||
            !string.IsNullOrEmpty(endpoint.UserInfo))
            throw new InvalidOperationException("Configure CORLEONMATCH_API_URL with an HTTPS server or local HTTP endpoint.");
        return _endpoint = endpoint;
    }

    private async Task<string> GetCsrfAsync(CancellationToken cancellationToken)
    {
        var csrf = await _http.GetFromJsonAsync<CsrfResponse>(new Uri(Endpoint(), "/api/auth/csrf"), cancellationToken);
        if (string.IsNullOrWhiteSpace(csrf?.Token))
            throw new InvalidOperationException("The server did not return a security token.");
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
        try
        {
            if (!SessionStore.Restore(Endpoint(), _cookies)) return null;
        }
        catch (Exception ex) when (IsPersistenceError(ex))
        {
            PersistenceWarning?.Invoke("Saved session could not be restored.");
            ClearSession();
            return null;
        }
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

    public async Task<AgentGameIdentity> GetGameIdentityAsync(CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<AgentGameIdentity>(new Uri(Endpoint(), "/api/agent/identity"), cancellationToken)
        ?? throw new InvalidOperationException("Missing game identity response.");

    public async Task LinkGameIdentityAsync(string gameId, string? expectedGameId, CancellationToken cancellationToken = default)
    {
        var csrf = await GetCsrfAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri(Endpoint(), "/api/agent/identity"));
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { gameId, expectedGameId });
        using var response = await _http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<AgentTournamentSummary>> GetTournamentsAsync(CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<AgentTournamentSummary[]>(new Uri(Endpoint(), "/api/agent/tournaments"), cancellationToken)
        ?? throw new InvalidOperationException("Missing tournament list.");

    public async Task<AgentTournamentDetail> GetTournamentAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _http.GetFromJsonAsync<AgentTournamentDetail>(new Uri(Endpoint(), $"/api/agent/tournaments/{id:D}"), cancellationToken)
        ?? throw new InvalidOperationException("Missing tournament details.");

    public async Task RegisterServerAsync(Guid id, Guid version, Guid instanceId, string address,
        CorleonMatch.GameServers.Contracts.GameConnection connection, CancellationToken token, IReadOnlyList<string>? observedGameIds = null, IReadOnlyDictionary<string, int>? observedSides = null)
    {
        var csrf = await GetCsrfAsync(token);
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri(Endpoint(), $"/api/agent/tournaments/{id:D}/server"));
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        request.Content = JsonContent.Create(new { version, instanceId, address, connection.Port, connection.Password, observedGameIds, observedSides });
        using var response = await _http.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
    }

    internal async Task<GameDependencyManifest> GetGameDependenciesAsync(CancellationToken token) =>
        await _http.GetFromJsonAsync<GameDependencyManifest>(new Uri(Endpoint(), "/api/agent/game-dependencies/counter-strike-source"), token)
        ?? throw new InvalidOperationException("Missing dependency manifest.");

    internal async Task<byte[]> DownloadGameDependencyAsync(GameDependency plugin, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        token = timeout.Token;
        using var response = await _http.GetAsync(new Uri(Endpoint(), plugin.DownloadUrl), HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength is long length && length != plugin.Size)
            throw new InvalidOperationException("Unexpected plugin size.");
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        var bytes = new byte[checked((int)plugin.Size)];
        await stream.ReadExactlyAsync(bytes, token);
        if (await stream.ReadAsync(new byte[1], token) != 0)
            throw new InvalidOperationException("Plugin exceeds expected size.");
        return bytes;
    }

    public async Task RemoveServerAsync(Guid id, Guid instanceId, CancellationToken token)
    {
        var csrf = await GetCsrfAsync(token);
        using var request = new HttpRequestMessage(HttpMethod.Delete, new Uri(Endpoint(), $"/api/agent/tournaments/{id:D}/server/{instanceId:D}"));
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        using var response = await _http.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
    }

    public async Task<CorleonMatch.GameServers.Contracts.GameConnection> GetServerConnectionAsync(Guid id, CancellationToken token) =>
        await _http.GetFromJsonAsync<CorleonMatch.GameServers.Contracts.GameConnection>(
            new Uri(Endpoint(), $"/api/agent/tournaments/{id:D}/server/connection"), token)
        ?? throw new InvalidOperationException("Missing server connection.");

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
}
