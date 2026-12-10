# Build from source
Install .NET 8 SDK and prepare BepInEx interop assemblies as described in the platform guide. Run `dotnet build GameMod/APFEP.Diagnostics.csproj -c Release "-p:GameDir=/path/to/game"`. Output: `GameMod/bin/Release/net6.0/APFEP.Archipelago.Diagnostics.dll`. Copy it to `BepInEx/plugins/APFEP/` with the game closed.

Build the APWorld with Python 3: `python build_apworld.py`. Copy the resulting `dist/a_place_for_every_potion.apworld` into Archipelago's custom_worlds. The archive root must contain the matching Python package directory. The game assemblies are not bundled; use your own installation.
