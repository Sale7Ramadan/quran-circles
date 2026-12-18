using System.Security.Cryptography;
using System.Text;

namespace QuranCircles.Data.Identity;

public interface IPwnedPasswordChecker
{
    Task<bool?> IsPwnedAsync(string password);
}

internal sealed class PwnedPasswordChecker : IPwnedPasswordChecker, IDisposable
{
    // A dedicated client avoids request-URL logging of the lookup prefix.
    private readonly HttpClient client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    }) { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 512_000 };

    public async Task<bool?> IsPwnedAsync(string password)
    {
        // SHA-1 is required by the range API only. Identity hashes stored passwords.
        var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://api.pwnedpasswords.com/range/" + hash[..5]);
        request.Headers.Add("Add-Padding", "true");
        request.Headers.UserAgent.ParseAdd("QuranCircles/1.0");
        try
        {
            using var response = await client.SendAsync(request);
            if (response.StatusCode != System.Net.HttpStatusCode.OK) return null;

            var data = await response.Content.ReadAsStringAsync();
            var rows = 0;
            using var reader = new StringReader(data);
            while (reader.ReadLine() is { } line)
            {
                if (line.Length < 37 || line[35] != ':' || !int.TryParse(line.AsSpan(36), out var count)
                    || count < 0 || line.AsSpan(0, 35).ContainsAnyExcept("0123456789ABCDEFabcdef"))
                    return null;

                if (count > 0 && hash.AsSpan(5).Equals(line.AsSpan(0, 35), StringComparison.OrdinalIgnoreCase))
                    return true;

                rows++;
            }
            return rows >= 800 ? false : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
        {
            return null;
        }
    }

    public void Dispose() => client.Dispose();
}
