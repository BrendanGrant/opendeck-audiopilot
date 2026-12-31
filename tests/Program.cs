using AudioPilot;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Diagnostics;

var sent = new List<JsonNode>();
var audio = new Fake();
var plugin = new Plugin(audio, msg => { sent.Add(JsonSerializer.SerializeToNode(msg)!); return Task.CompletedTask; });
Task Event(string evt, string context, string id, string mode="media") => plugin.Handle(JsonSerializer.SerializeToNode(
    new { @event=evt, context, payload=new { settings=new { id, label="A&B", mode } } })!);
void Check(bool pass) { if (!pass) throw new Exception("Check failed"); }
string Svg(string context)
{
    var data = sent.Last(n=>n["context"]!.ToString()==context)["payload"]!["image"]!.ToString();
    return XDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(data.Split(',')[1]))).Root!.Value;
}
await Event("willAppear","1","a");
await Event("willAppear","2","b");
Check(Svg("1").Contains("ACTIVE") && Svg("2").Contains("READY"));
await plugin.Refresh();
Check(sent.Count==2);
await Event("keyDown","2","b");
Check(Svg("1").Contains("READY") && Svg("2").Contains("ACTIVE") && audio.Count==1);
audio.Selected="a";
await plugin.Refresh();
Check(Svg("1").Contains("ACTIVE"));
await Event("didReceiveSettings","2","b","calls");
Check(Svg("2").Contains("ACTIVE"));
await Event("didReceiveSettings","2","b","all");
Check(Svg("2").Contains("READY"));
await Event("didReceiveSettings","2","missing");
Check(Svg("2").Contains("OFFLINE"));
await Event("keyDown","2","missing");
Check(audio.Count==1 && sent.Any(m=>m["event"]!.ToString()=="showAlert"));
await Event("willDisappear","1","a");
sent.Clear();
audio.Selected="b";
await plugin.Refresh();
Check(sent.Count==0);
Task Reconnect(string evt, string id="old") => plugin.Handle(JsonSerializer.SerializeToNode(
    new { @event=evt, context="usb", payload=new { settings=new { id, name="a", label="Phones", mode="media" } } })!);
await Reconnect("willAppear");
Check(Svg("usb").Contains("READY"));
await Reconnect("keyDown");
Check(audio.Selected=="a" && audio.Count==2 && Svg("usb").Contains("ACTIVE"));
audio.Duplicate=true;
await plugin.Refresh();
Check(Svg("usb").Contains("OFFLINE"));
await Reconnect("keyDown");
Check(audio.Count==2 && sent.Any(m=>m["context"]!.ToString()=="usb" && m["event"]!.ToString()=="showAlert"));
await Reconnect("keyDown","b");
Check(audio.Selected=="b" && audio.Count==3 && Svg("usb").Contains("ACTIVE"));
audio.Duplicate=false;
await Reconnect("willAppear","");
Check(Svg("usb").Contains("SET UP"));
await Reconnect("willAppear","b");
Check(Svg("usb").Contains("ACTIVE"));
Console.WriteLine("Simulated key tests passed");
if (args.Length==0) return;

// Read-only smoke test of the packaged executable using an ephemeral local host.
using var timeout = new CancellationTokenSource(10000);
var ct = timeout.Token;
using var host = new TcpListener(IPAddress.Loopback,0);
host.Start();
var port=((IPEndPoint)host.LocalEndpoint).Port;
using var process=Process.Start(args[0], $"-port {port} -pluginUUID test -registerEvent registerPlugin")!;
using var client=await host.AcceptTcpClientAsync(ct);
using var stream=client.GetStream();
using var reader=new StreamReader(stream,Encoding.ASCII,leaveOpen:true);
string key="";
while (await reader.ReadLineAsync(ct) is {Length:>0} line)
    if(line.StartsWith("Sec-WebSocket-Key:")) key=line.Split(':')[1].Trim();
var accept=Convert.ToBase64String(System.Security.Cryptography.SHA1.HashData(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Accept: {accept}\r\n\r\n"),ct);
using var ws=WebSocket.CreateFromStream(stream,true,null,TimeSpan.FromSeconds(30));
async Task<JsonNode> Receive()
{
    var data=new byte[65536];
    int size=0;
    WebSocketReceiveResult part;
    do {
        part=await ws.ReceiveAsync(new ArraySegment<byte>(data,size,data.Length-size),ct);
        size+=part.Count;
    } while (!part.EndOfMessage);
    return JsonNode.Parse(data.AsSpan(0,size))!;
}
Check((await Receive())["event"]!.ToString()=="registerPlugin");
await ws.SendAsync(JsonSerializer.SerializeToUtf8Bytes(new { @event="sendToPlugin",context="test",payload=new {command="list"} }),WebSocketMessageType.Text,true,ct);
var outputs=(await Receive())["payload"]!["outputs"]!.AsArray();
foreach(var output in outputs)
{
    Console.WriteLine($"{output!["name"]} playback={output["media"]} calls={output["calls"]}");
    await ws.SendAsync(JsonSerializer.SerializeToUtf8Bytes(new { @event="willAppear",context=output["id"],payload=new {settings=output} }),WebSocketMessageType.Text,true,ct);
    sent.Add(await Receive());
    Check(Svg(output["id"]!.ToString()).Contains(output["media"]!.GetValue<bool>()?"ACTIVE":"READY"));
}
await ws.CloseAsync(WebSocketCloseStatus.NormalClosure,"",ct);
await process.WaitForExitAsync(ct);
Check(process.ExitCode==0);
Console.WriteLine("WebSocket and live enumeration passed");

class Fake : IOutputs
{
    public int Count;
    public string Selected="a";
    public bool Duplicate;
    public IReadOnlyList<Output> List() => new[]{"a","b"}.Select(id=>new Output(id,Duplicate?"a":id,id==Selected,id=="b",id==Selected)).ToArray();
    public void Select(string id,string mode) { Selected=id; Count++; }
}
