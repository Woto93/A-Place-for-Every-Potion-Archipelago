param([Parameter(Mandatory=$true)][string]$GameDir)
$ErrorActionPreference = 'Stop'
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$root = $PSScriptRoot
foreach ($file in @('GameAssembly.dll','BepInEx/core/BepInEx.Core.dll','BepInEx/core/BepInEx.Unity.IL2CPP.dll','BepInEx/core/Mono.Cecil.dll','BepInEx/interop/CodeBase.dll')) {
    if (!(Test-Path -LiteralPath (Join-Path $GameDir $file))) { throw "Missing prerequisite: $file" }
}
Get-Command dotnet -ErrorAction Stop | Out-Null
& dotnet build (Join-Path $root 'GameMod/APFEP.Diagnostics.csproj') -c Release "-p:GameDir=$GameDir"
if ($LASTEXITCODE -ne 0) { throw 'Build failed; installed plugin unchanged.' }
$name = 'APFEP.Archipelago.Diagnostics.dll'
$output = Join-Path $root "GameMod/bin/Release/net6.0/$name"
if (!(Test-Path -LiteralPath $output)) { throw 'Build output missing.' }
$dest = Join-Path $GameDir 'BepInEx/plugins/APFEP'
$backup = Join-Path $GameDir 'BepInEx/APFEP-backups'
New-Item -ItemType Directory -Force -Path $dest,$backup | Out-Null
$target = Join-Path $dest $name
if (Test-Path -LiteralPath $target) { Copy-Item -LiteralPath $target -Destination (Join-Path $backup ("previous-" + (Get-Date -Format 'yyyyMMdd-HHmmssfff') + '.dll')) }
Copy-Item -LiteralPath $output -Destination $target -Force
if ((Get-FileHash $output).Hash -ne (Get-FileHash $target).Hash) { throw 'Installed file hash mismatch.' }
Write-Host 'Installation complete. Start the game.'
