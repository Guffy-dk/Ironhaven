# Start the Godot game on this Windows PC (owner, 29 Nov 2026: "make it playable in Windows").
# Builds the C# scripts, imports any new assets, and opens the game maximised. Until Godot's export templates are
# installed (a one-time ~1 GB download that needs the owner's go-ahead), this runs the project through the Godot
# editor binary instead of a stand-alone Ironhaven.exe; the game is the same.
# Usage: double-click scripts/play.cmd, or ./scripts/play-godot.ps1 [-Fullscreen]
param([switch]$Fullscreen)
$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$godot = (Get-ChildItem "$env:LOCALAPPDATA\Programs\Godot-4.4.1-mono" -Recurse -Filter 'Godot_v4.4.1-stable_mono_win64.exe' -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
if (-not $godot) { Write-Host 'Godot 4.4.1 .NET was not found in %LOCALAPPDATA%\Programs\Godot-4.4.1-mono.'; exit 1 }
if (-not (Test-Path godot/assets/models/drill-1.glb)) { Write-Host 'The game models are missing: run scripts/godot-review.ps1 once (Blender build) first.'; exit 1 }
$env:DOTNET_NOLOGO = 1
& 'C:\Program Files\dotnet\dotnet.exe' build godot/Ironhaven.csproj -c Debug -v q -nologo | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'C# build failed.'; exit 1 }
& ($godot -replace '\.exe$', '_console.exe') --headless --path godot --import *> $null
$display = if ($Fullscreen) { '--fullscreen' } else { '--maximized' }
Start-Process -FilePath $godot -ArgumentList @('--path', 'godot', $display)
