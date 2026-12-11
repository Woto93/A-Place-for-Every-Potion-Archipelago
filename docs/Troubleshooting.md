# Troubleshooting

This guide applies to APFEP 1.0 RC1 (Public Beta). Start with the matching [Linux](Installation-Linux.md) or [Windows](Installation-Windows.md) installation guide. Windows installation has not yet been validated on a real game installation.

## 1. Seed generation

### UnicodeDecodeError or Failed to read weights

Archipelago may attempt to read ZIP archives and APWorld files in `Players` as YAML text. This caused three errors during Open Beta Test Run #1.

Keep the files in their appropriate directories:

```text
Archipelago/
  Players/
    YourSlot.yaml
  custom_worlds/
    a_place_for_every_potion.apworld
```

Move source and installation ZIP archives outside `Players`. Remove duplicate or older APFEP APWorlds from `custom_worlds`. The host needs the matching APWorld and player YAML, not the game plugin, to generate a seed.

### `0 is lower than minimum 1 for option TemplatePotionGoal`

RC1 validates both numeric goal fields, even when one is unused. For a mixing-only goal, use a valid placeholder for `potion_goal`:

```yaml
A Place for Every Potion:
  victory_condition: mixed_potion_count
  potion_goal: 1
  mixed_potion_goal: 1000
  potion_mixing_checks: 'true'
  potion_shelving_checks: 'false'
  section_completion_checks: 'false'
  shelf_completion_checks: 'false'
```

This is a configuration excerpt, not a complete player file. The placeholder does not require shelving a potion to win in Mixed Potion Count mode. Check the actual file in the host's `Players` directory if the error persists.

### License budget or fill failure

Remote-only Potion Licenses require enough eligible foreign locations. A small fixed license size can produce a large number of required items. Consider increasing the fixed size, selecting dynamic mode with a suitable range, or disabling the remote-only restriction if the run permits it. RC1 dynamic mode chooses one effective size within the configured range. None of these adjustments guarantees a successful fill; regenerate and inspect the resulting log. Do not remove required progression items manually.

### Manifest compatibility warning

A reported Archipelago loader emitted `File (version: 9) too new for this handler (version: 7)` and warned that invalid manifests would stop working with Archipelago 0.7.0. This is separate from the player-file errors above. RC1 declares Archipelago 0.6.7 as its minimum; compatibility with newer loaders must be verified separately. Do not edit the manifest version blindly. Report the exact Archipelago version and complete warning.

## 2. Installation and plugin loading

If the plugin fails to build or the in-game connection interface is missing:

- Confirm that the game is installed and that BepInEx is a compatible Unity IL2CPP build, not a Mono build.
- Launch the game once with BepInEx and close it after interop generation. Check for `BepInEx/interop/CodeBase.dll`.
- On Linux/Proton, check the proxy DLL override described in the Linux installation guide.
- Use the extracted RC1 installation package and the correct game directory. Check the installer output and `BepInEx/LogOutput.log` for errors. Windows requires the .NET 8 SDK.
- Keep existing saves and configuration files. Do not delete them as a first troubleshooting step.

## 3. Connection and progress

Verify the server address, port, exact slot name and room password (if required). Confirm that the seed was generated with the matching APWorld. If reconnect is blocked by a session identity mismatch, verify that you are joining the original seed and slot. Do not bypass identity checks or overwrite existing progress to force a connection.

If items or checks appear missing, record the last successful action, the expected item or location, and the actual server response. Preserve logs and local state before restarting. RC1-specific reconnect regression testing remains outstanding; automatic restoration from server backups is not implemented.

## 4. Progressive quality-of-life abilities

| Ability | Default key | Requirements |
| --- | --- | --- |
| Auto Collect | F6 | Enabled progressive option and at least one rank; eligible finished potions and free hands. |
| Auto Shelve | F7 | Native Auto Shelve, additional progressive rank, eligible held potions and available matching unlocked shelf slots. |
| Sprint | Native sprint input | Native Sprint and progressive ranks. |

Check cooldowns, active traps, game focus and whether the cursor is locked for gameplay. Auto Collect does not collect unfinished potions. Auto Shelve leaves ineligible held potions untouched. A progressive sprint rank does not grant the native Sprint ability by itself.

For existing installations, check the BepInEx plugin configuration: `EnableExperimentalQoLAdapters = true` in `[Development]`. Key assignments are in `[QoL.Keybinds]` (`AutoCollect = F6`, `AutoShelve = F7`). Native game control-menu rebinding is not supported by this integration. Preserve custom bindings when updating.

## 5. Universal Tracker

Use the matching APWorld and tracker installation. If counts or reachability appear inconsistent, reconnect or restart the tracker and compare with server-confirmed checks. Do not treat tracker reachability as proof of actual gameplay completion. RC1-specific tracker regression testing remains outstanding.

## 6. Too many checks for a small sync run

RC1 generates 4,160 count locations for each enabled potion-check category, regardless of a smaller victory target. A mixing goal of 1,000 does not automatically remove the remaining 3,160 mixing checks. Additional beaker, skill and milestone checks can increase the total further.

Discuss expected check totals with the host before joining a small multiworld. Disable optional check categories where compatible with the selected goal, and inspect the generated totals. Do not delete locations from an existing seed. Optional goal-based check reduction and matching license scaling are planned for 1.1, not available in RC1. Open Beta Test Run #1 ended early following concerns about check volume; this was not a confirmed technical failure.

## 7. Reporting a bug

Open a GitHub issue with the APFEP version, Archipelago version, operating system, BepInEx version, reproduction steps, expected and actual behavior, and relevant YAML settings. For generation failures include the full generator traceback. For gameplay failures include relevant excerpts from `BepInEx/LogOutput.log` and the session archive under `BepInEx/APFEP-session-logs/` if available. The archive can contain `Events.txt`, `Player.log`, `Player-prev.log` and `LogOutput.log`.

Review logs and YAML before sharing: remove passwords, private room details, personal paths and other sensitive information. Do not upload proprietary game assemblies. Keep original saves and logs privately for recovery and further diagnosis.

See [Architecture](Architecture.md) for implementation details and current limitations.
