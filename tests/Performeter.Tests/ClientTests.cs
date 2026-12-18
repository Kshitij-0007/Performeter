using System.Net;
using Performeter.Application.Clients;
using Performeter.Infrastructure.Clients;
using Xunit;
using WebClient = Performeter.Infrastructure.Clients.WebClient;

namespace Performeter.Tests;

public sealed class ClientTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RestDisplaysFailureStatusAndResponseBody()
    {
        var handler = new TestHandler(HttpStatusCode.BadRequest, "invalid payload");
        using var client = new WebClient(handler);
        var result = await client.SendAsync(new RestRequest("POST", "https://example.test/api",
            "Content-Type: text/plain\nX-Test: data", "hello"), Token);
        Assert.Contains("400", result);
        Assert.Contains("invalid payload", result);
        Assert.Equal("hello", handler.Sent);
    }

    [Fact]
    public async Task ChatStaysOnLoopbackAndExtractsMessage()
    {
        var handler = new TestHandler(HttpStatusCode.OK, """{"choices":[{"message":{"content":"Hello"}}]}""");
        using var client = new WebClient(handler);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            client.ChatAsync("https://example.test", "local", [], Token));
        Assert.Null(handler.Sent);
        var reply = await client.ChatAsync("http://127.0.0.1/v1/chat/completions", "local",
            [new ChatMessage("user", "Hi")], Token);
        Assert.Equal("Hello", reply);
        Assert.Contains("\"role\":\"user\"", handler.Sent);
    }

    [Fact]
    public async Task RejectsMalformedEndpointsAndContainerOptionsBeforeStartingTools()
    {
        var grpc = new GrpcClient();
        await Assert.ThrowsAsync<ArgumentException>(() => grpc.InvokeAsync("-help", "", "{}", true, Token));
        await Assert.ThrowsAsync<ArgumentException>(() => grpc.InvokeAsync("localhost:1234", "-v", "{}", true, Token));
        await Assert.ThrowsAsync<ArgumentException>(() => new DockerClient().ChangeAsync("--all", ContainerAction.Stop, Token));
    }

    private sealed class TestHandler(HttpStatusCode code, string body) : HttpMessageHandler
    {
        public string? Sent { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            if (request.Content != null) Sent = await request.Content.ReadAsStringAsync(token);
            return new HttpResponseMessage(code) { Content = new StringContent(body) };
        }
    }
}
