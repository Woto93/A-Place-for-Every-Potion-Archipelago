# Getting Started — APFEP 1.0 RC1

This guide covers installation, room connection and the required restart for the First Stable Release Candidate of the unofficial A Place for Every Potion Archipelago integration.

## 1. Requirements and downloads

- A legally obtained copy of A Place for Every Potion.
- Archipelago 0.6.7 (minimum declared version; future versions are not yet verified).
- BepInEx Unity IL2CPP 6.0.0-be.793 (Bleeding Edge Build 793) (tested on Linux / Proton).
- The .NET 8 SDK for building the plugin locally.

Download `APFEP-1.0-RC1-Windows-Linux.zip` and, if needed separately, `a_place_for_every_potion.apworld` from the [RC1 release](https://github.com/Woto93/A-Place-for-Every-Potion-Archipelago/releases/tag/v1.0.0-rc1). Extract the installation ZIP to a working folder, not the Archipelago Players folder.

> **BepInEx requirement and compatibility:** This integration uses BepInEx Unity IL2CPP to load the C# game mod. **BepInEx Unity IL2CPP 6.0.0-be.793 (Bleeding Edge Build 793)** was used during development and testing. From the [official BepInEx downloads](https://builds.bepinex.dev/projects/bepinex_be), select [BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip) for Windows or Linux / Proton. Do not download the Unity Mono version. Newer BepInEx versions have not been tested, and compatibility with them is unknown. We recommend using the tested version for RC1.

## 2. Install the game mod

Open the game's installation directory through Steam (Manage → Browse local files). Install the compatible BepInEx Unity IL2CPP distribution there. Launch the game once, allow interop generation to finish, and close it. Confirm that `BepInEx/interop/CodeBase.dll` exists.

### Windows

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Open PowerShell in the extracted package directory and run the following command, replacing the example path with your actual game directory:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -GameDir "C:\path\to\A Place for Every Potion"
```

See [Windows installation](Installation-Windows.md). Windows installation has not yet been validated on a real game installation.

### Linux / Steam Proton

For winhttp-based BepInEx distributions, set the Steam launch options to:

```bash
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

After interop generation, open a terminal in the extracted package directory and run:

```bash
bash install.sh
```

For a custom Steam library, supply the game directory:

```bash
bash install.sh "/path/to/A Place for Every Potion"
```

The Linux installer uses an installed .NET SDK or downloads .NET 8 locally if needed. Both installers build the plugin locally and back up the previous plugin. See [Linux installation](Installation-Linux.md).

## 3. Prepare the Archipelago room

The seed generator needs the matching `a_place_for_every_potion.apworld` in Archipelago's `custom_worlds` directory. Remove older copies of this APWorld. Do not put APWorld or installation ZIP files in `Players`.

In the Archipelago Launcher, use Generate Template Options, configure the player YAML, and provide it to the person generating the multiworld. If you are hosting or generating yourself, generate the seed and start the room. If joining an existing room, use the room details and slot assigned by its host; do not generate a separate seed.

See [YAML options](YAML-Options.md) for configuration details. RC1 may generate many checks even with a smaller victory goal; discuss this with the host before generation.

## 4. Connect from the game menu

Launch the modded game and open the Archipelago connection menu. Enter the room's connection details:

| Field | Example / meaning |
| --- | --- |
| Server / hostname | `archipelago.gg` for a room hosted there; otherwise use the host's address |
| Port | The actual room port, not a fixed default |
| Slot name | Your exact player slot name from the generated seed |
| Password (optional) | The room password, if required |
| Secure WebSocket (wss) | Enable the checkbox for secure WSS endpoints; leave it unchecked for unencrypted WS endpoints |

Select **Connect** and wait for a successful connection. Do not share your password in screenshots or logs.

## 5. Required restart — create or load your AP save

> [!IMPORTANT]
> Connecting successfully in the menu does not start the Archipelago playthrough. You must use the dedicated AP save restart action before playing.

1. After the connection succeeds, select **Start AP save (restart required)** in the Archipelago menu (German: **AP-Spielstand starten (Neustart)**).
2. The game closes intentionally. This is expected behavior, not a crash.
3. Launch A Place for Every Potion again through Steam.
4. Allow the integration to create or load the save associated with your Archipelago room and slot. The configured start mode comes from the seed.
5. Verify that you are in the intended AP playthrough before making progress.

Do not start a normal vanilla New Game as a substitute for this restart. Do not delete existing saves. When returning to an existing AP run, use the same room and slot. If a port-change prompt appears, only select the resume option when you intend to resume the same run; do not create a new save by mistake.

## 6. If something goes wrong

Check the room details, matching mod/APWorld versions, BepInEx installation and `BepInEx/LogOutput.log`. If progressive QoL adapters are unavailable in an existing configuration, check `EnableExperimentalQoLAdapters = true` as described in the platform installation guides. See [Troubleshooting](Troubleshooting.md) and [Known Issues](Known-Issues.md).

RC1 was tested on Linux; Windows installation and RC1-specific reconnect/Universal Tracker regression tests remain unvalidated. Report problems through the repository's Issues section with the version, platform, relevant log excerpts and reproduction steps (remove credentials).
