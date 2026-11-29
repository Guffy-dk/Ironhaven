# One art iteration on the owner's Windows PC: rebuild Blender models, import, build C#, capture in-game frames.
# Usage: ./scripts/godot-review.ps1 -Out docs/design/hero/pass2 [-Steps levels] [-Dusk]
# Steps are build_summer_harbour.py step names (levels, lighthouse, creatures, nature, fir); empty = skip Blender.
param(
	[Parameter(Mandatory = $true)][string]$Out,
	[string[]]$Steps = @('levels'),
	[switch]$Dusk
)
# Continue: Windows PowerShell 5.1 turns a native tool's stderr warnings into errors; real failures are checked below.
$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
$godot = (Get-ChildItem "$env:LOCALAPPDATA\Programs\Godot-4.4.1-mono" -Recurse -Filter 'Godot_v4.4.1-stable_mono_win64_console.exe' | Select-Object -First 1).FullName
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
$log = Join-Path $env:TEMP 'ironhaven-review.log'
'' | Set-Content $log
if ($Steps.Count -gt 0 -and $Steps[0]) {
	$started = Get-Date
	& $blender -b --python scripts/blender/build_summer_harbour.py -- assets-cache godot/assets/models @Steps *>> $log
	if (Select-String -Path $log -Pattern 'Traceback' -Quiet) { Get-Content $log | Select-String -Pattern 'Traceback|Error' -Context 0,4 | Select-Object -Last 3; throw 'Blender build failed' }
	# Godot unpacks a GLB's textures to <model>_*.jpg once and never refreshes them, so a rebuilt model would keep its
	# old (baked, tinted) textures. Drop the unpacked files of every model rebuilt in this run, and the model's own
	# .import (it points at the old textures by UID), so the import starts fresh.
	foreach ($glb in Get-ChildItem godot/assets/models -Filter *.glb | Where-Object { $_.LastWriteTime -ge $started }) {
		Get-ChildItem godot/assets/models -Filter "$($glb.BaseName)_*" | Where-Object { $_.Name -match '\.(jpg|png)(\.import)?$' } | Remove-Item -Force
		Remove-Item -Force -ErrorAction SilentlyContinue "$($glb.FullName).import"
	}
}
$env:DOTNET_NOLOGO = 1
& $dotnet build godot/Ironhaven.csproj -c Debug -v q -nologo *>> $log
if ($LASTEXITCODE -ne 0) { throw 'C# build failed' }
& $godot --headless --path godot --import *>> $log
$target = (Join-Path $root $Out) -replace '\\', '/'
New-Item -ItemType Directory -Force $target | Out-Null
$args = @('--path', 'godot', '--resolution', '1920x1080', '--', "--capture=$target")
if ($Dusk) { $args += '--dusk' }
& $godot @args *>> $log
Select-String -Path $log -Pattern 'captured|SCRIPT ERROR|Unhandled' | ForEach-Object { $_.Line }
