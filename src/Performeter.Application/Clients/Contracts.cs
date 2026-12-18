namespace Performeter.Application.Clients;

public sealed record RestRequest(string Method, string Address, string Headers, string Body);
public sealed record ChatMessage(string Role, string Content);

public interface IWebClient
{
    Task<string> SendAsync(RestRequest request, CancellationToken token);
    Task<string> ChatAsync(string endpoint, string model, ChatMessage[] messages, CancellationToken token);
}

public interface IGrpcClient
{
    Task<string> InvokeAsync(string address, string method, string json, bool tls, CancellationToken token);
}

public sealed record Container(string Id, string Name, string Image, string Status, string Ports);

public enum ContainerAction { Start, Stop, Restart }

public interface IContainerClient
{
    Task<List<Container>> ListAsync(CancellationToken token);
    Task ChangeAsync(string id, ContainerAction action, CancellationToken token);
}
