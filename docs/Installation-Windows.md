# Windows installation (untested)
1. Install the game through Steam. Open its installation directory using Steam's Browse local files command.
2. Install the recommended BepInEx Unity IL2CPP 6.0.0-be.793 (Bleeding Edge Build 793) from the [official BepInEx downloads](https://builds.bepinex.dev/projects/bepinex_be). Select [BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip), not the Unity Mono version. This build was tested on Linux / Proton; native Windows installation and newer builds remain unverified. Start the game once and close it after interop generation completes. Check that `BepInEx/interop/CodeBase.dll` exists.
3. Install the .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0 .
4. Extract the source package. Open PowerShell in its root and run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -GameDir "C:\path\to\A Place for Every Potion"
```

5. Install the matching APWorld in Archipelago's `custom_worlds`, generate a YAML and connect to your room. For existing configurations, ensure `EnableExperimentalQoLAdapters = true` if using progressive QoL.

The script builds locally and backs up the old plugin before replacement. The Windows path has not yet been tested on a real game installation. Do not delete existing saves or configuration files.
