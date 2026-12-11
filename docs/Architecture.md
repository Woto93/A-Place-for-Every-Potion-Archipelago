# APFEP architecture — 1.0 RC1

This document describes the RC1 implementation, not the planned 1.1 features. APFEP is an unofficial integration for A Place for Every Potion.

## Components and data flow

```mermaid
flowchart LR
    Y[Player YAML] --> W[Python APWorld]
    W --> G[Archipelago generator]
    G --> S[Multiworld server]
    S -->|Slot data and items| C[C# BepInEx plugin]
    C -->|Location checks and goal status| S
    C -->|Harmony hooks and native adapters| N[Unity IL2CPP game]
    N -->|Gameplay events| C
    C --> L[Local session state]
    W --> T[Tracker reconstruction data]
```

The host installs the APWorld in `custom_worlds`; the player installs the game plugin. The host does not need the game or BepInEx to generate a seed. See the platform installation guides and [Build from source](Build-from-Source.md).

## Python APWorld

The entry point is `APWorld/a_place_for_every_potion/__init__.py`, which defines `PotionOptions` and `PotionWorld`. The world uses a single Menu region with location-specific access rules.

| Stage | Responsibility |
| --- | --- |
| `generate_early` | Normalize check options, establish goal targets, build initial unlock masks and bundle maps, or restore a tracker snapshot. |
| `create_regions` | Create enabled count, milestone, completion, beaker and skill-point locations; apply owner-only placement restrictions. |
| `create_items` | Build skill and unlock pools, precollect configured starting skills, resolve license budgets and fill remaining locations with filler, notes and enabled traps. |
| `set_rules` | Attach conservative reachability rules and the completion condition. |
| `fill_slot_data` | Export seed-specific configuration for the client and tracker. |

### Locations and victory

`count_locations.py` defines 4,160 mixing and 4,160 shelving count locations, with stable IDs `170000001`–`170004160` and `171000001`–`171004160`. Full Lab requires 4,160 shelved potions; Potion Count uses `potion_goal`; Mixed Potion Count uses `mixed_potion_goal`. RC1 requires numeric goals of at least one, even for an unused goal field.

RC1 does not trim count locations to the victory target. Each enabled category contains all 4,160 locations. Mixed Potion Count forces mixing checks on; shelving goals force shelving checks on. In mixed mode, section and shelf completion checks require shelving checks. The laboratory has 13 families, each with four sections of 80 slots. Beaker, milestone and skill-point locations are separate from potion count locations.

### Unlocks and reachability

`starting.py`, `bundles.py` and `beakers.py` build the initial layout and unlock mappings. Combined unlocks may require color, section and potion-bundle items together. The catalog data is stored in JSON files in the Python package.

`strict_access.py` builds a conservative completion witness from the essence catalog, unlock requirements and beaker mapping. `strict_logic.py` supplies conservative experience calculations. `alternative_access.py` and `license_preview.py` evaluate reachability; the licensed witness uses a fixed completion order and cached inventory-dependent results. These are generation models, not a proof of every possible native gameplay action. The final Archipelago fill and practical gameplay tests remain necessary.

### Potion licenses and item budgets

In RC1, the license count is `ceil((4160 - starting_potion_limit) / potion_license_size)`. Dynamic mode selects one effective license size within the configured range (2–5), rather than rolling a different size for each item. `license_budget.py` screens foreign location capacity and uses integer max flow for shared remote-only license demand; `license_preview.py` selects a size that fits the budget. The final fill is authoritative. Impossible budgets raise errors instead of silently dropping required items.

`create_items` checks that required items fit the available locations and that the final item count equals the location count. `filler.py` handles remaining items. `local_checks.py` handles owner-only location restrictions.

### Universal Tracker

`tracker_sync.py` exports options and layout data with schema 10 (legacy schema 9 is also accepted). Reconstruction restores the original mappings rather than rerolling them. Fake generation without the required snapshot is rejected. Tracker reachability uses the conservative generation witness, not observed check totals as proof of additional reachability. RC1-specific tracker regression testing remains outstanding.

