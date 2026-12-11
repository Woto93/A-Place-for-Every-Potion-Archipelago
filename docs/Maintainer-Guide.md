# APFEP maintainer guide

Scope: 1.0 RC1 (Public Beta). This is a practical companion to [Architecture](Architecture.md), [Troubleshooting](Troubleshooting.md), [YAML options](YAML-Options.md) and [Build from source](Build-from-Source.md). It describes the RC1 baseline; planned features are not available yet.

## 1. Understand the two components

The Python APWorld runs on the host during generation. It defines items, locations, access rules, victory conditions and slot data. The C# BepInEx plugin runs in the player's Unity IL2CPP game and applies received items, observes gameplay and reports checks and victory to the server. A host does not need the game plugin. A player needs the matching plugin and a compatible generated seed.

| Question or symptom | Start investigating here |
| --- | --- |
| YAML option rejected | `APWorld/a_place_for_every_potion/__init__.py`, `Templates/` |
| Incorrect check count or victory target | `count_locations.py`, `victory.py`, `__init__.py` |
| Unreachable progression | `strict_access.py`, `strict_logic.py`, `alternative_access.py`, `bootstrap.py` |
| License budget or remote placement | `license_budget.py`, `license_preview.py`, `license_retry.py`, `local_checks.py` |
| Tracker reconstruction | `tracker_sync.py`, `tracker_counts.py` |
| Connection, item receipt or check reporting | `GameMod/ApClient.cs`, `SessionIdentity.cs` |
| Native skills or unlocks | `SkillGrant.cs`, `ColorUnlock.cs`, `BeakerUnlock.cs` |
| F6/F7 or sprint behavior | `ProgressiveQoL.cs`, `QoLControls.cs`, `QoLCollect.cs`, `QoLShelve.cs` |
| Traps or DeathLink | `Traps.cs`, `ApClient.cs` |
| Save or backup issues | `SaveIsolation.cs`, `LocalBackup.cs`, `SaveBackup.cs`, `ApClient.cs` |

Python filenames in this table are relative to the APWorld package; C# filenames are relative to `GameMod/`.

## 2. Frequently asked technical questions

**Why does a goal of 1,000 potions still generate 4,160 checks?** RC1 separates the victory threshold from the enabled count-location categories. Each enabled category contains 4,160 locations. The goal determines when victory is reported, not how many locations are generated. Additional beaker, skill and milestone checks may increase the total. Optional goal-based reduction is planned for 1.1.

**Why must potion_goal be at least one in Mixed Potion Count mode?** Both numeric options are validated by the generator. Use one as the unused shelving-goal placeholder. Mixed Potion Count does not require shelving for victory.

**How do licenses work?** The starting limit provides initial capacity. RC1 budgets licenses against 4,160 potions; for a fixed size the count is rounded up from the remaining capacity divided by the size. Dynamic mode selects one effective size within the configured range, rather than independently rolling every license. Remote-only placement needs sufficient eligible foreign locations. A valid YAML does not guarantee a feasible fill.

**How does the tracker know the original layout?** The APWorld exports a seed-specific snapshot for reconstruction. It must restore the original mappings instead of rolling new ones. The tracker uses conservative access rules; it is not a direct simulation of every native action.

**Why does a progressive sprint upgrade not immediately increase speed?** Native Sprint is a prerequisite. Extra ranks add 10% each to sprint speed, up to 50%; walking speed is unchanged. Sprint Lock overrides sprint. F6 collects finished potions; F7 shelves eligible held potions and requires native Auto Shelve. Cooldowns depend on rank and successful use.

**Can server backup restore a lost save automatically?** Not in RC1. Experimental server snapshot functionality exists, but automatic remote restoration is unfinished. Preserve local state and do not overwrite remote snapshots to troubleshoot. Hybrid Backup is provisionally deferred to 1.2.

## 3. Triage a bug report

