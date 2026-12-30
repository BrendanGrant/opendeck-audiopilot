using AudioPilot;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Nodes;

string Arg(string key) => args.SkipWhile(a => a != key).Skip(1).First();
if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
using var socket = new ClientWebSocket();
socket.Options.Proxy = null;
await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{int.Parse(Arg("-port"))}"), default);
Task Send(object message) => socket.SendAsync(new ArraySegment<byte>(JsonSerializer.SerializeToUtf8Bytes(message)),
    WebSocketMessageType.Text, true, default);
await Send(new { @event = Arg("-registerEvent"), uuid = Arg("-pluginUUID") });
var plugin = new Plugin(new WindowsOutputs(), Send);
using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
var tick = timer.WaitForNextTickAsync().AsTask();
var read = Read();
while (socket.State == WebSocketState.Open)
{
    if (await Task.WhenAny(tick, read) == tick)
    {
        await plugin.Refresh();
        tick = timer.WaitForNextTickAsync().AsTask();
        continue;
    }
    if (await read is not JsonNode message) break;
    await plugin.Handle(message);
    read = Read();
}

async Task<JsonNode?> Read()
{
    var buffer = new byte[8192];
    using var data = new MemoryStream();
    while (true)
    {
        var part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), default);
        if (part.MessageType == WebSocketMessageType.Close)
        {
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", default);
            return null;
        }
        data.Write(buffer, 0, part.Count);
        if (data.Length > 4194304) throw new InvalidDataException();
        if (part.EndOfMessage) return JsonNode.Parse(data.ToArray());
    }
}
