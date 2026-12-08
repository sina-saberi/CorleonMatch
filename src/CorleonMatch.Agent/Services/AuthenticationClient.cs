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

    public AuthenticationClient() => _http = CreateClient();

    private HttpClient CreateClient() => new(new HttpClientHandler
    {
        CookieContainer = _cookies,
        AllowAutoRedirect = false
    }) { Timeout = TimeSpan.FromSeconds(15) };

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

    public async Task<AgentUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        using var response = await _http.GetAsync(new Uri(Endpoint(), "/api/auth/me"), cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<AgentUser>(cancellationToken);
        if (user is null || string.IsNullOrWhiteSpace(user.Id) || string.IsNullOrWhiteSpace(user.Name) || user.Roles is null)
            throw new InvalidOperationException("Unable to verify the signed-in session.");
        return user;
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

    // Session cookies are memory-only. A new client discards both identity and CSRF cookies.
    public void ClearSession()
    {
        if (_disposed) return;
        _http.Dispose();
        _cookies = new CookieContainer();
        _http = CreateClient();
    }

    public void Dispose() { _disposed = true; _http.Dispose(); }
    private sealed record CsrfResponse(string Token);
}
