using System.Net;
using System.Net.Http;
using System.Net.Http.Json;

namespace CorleonMatch.Agent.Services;

public sealed class AuthenticationClient : IDisposable
{
    private readonly HttpClient _http = new(new HttpClientHandler
    {
        CookieContainer = new CookieContainer(),
        AllowAutoRedirect = false
    }) { Timeout = TimeSpan.FromSeconds(15) };

    public async Task<string> SignInAsync(string userName, string password)
    {
        var configured = Environment.GetEnvironmentVariable("CORLEONMATCH_API_URL");
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var endpoint) ||
            (endpoint.Scheme != Uri.UriSchemeHttps && !(endpoint.Scheme == Uri.UriSchemeHttp && endpoint.IsLoopback)) ||
            !string.IsNullOrEmpty(endpoint.UserInfo))
            throw new InvalidOperationException("Configure CORLEONMATCH_API_URL with an HTTPS server or local HTTP endpoint.");

        var csrf = await _http.GetFromJsonAsync<CsrfResponse>(new Uri(endpoint, "/api/auth/csrf"));
        if (string.IsNullOrWhiteSpace(csrf?.RequestToken))
            throw new InvalidOperationException("The server did not return a security token.");

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(endpoint, "/api/auth/login"));
        request.Headers.Add("X-CSRF-TOKEN", csrf.RequestToken);
        request.Content = JsonContent.Create(new { userName, password });
        using var response = await _http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new InvalidOperationException("Invalid username or password.");
        response.EnsureSuccessStatusCode();
        var user = await _http.GetFromJsonAsync<CurrentUser>(new Uri(endpoint, "/api/auth/me"));
        if (string.IsNullOrWhiteSpace(user?.Name))
            throw new InvalidOperationException("Unable to verify the signed-in session.");
        return user.Name;
    }

    public void Dispose() => _http.Dispose();
    private sealed record CsrfResponse(string RequestToken);
    private sealed record CurrentUser(string Name);
}
