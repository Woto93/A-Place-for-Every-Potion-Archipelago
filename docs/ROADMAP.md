# Development Roadmap

This roadmap describes the current development plans for the unofficial A Place for Every Potion Archipelago integration. Planned features are subject to testing and feedback. No release dates are promised.

## 1.0 RC1 — First Stable Release Candidate (released)

- Archipelago item and location synchronization.
- Full Lab, Potion Count and Mixed Potion Count victory conditions.
- Potion licenses, unlocks, traps, DeathLink and configurable starting skills.
- Progressive Auto Collect, Auto Shelve and Sprint.
- Local backup and reconnect support.

Linux testing has been performed. Windows installation, Universal Tracker and reconnect have not been fully revalidated for RC1. This release is not officially endorsed by Archipelago.

### Public Beta feedback

Public Beta Test Run #1 highlighted a multiplayer balancing concern: a goal of 1,000 potions could still generate 4,160 potion checks in an enabled check category. The maintainer left the run early following feedback from other participants about the check count. This was not a completed technical validation of the release.

## 1.1 — Dynamic Check & License Scaling (planned)

The primary objective is to make the integration more suitable for multiplayer sessions with smaller victory goals or fewer individual potion checks.

- [ ] Add configurable percentages for enabled mixing and shelving checks, independently of the victory goal where progression permits. Validate the resulting item pool and license budget.
- [ ] Add an optional `limit_potion_checks_to_goal` YAML setting, disabled by default for backward-compatible behavior.
- [ ] Scale enabled potion check categories to the selected victory goal when the option is enabled. Preserve the full lab capacity of 4,160 potions and existing location identifiers.
- [ ] Scale the potion license budget using the selected goal, starting potion limit and configured fixed or dynamic license settings. Preserve remote-only restrictions.
- [ ] Adapt item pool construction, progression rules, milestones, local check restrictions and Safe Bootstrap as necessary.
- [ ] Ensure the game plugin and Universal Tracker agree with the generated active locations.
- [ ] Validate small goals, both check categories, Full Lab, disabled licenses and legacy behavior. Detect configurations that cannot accommodate required progression items rather than silently producing invalid seeds.
- [ ] Investigate the APWorld manifest compatibility warning before release.
- [ ] Run regression tests and multiplayer testing; update documentation and include the MIT license notice in distribution packages.

The exact implementation and supported configuration combinations will be confirmed during development. None of these changes are claimed to be available in RC1.

## 1.2 — Hybrid Backup (tentative)

Hybrid Backup has been deferred until after 1.1. The tentative objective is to combine local backup with Archipelago Data Storage, including safe recovery and synchronization of supported integration state.

Implementation, conflict handling and recovery testing remain outstanding. The version assignment may change if higher-priority issues arise.

## Development and release policy

Keep the public RC1 release unchanged while developing 1.1 separately. Publish new versions only after relevant validation, document known limitations, and keep public source code consistent with distributed releases. Community feedback may change priorities.

See the [README](../README.md), [architecture](Architecture.md), [troubleshooting guide](Troubleshooting.md), [YAML options](YAML-Options.md) and [maintainer guide](Maintainer-Guide.md) for additional information.
