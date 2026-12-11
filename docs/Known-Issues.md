# Known Issues and Limitations

**Applies to:** APFEP 1.0 RC1 — First Stable Release Candidate

This document distinguishes known limitations, reported issues, and gaps in release testing. Planned improvements are not yet available in RC1.

## 1. High location count with smaller victory goals

**Status:** Known limitation; improvement planned for 1.1.

RC1 can generate the full set of 4,160 potion locations for an enabled potion check category even when a smaller potion count victory goal is selected. Other enabled check categories can increase the total further.

During Public Beta Test Run #1, a 1,000-potion goal was used. The run was discontinued by the maintainer after concerns from other participants about the disproportionately large number of APFEP checks. This was not a completed multiplayer validation run, nor was a technical softlock established by this outcome.

**Current recommendation:** Discuss the expected location count with the multiworld organizer before generating a seed. Disabling optional check categories may reduce the total, but RC1 does not provide goal-dependent potion check reduction.

**Planned improvement:** Version 1.1 will introduce configurable potion check percentages, optional goal-dependent check reduction and corresponding potion license scaling, subject to implementation and progression testing.

## 2. APWorld manifest compatibility warning

**Status:** Reported warning; compatibility investigation pending.

A generator log reported an invalid or missing manifest warning for the APFEP APWorld, including a manifest version mismatch (file version 9, handler version 7) and a warning about future Archipelago 0.7.0 compatibility.

The warning did not itself prevent the reported RC1 seed generation. Compatibility with Archipelago 0.7.0 is not established. Do not manually change the manifest version number as a presumed fix.

## 3. Generator input and YAML validation

**Status:** Known configuration pitfalls.

- Place the APWorld in Archipelago's `custom_worlds` directory, not in `Players`.
- Keep release ZIP archives out of the `Players` directory.
- `potion_goal` must be at least 1, even when using `mixed_potion_count` as the victory condition. Use `mixed_potion_goal` to configure the actual mixing target.
- Use the template matching the installed APWorld version.

See [Troubleshooting](Troubleshooting.md) and [YAML options](YAML-Options.md).

## 4. Release testing limitations

| Area | RC1 status |
| --- | --- |
| Linux build, seed generation and connection | Reported passed |
| Starting skills, progressive QoL abilities and HUD | Reported passed |
| Dynamic potion licenses | Reported passed |
| Windows installation | Not yet validated |
| Universal Tracker | Not retested specifically for RC1 |
| Save and reconnect | Not retested specifically for RC1 |
| Public Beta Test Run #1 | Discontinued before completion |

A missing release-specific test is not evidence that a feature is broken. Please report reproducible failures with the relevant logs.

## 5. Backup limitations

**Status:** Planned improvement.

RC1 provides local backup and reconnect support. A complete hybrid backup and automatic recovery workflow using Archipelago Data Storage is not a supported RC1 feature. Hybrid Backup is tentatively planned for version 1.2.

## 6. Release packaging and licensing

The repository contains an MIT license. The RC1 installation archive was reported to lack a standalone LICENSE file; future packages should include the applicable license notice. The README documents the origin of integration-specific game data. This attribution does not establish third-party redistribution permission.

## Reporting issues

Please use the repository's [Issues page](https://github.com/Woto93/A-Place-for-Every-Potion-Archipelago/issues). Include the APFEP version, Archipelago version, operating system, relevant BepInEx version, reproduction steps, expected and actual behavior, and relevant logs or YAML settings. Remove passwords and other private information before posting.

See also the [development roadmap](ROADMAP.md), [architecture](Architecture.md), and [maintainer guide](Maintainer-Guide.md).
