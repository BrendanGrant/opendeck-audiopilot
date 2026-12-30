param([switch]$Headless)
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$manifest = Get-Content manifest.json -Raw | ConvertFrom-Json
$root = Join-Path $PSScriptRoot ("build/" + [guid]::NewGuid())
$plugin = Join-Path $root ($manifest.UUID + ".sdPlugin")
New-Item -ItemType Directory -Path $plugin -Force | Out-Null
Copy-Item manifest.json,README.md,assets,ui -Destination $plugin -Recurse
dotnet publish src -c Release -o "$plugin/bin" -p:DebugType=None -p:UseSharedCompilation=false
if ($LASTEXITCODE) { throw "Publish failed" }
if ($Headless) {
    dotnet run --project tests -p:UseSharedCompilation=false
} else {
    dotnet run --project tests -p:UseSharedCompilation=false -- "$plugin/bin/OpenDeck.AudioPilot.exe"
}
if ($LASTEXITCODE) { throw "Tests failed" }
New-Item -ItemType Directory -Force dist | Out-Null
$archive = Join-Path $root "plugin.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($plugin,$archive,[IO.Compression.CompressionLevel]::Optimal,$true)
Copy-Item $archive dist/opendeck-audiopilot.streamDeckPlugin -Force
Write-Output $plugin
