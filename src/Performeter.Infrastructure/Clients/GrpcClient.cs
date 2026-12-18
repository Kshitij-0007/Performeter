using System.Text.Json;
using System.Text.RegularExpressions;
using Performeter.Application.Clients;
using Performeter.Infrastructure.Developer;

namespace Performeter.Infrastructure.Clients;

public sealed partial class GrpcClient : IGrpcClient
{
    public async Task<string> InvokeAsync(string address, string method, string json, bool tls, CancellationToken token)
    {
        if (!Endpoint().IsMatch(address) || !Uri.TryCreate("http://" + address, UriKind.Absolute, out var uri) ||
            uri.Port <= 0)
        {
            throw new ArgumentException("Enter a gRPC endpoint in host:port format.");
        }
        var args = new List<string>();
        if (!tls) args.Add("-plaintext");
        if (method.Length == 0)
        {
            args.AddRange([address, "list"]);
        }
        else
        {
            if (!Rpc().IsMatch(method)) throw new ArgumentException("Use package.Service/Method for the RPC name.");
            using var payload = JsonDocument.Parse(json);
            args.AddRange(["-d", "@", address, method]);
        }
        var result = await ToolProcess.RunAsync("grpcurl", args, token, method.Length == 0 ? null : json);
        return result.Code == 0 ? result.Output : $"gRPC failed (exit {result.Code})\n{result.Error}";
    }

    [GeneratedRegex(@"^(?:[a-zA-Z0-9][a-zA-Z0-9.\-]*|\[[a-fA-F0-9:]+\]):[0-9]{1,5}\z")]
    private static partial Regex Endpoint();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_.]*/[A-Za-z_][A-Za-z0-9_]*\z")]
    private static partial Regex Rpc();
}
