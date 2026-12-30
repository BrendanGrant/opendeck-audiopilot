using System.Runtime.Versioning;
namespace AudioPilot;

[SupportedOSPlatform("windows")]
sealed class WindowsOutputs : IOutputs
{
    public IReadOnlyList<Output> List()
    {
        var devices = AudioController.GetActiveOutputs();
        var defaults = AudioController.GetDefaultOutputIds();
        return devices.Select(d => new Output(d.Id, d.Name,
            defaults.GetValueOrDefault(AudioRole.Multimedia) == d.Id,
            defaults.GetValueOrDefault(AudioRole.Communications) == d.Id,
            defaults.GetValueOrDefault(AudioRole.Console) == d.Id)).ToArray();
    }

    public void Select(string id, string mode)
    {
        if (mode == "all") AudioController.SetDefaultOutput(id);
        else if (mode == "calls") AudioController.SetDefaultOutput(id, AudioRole.Communications);
        else
        {
            AudioController.SetDefaultOutput(id, AudioRole.Console);
            AudioController.SetDefaultOutput(id, AudioRole.Multimedia);
        }
    }
}
