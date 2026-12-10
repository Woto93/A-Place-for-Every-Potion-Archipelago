# A Place for Every Potion — Archipelago integration

**1.0 RC1 / Public Beta preparation** — unofficial game integration. Requires a legally obtained copy of the game, Archipelago 0.6.7 or later (minimum declared version), and BepInEx Unity IL2CPP with generated interop assemblies.

## Features
- Multiworld item and location synchronization; skill, shelf, section, potion bundle and beaker unlocks.
- Full lab (4,160 potions), shelving count or mixing count victory goals.
- Potion licenses, local check restrictions, milestones, Hot Air, Mysterious Notes, traps and DeathLink.
- Optional progressive Auto Collect (F6), Auto Shelve (F7) and Sprint; configurable starting skills.
- Local backup and reconnect support; hybrid server backup is deferred to 1.1.

## Installation
See [Windows](docs/Installation-Windows.md) or [Linux / Proton](docs/Installation-Linux.md). Install the matching `a_place_for_every_potion.apworld` in Archipelago's `custom_worlds` directory, removing older copies. Generate Template Options in the Launcher and configure a player YAML. Generate a seed, start or join the room, then connect from the game menu using the room host, port, slot and password if required.

## Source
`GameMod/` contains the C# plugin; `APWorld/a_place_for_every_potion/` contains the complete Python package and its data. See [building](docs/Build-from-Source.md). The [generated YAML](Templates/A%20Place%20for%20Every%20Potion.yaml) documents the options.

## Status
RC1 passed the reported build, seed, connection, starting skill, F6/F7, sprint, HUD and dynamic license tests on Linux. Universal Tracker and reconnect were not retested for RC1. Windows installation is not yet validated. This is not a claim of official Archipelago approval.

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

A Place for Every Potion is a separate commercial game. This project is an unofficial Archipelago integration and does not include proprietary game binaries.

## Development Transparency & AI Disclosure

This project was developed with extensive assistance from OpenAI's ChatGPT.

AI assistance was used to generate and revise C# and Python source code, investigate bugs, develop Archipelago integration logic, optimize seed generation, prepare installation scripts, and create documentation.

As the project maintainer, I directed the development process, defined gameplay requirements, selected features and configuration options, and performed practical in-game testing, including multiple online multiplayer alpha tests.

I take responsibility for the code published in this repository and for maintaining and supporting this project.

The source code is publicly available for inspection, review, and community contributions. Bug reports, technical feedback, and constructive criticism are welcome.

This is an unofficial Archipelago integration and is not affiliated with the original game developers or officially endorsed by the Archipelago project.
