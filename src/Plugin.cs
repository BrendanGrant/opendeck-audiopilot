using System.Text.Json.Nodes;
namespace AudioPilot;

record Output(string Id, string Name, bool Media, bool Calls, bool ConsoleDefault)
{
    public bool Active(string mode) => mode switch
    {
        "calls" => Calls, "all" => Media && ConsoleDefault && Calls, _ => Media && ConsoleDefault
    };
}

interface IOutputs
{
    IReadOnlyList<Output> List();
    void Select(string id, string mode);
}

record Key(JsonNode Context, string Id, string Name, string Label, string Icon, string Mode)
{
    public string? Image;
}

sealed class Plugin(IOutputs audio, Func<object, Task> send)
{
    readonly Dictionary<string, Key> keys = new();

    public async Task Handle(JsonNode msg)
    {
        var evt = msg["event"]?.ToString();
        if (msg["context"] is not JsonNode context) return;
        var slot = context.ToJsonString();
        if (evt == "willDisappear") { keys.Remove(slot); return; }
        if (evt == "sendToPlugin")
        {
            try
            {
                var outputs = audio.List().Select(o => new { id=o.Id, name=o.Name, media=o.Active("media"), calls=o.Calls });
                await send(new { @event="sendToPropertyInspector", context, payload=new { outputs } });
            }
            catch (Exception ex)
            {
                await send(new { @event="sendToPropertyInspector", context, payload=new { error=ex.Message } });
            }
            return;
        }
        if (evt is not ("willAppear" or "didReceiveSettings" or "keyDown")) return;
        if (msg["payload"]?["settings"] is JsonObject || evt != "keyDown")
        {
            var s = msg["payload"]?["settings"] as JsonObject ?? new JsonObject();
            string Get(string field) => s[field]?.ToString() ?? "";
            keys[slot] = new(context, Get("id"), Get("name"), Get("label"), Get("icon"), Get("mode"));
        }
        if (evt == "keyDown")
        {
            try
            {
                var key = keys[slot];
                if (!audio.List().Any(o => o.Id == key.Id)) throw new InvalidOperationException("Output unavailable");
                audio.Select(key.Id, key.Mode);
                if (!audio.List().Any(o => o.Id == key.Id && o.Active(key.Mode)))
                    throw new InvalidOperationException("Default did not change");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                await send(new { @event="showAlert", context });
            }
        }
        await Refresh();
    }

    public async Task Refresh()
    {
        if (keys.Count == 0) return;
        IReadOnlyList<Output>? outputs = null;
        try { outputs = audio.List(); }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); }
        foreach (var key in keys.Values)
        {
            var output = outputs?.FirstOrDefault(o => o.Id == key.Id);
            var state = key.Id == "" ? "SET UP" : outputs == null ? "ERROR" :
                output == null ? "OFFLINE" : output.Active(key.Mode) ? "ACTIVE" : "READY";
            var image = Face.Draw(key, output?.Name ?? key.Name, state);
            if (key.Image == image) continue;
            await send(new { @event="setImage", context=key.Context, payload=new { image, target=0 } });
            key.Image = image;
        }
    }
}
