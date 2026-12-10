# Linux / Steam Proton installation
Install the game and a compatible Windows BepInEx Unity IL2CPP build into its game directory. Configure Proton to load the BepInEx proxy DLL (for winhttp-based distributions, Steam launch options: `WINEDLLOVERRIDES="winhttp=n,b" %command%`). Start once to generate interop assemblies, then close the game. Confirm `BepInEx/interop/CodeBase.dll` exists.

Extract this package and run `bash install.sh` from its root. For a custom Steam library, use `bash install.sh "/path/to/A Place for Every Potion"`. The existing installer uses an installed .NET SDK or downloads .NET 8 locally if none is available. It backs up the previous plugin.

Copy the matching APWorld into Archipelago's `custom_worlds`, remove older copies, generate Template Options and a seed, then connect in game. Existing configurations may require `EnableExperimentalQoLAdapters = true`. The RC1 Linux build and gameplay were tested; fresh BepInEx setup instructions depend on the chosen BepInEx distribution.