## C# game plugin

`GameMod/APFEP.Diagnostics.csproj` builds the BepInEx plugin. `Plugin.cs` installs hooks and connects native gameplay events to the client. `ApClient.cs` implements the Archipelago WebSocket session, accepts protocol 30 or 31, validates slot data, processes received items and reports checks and victory. The client declares Archipelago 0.6.7 in its Connect packet.

| Source | Responsibility |
| --- | --- |
| `ColorUnlock.cs`, `BeakerUnlock.cs`, `SkillGrant.cs` | Native unlock and skill integration. |
| `CompletionChecks.cs` | Track correct shelving and evaluate completion checks. |
| `ProgressiveQoL.cs`, `QoLControls.cs`, `QoLCollect.cs`, `QoLShelve.cs` | Progressive ability entitlements, input, cooldown HUD and native adapters. |
| `Traps.cs`, `NoteClient.cs`, `MysteriousNotes.cs`, `HotAir.cs` | Trap and flavor/hint systems. |
| `SessionIdentity.cs`, `SaveIsolation.cs`, `PortRecovery.cs` | Session identity, save separation and connection recovery. |
| `LocalBackup.cs`, `SaveBackup.cs` | Backup-related functionality. |

### Check reporting and persistence

`ApClient.ObserveCount` records durable negative UID markers for distinct completed potions, derives count checks and filters them against allowed server locations. Positive markers represent reportable locations. The client writes state through a temporary file before replacing the previous state file. Pending allowed checks are sent in batches of up to 256, with a three-second retry interval. Goal completion sends `StatusUpdate` with status 30. A session identity mismatch blocks reconnect rather than switching to a different seed or slot silently.

### Progressive quality of life

| Ability | Extra ranks | Effect |
| --- | --- | --- |
| Auto Collect (F6) | 3 | Cooldowns 30 / 15 / 5 seconds. |
| Auto Shelve (F7) | 5 | Requires native Auto Shelve; cooldowns 60 / 45 / 30 / 15 / 5 seconds. |
| Sprint | 5 | Requires native Sprint; multiplier increases by 0.1 per rank, up to 1.5. |

`ProgressiveQoL.cs` derives ranks from item history and native skill entitlements. `QoLControls.cs` uses configurable BepInEx keybindings, with a migration for the earlier reversed defaults. The cooldown HUD displays Collect above Shelve. The native adapters are enabled by default through the development configuration; their hooks remain dependent on the game implementation. Windows input APIs are used by the key polling code, including when running under Proton.

### Backup limitations

RC1 contains local backup code and experimental server backup code in `ApClient.cs`. The `ServerBackup` configuration defaults to true. The server path reads and writes a versioned gzip/base64 snapshot via Archipelago Data Storage, checks acknowledgements and blocks unsafe replacement of an existing remote backup. Automatic remote restoration is not implemented. Do not treat this as a completed hybrid recovery system. Hybrid backup completion is provisionally deferred to 1.2.

## Known limitations and planned changes

- RC1 generates full count-location categories even for smaller victory targets. Version 1.1 plans optional goal-based check reduction and corresponding license scaling. Neither is implemented in RC1.
- The RC1 manifest declares version and compatible_version 9; a reported loader with handler version 7 warns about it. Compatibility must be investigated before claiming support for newer Archipelago versions.
- Windows installation, RC1-specific tracker reconstruction and reconnect regression tests remain unverified in the reported RC1 test results.

## Maintenance boundaries

Keep Python location IDs, item IDs, slot-data fields, tracker snapshots and C# consumers consistent. Changes to check counts must also account for license budgets, milestones, completion and skill-point rules, required unlocks and filler. Test both enabled and disabled configurations, including actual multiplayer fill and gameplay. Do not infer successful generation from YAML parsing alone.
