using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;

namespace CorleonMatch.Agent.Authentication;

// Windows user-scoped encryption. Never persist passwords or raw cookies.
/// <summary>Stores session credentials for restoration.</summary>
internal static class SessionStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorleonMatch");
    private static readonly string FilePath = Path.Combine(Folder, "session.dat");
    private const string CookieName = ".AspNetCore.Identity.Application";
    private sealed record SavedCookie(string Name, string Value, string Path, bool Secure, bool HttpOnly, DateTime? Expires);
    private sealed record SavedSession(string Origin, SavedCookie[] Cookies);

    public static bool Restore(Uri endpoint, CookieContainer container)
    {
        if (!File.Exists(FilePath)) return false;
        if (new FileInfo(FilePath).Length > 256 * 1024) throw new IOException("Invalid saved session size.");
        var plaintext = ProtectedData.Unprotect(File.ReadAllBytes(FilePath), null, DataProtectionScope.CurrentUser);
        try
        {
            var session = JsonSerializer.Deserialize<SavedSession>(plaintext);
            if (session is null || session.Origin != endpoint.GetLeftPart(UriPartial.Authority)) return false;
            foreach (var saved in session.Cookies)
            {
                if (!IsIdentityCookie(saved.Name) || (saved.Expires is { } expiry && expiry.ToUniversalTime() <= DateTime.UtcNow)) continue;
                var cookie = new Cookie(saved.Name, saved.Value, saved.Path)
                {
                    Secure = saved.Secure, HttpOnly = saved.HttpOnly
                };
                if (saved.Expires is { } expires) cookie.Expires = expires;
                container.Add(endpoint, cookie);
            }
            return container.GetCookies(new Uri(endpoint, "/api/auth/me"))[CookieName] is not null;
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    public static void Save(Uri endpoint, CookieContainer container)
    {
        var cookies = container.GetCookies(new Uri(endpoint, "/api/auth/me")).Cast<Cookie>()
            .Where(c => IsIdentityCookie(c.Name) && !c.Expired)
            .Select(c => new SavedCookie(c.Name, c.Value, c.Path, c.Secure, c.HttpOnly,
                c.Expires == DateTime.MinValue ? null : c.Expires)).ToArray();
        if (!cookies.Any(c => c.Name == CookieName)) throw new InvalidOperationException("No authentication cookie to save.");
        var plaintext = JsonSerializer.SerializeToUtf8Bytes(new SavedSession(endpoint.GetLeftPart(UriPartial.Authority), cookies));
        try
        {
            var encrypted = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(Folder);
            var temporary = Path.Combine(Folder, $"session-{Guid.NewGuid():N}.tmp");
            try
            {
                File.WriteAllBytes(temporary, encrypted);
                File.Move(temporary, FilePath, true);
            }
            finally { File.Delete(temporary); }
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    private static bool IsIdentityCookie(string name) => name == CookieName ||
        (name.StartsWith(CookieName + "C", StringComparison.Ordinal) &&
         int.TryParse(name.AsSpan(CookieName.Length + 1), out var chunk) && chunk > 0);

    public static void Delete() => File.Delete(FilePath);
}
