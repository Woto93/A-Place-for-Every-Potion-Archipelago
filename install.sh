#!/usr/bin/env bash
set -euo pipefail
cd -- "$(dirname -- "$0")"
root=$PWD
exec > >(tee "$root/APFEP-Install-Phase7.log") 2>&1
name='A Place for Every Potion'
game=${1:-}
if [[ -z "$game" ]]; then
  for base in "$HOME/.local/share/Steam" "$HOME/.steam/steam" "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam"; do
    candidate="$base/steamapps/common/$name"
    if [[ -f "$candidate/GameAssembly.dll" ]]; then game=$candidate; break; fi
  done
fi
if [[ -z "$game" ]]; then read -r -p 'Pfad zum Spielordner: ' game; fi
game=$(realpath -- "$game")
for f in GameAssembly.dll BepInEx/core/BepInEx.Core.dll BepInEx/core/BepInEx.Unity.IL2CPP.dll BepInEx/core/Mono.Cecil.dll BepInEx/interop/CodeBase.dll; do
  [[ -f "$game/$f" ]] || { echo "Datei fehlt: $game/$f"; exit 1; }
done
sdk="$HOME/.local/share/apfep-archipelago/dotnet"
if command -v dotnet >/dev/null && [[ -n $(dotnet --list-sdks) ]]; then
  compiler=$(command -v dotnet)
else
  compiler="$sdk/dotnet"
  if [[ ! -x "$compiler" ]]; then
    echo 'Installiere .NET 8 SDK lokal (kein sudo erforderlich). Internetzugang erforderlich.'
    mkdir -p "$sdk"
    tmp=$(mktemp); trap 'rm -f "$tmp"' EXIT
    curl --fail --location --silent --show-error https://dot.net/v1/dotnet-install.sh -o "$tmp"
    bash "$tmp" --channel 8.0 --install-dir "$sdk" --no-path
  fi
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
rm -rf -- "$root/GameMod/bin" "$root/GameMod/obj"
if ! "$compiler" build "$root/GameMod/APFEP.Diagnostics.csproj" -c Release "-p:GameDir=$game"; then
  echo "FEHLER: Build fehlgeschlagen. Alte DLL bleibt installiert. Nicht testen." >&2
  exit 1
fi
output="$root/GameMod/bin/Release/net6.0/APFEP.Archipelago.Diagnostics.dll"
test -f "$output"
mkdir -p "$game/BepInEx/plugins/APFEP"
backup="$game/BepInEx/APFEP-backups"
mkdir -p "$backup"
old="$game/BepInEx/plugins/APFEP/APFEP.Archipelago.Diagnostics.dll"
if [[ -f "$old" ]]; then cp -p "$old" "$backup/previous-$(date +%Y%m%d-%H%M%S).dll"; fi
install -m 644 "$output" "$game/BepInEx/plugins/APFEP/APFEP.Archipelago.Diagnostics.dll"
cmp -- "$output" "$old"
sha256sum "$output" "$old"
printf '\nInstallation abgeschlossen. Starte das Spiel bis zum Hauptmenü.\nEreignisdatei: %s/BepInEx/APFEP-Events-*.txt\n' "$game"
