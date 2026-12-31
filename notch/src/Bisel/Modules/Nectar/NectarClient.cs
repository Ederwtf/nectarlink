using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Bisel.Modules.Nectar;

/// <summary>NectarLink did not do what it was asked. The code is its own short word for why ("offline", "no_device").</summary>
internal sealed class NectarException(string code) : Exception("NectarLink: " + code) { public string Code => code; }

/// <summary>
/// NectarLink's local automation API on this PC (docs/api.md in its repository). It is off until the user turns it on there; then a file only this user can
/// read has the port and the token. Before the token goes to whatever answers on that port, that has to prove that it knows the token already.
/// </summary>
internal sealed class NectarClient : IDisposable
{
    const int Largest = 1 << 20;
    static readonly string TokenFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nectarlink", "api-token.json");

    readonly string _file;
    readonly HttpClient _http;
    (int Port, string Token)? _proven;

    public NectarClient(string? tokenFile = null)
    {
        _file = tokenFile ?? TokenFile;
        _http = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(2) })
            { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = Largest };
    }

    /// <summary>NectarLink is there: its file is, and what answers on its port knows the token.</summary>
    public async Task<bool> Connect(CancellationToken stop)
    {
        if (Read(_file) is not { } now) { _proven = null; return false; }
        if (_proven == now) return true;
        _proven = null;
        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        using var answer = await _http.GetAsync($"http://127.0.0.1:{now.Port}/v1/hello?nonce={nonce}", stop);
        if (!answer.IsSuccessStatusCode) return false;
        using var doc = JsonDocument.Parse(await answer.Content.ReadAsByteArrayAsync(stop));
        var proof = doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("proof", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString()! : "";
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(proof), Encoding.ASCII.GetBytes(Proof(now.Token, nonce, now.Port)))) return false;
        _proven = now;
        return true;
    }

    internal static string Proof(string token, string nonce, int port)
    {
        var key = Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(token)));
        return Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.ASCII.GetBytes(key), Encoding.ASCII.GetBytes($"nectarlink local api v1|{nonce}|{port}")));
    }

    internal static (int Port, string Token)? Read(string file)
    {
        try
        {
            if (!File.Exists(file)) return null;
            using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
            var (port, token) = (doc.RootElement.GetProperty("port").GetInt32(), doc.RootElement.GetProperty("token").GetString());
            return port is > 0 and < 65536 && token is { Length: > 0 and < 512 } && token.All(char.IsAsciiHexDigit) ? (port, token) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { return null; }
    }

    /// <summary>What there is now. With <paramref name="since"/> the answer comes once something is different, or after 20 seconds.</summary>
    public async Task<NectarAnswer> Widget(string? since, CancellationToken stop) =>
        NectarAnswer.Parse(await Send(HttpMethod.Get, "/v1/widget" + (since is null ? "" : "?since=" + Uri.EscapeDataString(since)), null, stop));

    public Task Ask(string action, string? device) => Send(HttpMethod.Post, "/v1/widget", new Dictionary<string, object?> { ["action"] = action, ["device"] = device }, default);
    public Task SendFiles(string device, string[] paths) => Send(HttpMethod.Post, "/v1/send", new Dictionary<string, object?> { ["device"] = device, ["paths"] = paths }, default);
    public Task SendText(string device, string text) => Send(HttpMethod.Post, "/v1/send", new Dictionary<string, object?> { ["device"] = device, ["text"] = text }, default);

    async Task<byte[]> Send(HttpMethod method, string path, object? body, CancellationToken stop)
    {
        try
        {
            if (!await Connect(stop) || _proven is not { } at) throw new NectarException("closed");
            using var ask = new HttpRequestMessage(method, $"http://127.0.0.1:{at.Port}{path}");
            ask.Headers.Authorization = new AuthenticationHeaderValue("Bearer", at.Token);
            if (body is not null) ask.Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(body)) { Headers = { ContentType = new MediaTypeHeaderValue("application/json") } };
            using var answer = await _http.SendAsync(ask, stop);
            var bytes = await answer.Content.ReadAsByteArrayAsync(stop);
            if (answer.IsSuccessStatusCode) return bytes;
            throw new NectarException(Reason(bytes) ?? ((int)answer.StatusCode).ToString());
        }
        catch (NectarException) { throw; }
        catch { _proven = null; throw; } // whoever answers there next has to prove itself again
    }

    static string? Reason(byte[] bytes)
    {
        try
        {
            using var doc = JsonDocument.Parse(bytes);
            return doc.RootElement.TryGetProperty("error", out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return null; }
    }

    public void Dispose() => _http.Dispose();
}
