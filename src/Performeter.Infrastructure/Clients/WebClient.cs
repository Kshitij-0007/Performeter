using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Performeter.Application.Clients;

namespace Performeter.Infrastructure.Clients;

public sealed class WebClient : IWebClient, IDisposable
{
    private const int MaxBytes = 1024 * 1024;
    private readonly HttpClient http;

    public WebClient() : this(new SocketsHttpHandler
    {
        UseCookies = false,
        AllowAutoRedirect = false,
        UseProxy = false,
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    }) { }

    public WebClient(HttpMessageHandler handler)
    {
        http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) };
    }

    public async Task<string> SendAsync(RestRequest input, CancellationToken token)
    {
        var uri = Address(input.Address);
        using var request = new HttpRequestMessage(new HttpMethod(input.Method), uri);
        if (input.Body.Length > 0)
        {
            request.Content = new StringContent(input.Body, Encoding.UTF8, "application/json");
        }
        foreach (var line in input.Headers.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(':', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2) throw new ArgumentException("Enter headers as Name: Value, one per line.");
            if (parts[0].Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
            {
                request.Content ??= new StringContent("");
                request.Content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse(parts[1]);
            }
            else
            {
                request.Headers.Add(parts[0], parts[1]);
            }
        }

        var watch = Stopwatch.StartNew();
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        var body = await ReadBodyAsync(response, token);
        return $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}  ·  {watch.ElapsedMilliseconds} ms\n" +
            $"{response.Headers}{response.Content.Headers}\n{body}";
    }

    public async Task<string> ChatAsync(string endpoint, string model, ChatMessage[] messages, CancellationToken token)
    {
        var uri = Address(endpoint);
        if (!IPAddress.TryParse(uri.IdnHost, out var address) || !IPAddress.IsLoopback(address))
        {
            throw new ArgumentException("Use a numeric loopback address for LM Studio, such as 127.0.0.1.");
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        var payload = JsonSerializer.Serialize(new { model, messages, stream = false }, JsonSerializerOptions.Web);
        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"LM Studio returned HTTP {(int)response.StatusCode}. Check the model and endpoint.");
        }
        var body = await ReadBodyAsync(response, token);
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var message) &&
            message.TryGetProperty("content", out var content) && content.GetString() is string answer)
        {
            return answer;
        }
        throw new InvalidOperationException("LM Studio returned an unexpected chat response.");
    }

    private static Uri Address(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0)
        {
            throw new ArgumentException("Enter an HTTP or HTTPS URL without embedded credentials.");
        }
        return uri;
    }

    private static async Task<string> ReadBodyAsync(HttpResponseMessage response, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
        var buffer = new byte[MaxBytes + 1];
        var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false, deadline.Token);
        var text = Encoding.UTF8.GetString(buffer, 0, Math.Min(read, MaxBytes));
        return read > MaxBytes ? text + "\n[Truncated at 1 MiB]" : text;
    }

    public void Dispose() => http.Dispose();
}
