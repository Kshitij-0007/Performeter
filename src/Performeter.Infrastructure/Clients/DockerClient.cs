using System.Text.Json;
using Performeter.Application.Clients;
using Performeter.Infrastructure.Developer;

namespace Performeter.Infrastructure.Clients;

public sealed class DockerClient : IContainerClient
{
    public async Task<List<Container>> ListAsync(CancellationToken token)
    {
        var result = await ToolProcess.RunAsync("docker", ["ps", "-a", "--no-trunc", "--format", "{{json .}}"], token);
        if (result.Code != 0)
        {
            throw new InvalidOperationException("Docker is unavailable. Check the engine, context and permissions.");
        }

        var list = new List<Container>();
        foreach (var line in result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            using var doc = JsonDocument.Parse(line);
            var row = doc.RootElement;
            list.Add(new Container(Value("ID"), Value("Names"), Value("Image"), Value("Status"), Value("Ports")));
            string Value(string key) => row.GetProperty(key).GetString() ?? "";
        }
        return list;
    }

    public async Task ChangeAsync(string id, ContainerAction action, CancellationToken token)
    {
        if (id.Length != 64 || !id.All(char.IsAsciiHexDigit) || !Enum.IsDefined(action))
        {
            throw new ArgumentException("Choose a valid container and action.");
        }
        var result = await ToolProcess.RunAsync("docker", [action.ToString().ToLowerInvariant(), id], token);
        if (result.Code != 0) throw new InvalidOperationException($"Docker {action} failed. Refresh and check the engine.");
    }
}
