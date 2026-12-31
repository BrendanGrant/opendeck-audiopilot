# AudioPilot for OpenDeck

Assign one playback device per key. The plugin uses Windows Core Audio directly. No AudioPilot CLI or alias file is needed.

## Install

Windows x64 with the .NET 10 x64 runtime is supported. [Download the latest Windows plugin](https://github.com/BrendanGrant/opendeck-audiopilot/releases/latest/download/opendeck-audiopilot.streamDeckPlugin). Import the .streamDeckPlugin package into OpenDeck, or extract it under the OpenDeck plugins directory and restart OpenDeck. The manifest belongs directly inside com.brendangrant.audiopilot.sdPlugin.

Drag **AudioPilot → Select Output** onto a key. Choose a device and optionally override its label and icon. For example, USB headphones often identify as speakers. Pick Headphones and enter a short label in that case. Use Refresh after plugging in a new device. Leave the OpenDeck title blank so it does not cover the key artwork.

* **Playback only** changes Console and Multimedia and preserves the communications default.
* **Playback and communications** changes all three playback roles.
* **Communications only** changes the default output for calls.

Microphones are never changed. Apps with explicit routing may keep using their chosen device.

A green border and ACTIVE indicate the selected device is the default for all requested roles. READY means pressing the key will select it. OFFLINE retains the saved endpoint ID. If Windows replaces the ID, AudioPilot uses an exact device name match when only one connected output has that name. If several match, the key stays offline until you select one or the ambiguity clears. The original ID always takes priority. Refresh the picker to see the current match. A failed switch triggers an alert. Windows uses the undocumented IPolicyConfig interface and changes each role separately, so a failure can leave some roles changed.

Visible keys check defaults every second. The inspector shows a snapshot at opening or refresh. The action has no network dependency outside the local OpenDeck WebSocket.

## Development

Run `pwsh -File build.ps1` from this folder on Windows x64 with the .NET 10 SDK. Output goes to dist. The script exercises simulated switching and launches the packaged binary against a local test host for read-only enumeration. Run `dotnet run --project tests` for simulated tests alone.

The Windows backend in src/Windows includes the Core Audio interop adapted from AudioPilot. Plugin.cs handles device-independent events and Face.cs renders the keys. For Linux and macOS, implement IOutputs for the native default sink or output, expose supported modes to the inspector, select the backend in Program.cs, and add tested targets to the manifest. Neither platform is supported in this release.


## Releases

GitHub Actions builds a Windows package on pushes to main, pull requests and manual runs. Hosted builds use simulated outputs because runners may lack audio hardware. Run the full build locally to verify live device enumeration. Update Version in manifest.json and push a matching tag such as v0.1.0 to publish the tested package as a GitHub Release.
