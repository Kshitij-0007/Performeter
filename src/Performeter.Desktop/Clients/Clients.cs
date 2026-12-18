using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Performeter.Application.Clients;
using Performeter.Desktop.Shell;
using Serilog;

namespace Performeter.Desktop.Clients;

public sealed partial class Rest(IWebClient client, ILogger logger) : Screen("REST client", "\uE774", logger)
{
    public string[] Methods { get; } = ["GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"];
    [ObservableProperty] private string method = "GET";
    [ObservableProperty] private string address = "";
    [ObservableProperty] private string headers = "";
    [ObservableProperty] private string body = "";
    [ObservableProperty] private string response = "";

    [RelayCommand]
    private Task SendAsync() => RunAsync(async token =>
    {
        var request = new RestRequest(Method, Address.Trim(), Headers, Body);
        Response = "";
        Response = await Task.Run(() => client.SendAsync(request, token), token);
    });
}

public sealed partial class Grpc(IGrpcClient client, ILogger logger) : Screen("gRPC client", "\uE943", logger)
{
    [ObservableProperty] private string address = "";
    [ObservableProperty] private string method = "";
    [ObservableProperty] private bool tls = true;
    [ObservableProperty] private string body = "{}";
    [ObservableProperty] private string response = "";

    [RelayCommand]
    private Task SendAsync() => RunAsync(async token =>
    {
        var address = Address.Trim();
        var method = Method.Trim();
        var body = Body;
        var useTls = Tls;
        Response = "";
        Response = await Task.Run(() => client.InvokeAsync(address, method, body, useTls, token), token);
    });
}

public sealed partial class Assistant(IWebClient client, ILogger logger) : Screen("Local assistant", "\uE8BD", logger)
{
    private readonly List<ChatMessage> conversation = [];
    [ObservableProperty] private string endpoint = Environment.GetEnvironmentVariable("PERFORMETER_LM_ENDPOINT") ?? "";
    [ObservableProperty] private string model = Environment.GetEnvironmentVariable("PERFORMETER_LM_MODEL") ?? "";
    [ObservableProperty] private string prompt = "";
    [ObservableProperty] private string transcript = "";

    partial void OnEndpointChanged(string value) => Clear();
    partial void OnModelChanged(string value) => Clear();

    [RelayCommand]
    private void Clear()
    {
        conversation.Clear();
        Transcript = "";
    }

    [RelayCommand]
    private Task SendAsync() => RunAsync(async token =>
    {
        if (string.IsNullOrWhiteSpace(Prompt) || string.IsNullOrWhiteSpace(Model))
        {
            Status = "Enter a model identifier and a message.";
            return;
        }
        var message = new ChatMessage("user", Prompt.Trim());
        var endpoint = Endpoint.Trim();
        var model = Model.Trim();
        ChatMessage[] context = [.. conversation.TakeLast(20), message];
        var answer = await Task.Run(() => client.ChatAsync(endpoint, model, context, token), token);
        conversation.Add(message);
        conversation.Add(new ChatMessage("assistant", answer));
        Transcript = $"You\n{message.Content}\n\nLM Studio\n{answer}\n\n" + Transcript;
        Prompt = "";
    });
}