1. Record APFEP version, APWorld version, Archipelago version, game version, BepInEx build, OS and whether Proton is used.
2. Ask for the relevant YAML, generator log or `BepInEx/LogOutput.log`, exact expected behavior and actual behavior. Ask for reproducible steps and whether the issue occurs on a fresh seed or reconnect.
3. Remove room passwords, private server addresses and other sensitive information before publishing logs. Preserve original logs and saves privately. Do not request proprietary game DLLs in public issues.
4. Identify the failing layer: generation, plugin build/load, connection, item application, native gameplay, reporting, tracker or persistence.
5. Reproduce with the smallest practical configuration. For progression or remote-only placement, reproduce in a representative multiworld as well as a solo seed where applicable.
6. Record the fix, affected files, test evidence and remaining limitations. Do not close an issue merely because the YAML parses or the plugin compiles.

## 4. Build and verify a candidate

Use a separate development branch, leaving the published RC1 tag unchanged. Keep a clean copy of the baseline and review the diff before publishing.

From the repository root, build the APWorld:

```sh
python build_apworld.py
```

The output is `dist/a_place_for_every_potion.apworld`. Install it in `custom_worlds`, not `Players`. The archive contains the Python package directory with its Python and JSON files.

With the .NET 8 SDK and a prepared BepInEx game installation, build the plugin:

```sh
dotnet build GameMod/APFEP.Diagnostics.csproj -c Release "-p:GameDir=/path/to/game"
```

The project targets net6.0 and produces `GameMod/bin/Release/net6.0/APFEP.Archipelago.Diagnostics.dll`. Follow the platform installation guide for deployment. Close the game before replacing the plugin. Build against the user's own game/BepInEx assemblies; do not redistribute those assemblies without permission.

Compare the APWorld archive members and their contents with the source tree, rather than relying on ZIP byte equality (timestamps and compression may differ). Compare installer source files against the release commit. Record the commit and SHA-256 hashes of distributed artifacts. Check that release notes and documentation accurately describe the shipped version.

## 5. Regression checklist

| Test | RC1 reported status |
| --- | --- |
| C# build, seed generation, server connection | Passed |
| Starting skills, F6 collect, F7 shelve | Passed |
| Sprint speed, HUD ordering, dynamic licenses | Passed |
| RC1 Universal Tracker reconstruction | Not retested |
| RC1 save/reconnect | Not retested |
| Windows installation | Not validated |
| Open Beta #1 complete multiplayer run | Ended early due to check-count concerns |

For each new candidate, repeat relevant tests and record the actual configuration and outcome. Include traps, DeathLink, goal reporting, local-only checks, remote-only licenses, starting skills, both license modes and reconnect. For 1.1, test reduction on and off, small and large goals, both check categories, tracker reconstruction and a multiplayer fill. Verify that every required item fits and that the item and location counts match. Confirm that reduced locations do not strand required progression. A successful fill alone does not establish that native gameplay is free of softlocks.

## 6. Changes requiring coordinated review

Keep stable item and location IDs consistent between Python and C#. Review slot-data serialization and consumers together. Review tracker snapshots whenever seed-specific mappings change. Any change to check counts must account for licenses, mandatory unlocks, milestones, completion checks, skill-point access, local restrictions and filler. Do not remove required progression items merely to make the pool fit.

## 7. Release and community responsibilities

The maintainer is responsible for understanding, reviewing and supporting published code, including AI-assisted changes. Explain what is known, what was tested and what remains uncertain. Keep source publicly readable and aligned with release artifacts. Preserve required third-party attribution and verify redistribution rights for code and data before publishing. The repository's MIT license does not grant rights to third-party assets. The integration is unofficial; permission to post in a community is not official upstream acceptance.

When a question cannot be answered from the code or evidence, say so and investigate rather than guessing. Keep private information out of public issues; see the repository security policy.

## 8. Roadmap boundaries

- RC1: current Public Beta baseline. The reported manifest compatibility warning remains unresolved.
- 1.1: optional `limit_potion_checks_to_goal` (default off), corresponding license scaling and progression validation. Not implemented in RC1.
- 1.2 (tentative): Hybrid Backup completion, subject to higher-priority issues.

Keep these planned changes separate from RC1 bug reports and release claims.
