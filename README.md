# A Place for Every Potion — Archipelago integration

**1.0 RC1 – First Stable Release Candidate** — unofficial game integration. Requires a legally obtained copy of the game, Archipelago 0.6.7 or later (minimum declared version), and BepInEx Unity IL2CPP with generated interop assemblies.

> **BepInEx requirement and compatibility:** This integration uses BepInEx Unity IL2CPP to load the C# game mod. **BepInEx Unity IL2CPP 6.0.0-be.793 (Bleeding Edge Build 793)** was used during development and testing. Newer BepInEx builds have not been tested, and compatibility with them is unknown. We recommend using the tested build for RC1.
>
> [Official BepInEx Downloads (Bleeding Edge)](https://builds.bepinex.dev/projects/bepinex_be)
>
> Required download for Windows and Linux / Proton: [BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip)
>
> Do not download the Unity Mono version.

## Features
- Multiworld item and location synchronization; skill, shelf, section, potion bundle and beaker unlocks.
- Full lab (4,160 potions), shelving count or mixing count victory goals.
- Potion licenses, local check restrictions, milestones, Hot Air, Mysterious Notes, traps and DeathLink.
- Optional progressive Auto Collect (F6), Auto Shelve (F7) and Sprint; configurable starting skills.
- Local backup and reconnect support; hybrid server backup is tentatively planned for 1.2.

## Installation and first connection

Start with the [Getting Started guide](docs/Getting-Started.md) for the complete installation, room connection and first-start procedure. Platform-specific instructions are available for [Windows](docs/Installation-Windows.md) and [Linux / Proton](docs/Installation-Linux.md).

> [!IMPORTANT]
> After connecting successfully in the Archipelago menu, select **Start AP save (restart required)**. The game closes intentionally. Launch it again through Steam so the integration can create or load the Archipelago save for your room and slot. A successful menu connection alone is not enough.

## Source
`GameMod/` contains the C# plugin; `APWorld/a_place_for_every_potion/` contains the complete Python package and its data. See [building](docs/Build-from-Source.md). The [generated YAML](Templates/A%20Place%20for%20Every%20Potion.yaml) documents the options.

## Documentation

- [Getting started](docs/Getting-Started.md)
- [Known issues](docs/Known-Issues.md)
- [Development roadmap](docs/ROADMAP.md)

- [Technical architecture](docs/Architecture.md)
- [Troubleshooting](docs/Troubleshooting.md)
- [YAML options](docs/YAML-Options.md)
- [Maintainer guide](docs/Maintainer-Guide.md)

## Status
RC1 passed the reported build, seed, connection, starting skill, F6/F7, sprint, HUD and dynamic license tests on Linux. Universal Tracker and reconnect were not retested for RC1. Windows installation is not yet validated. This is not a claim of official Archipelago approval.

### Known limitations

- RC1 generates enabled potion check categories independently of the selected count-based victory goal. This can produce disproportionately large location pools in smaller multiworld sessions.
- The first public beta multiplayer test was discontinued early because of concerns about the number of APFEP checks; it was not a completed technical validation run.
- A manifest compatibility warning was reported during generation with Archipelago 0.6.7. Compatibility with future Archipelago versions has not been verified.

## Development roadmap

| Version | Planned scope |
| --- | --- |
| 1.0 RC1 | First Stable Release Candidate |
| 1.1 | Dynamic Check & License Scaling: configurable potion check percentages, optional goal-based reduction and corresponding potion license scaling |
| 1.2 | Hybrid local/server backup and recovery (tentative) |

The planned 1.1 and 1.2 features are not part of the current RC1 release. The roadmap may change based on testing and community feedback.

## License

The original integration code is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

A Place for Every Potion is a separate commercial game. This project is an unofficial Archipelago integration and does not include proprietary game binaries.

### Game Data and Third-Party Rights

The following data files were created specifically during the development of this Archipelago integration:

- **`data.json`:** Defines game-related entities and assigns numerical identifiers required for Archipelago integration.
- **`essence_catalog.json`:** Defines and organizes essence types, potion compositions, and their relationships for integration and progression logic.
- **`Experience.json`:** Documents the game's experience progression curve for use within the integration.

These files were created to support the technical implementation and interoperability of the integration. Their game-related contents are based on the original game's mechanics and values.

The MIT license applies to the original integration code and independently created project content to the extent that the project maintainer holds the necessary rights. It does not grant ownership of or rights to underlying third-party game content or data. The redistribution rights for underlying game data have not been independently verified.

All rights to A Place for Every Potion and its original game content remain with their respective rights holders.

## Development Transparency & AI Disclosure

This project was developed with extensive assistance from OpenAI's ChatGPT.

AI assistance was used to generate and revise C# and Python source code, investigate bugs, develop Archipelago integration logic, optimize seed generation, prepare installation scripts, and create documentation.

### My Role in Development

As the project maintainer, I provided the gameplay ideas, feature concepts, design decisions, balancing requirements, and functional specifications. ChatGPT translated these ideas and requirements into technical implementations and assisted with debugging and code revisions.

This collaborative approach was particularly important during the development of the final quality-of-life features:

- **Progressive Auto Collect:** Global collection of finished potions, including color prioritization, available hand capacity, and progressive cooldown reductions.
- **Progressive Auto Shelve:** Global shelving of eligible held potions, progressive cooldown reductions, and integration with existing gameplay restrictions.
- **Progressive Sprint:** Additional sprint speed upgrades while preserving normal walking speed.
- **Quality-of-Life HUD:** Cooldown displays, keybind assignments, and interface adjustments.

I defined the desired gameplay behavior, provided feedback during development, requested corrections, and tested the resulting implementations in the actual game.

### Testing and Development Decisions

Throughout development, I performed extensive practical testing, including multiple online multiplayer alpha tests, progression and softlock testing, performance comparisons, configuration testing, and gameplay regression tests.

Development decisions were based on practical test results and feedback. AI-generated implementations were repeatedly revised when they did not meet the intended gameplay requirements or failed during testing.

### Responsibility and Maintenance

I take responsibility for the code published in this repository and for maintaining and supporting this project.

The source code is publicly available for inspection, review, and community contributions. Bug reports, technical feedback, and constructive criticism are welcome.

This is an unofficial Archipelago integration and is not affiliated with the original game developers or officially endorsed by the Archipelago project.
