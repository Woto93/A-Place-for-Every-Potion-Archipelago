# Windows installation (untested)
1. Install the game through Steam. Open its installation directory using Steam's Browse local files command.
2. Install a compatible BepInEx Unity IL2CPP build for the game's architecture. Start the game once and close it after interop generation completes. Check that `BepInEx/interop/CodeBase.dll` exists.
3. Install the .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0 .
4. Extract the source package. Open PowerShell in its root and run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -GameDir "C:\path\to\A Place for Every Potion"
```

5. Install the matching APWorld in Archipelago's `custom_worlds`, generate a YAML and connect to your room. For existing configurations, ensure `EnableExperimentalQoLAdapters = true` if using progressive QoL.

The script builds locally and backs up the old plugin before replacement. The Windows path has not yet been tested on a real game installation. Do not delete existing saves or configuration files.
