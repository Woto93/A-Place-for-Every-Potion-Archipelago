# YAML Options — APFEP 1.0 RC1

This reference documents the 84 options in the RC1 release template (75 game/general options and nine item/location options). It describes RC1, not planned 1.1 features. Generate a fresh template from the installed APWorld when changing versions.

## Usage

Place the player YAML in `Players` and the APWorld in `custom_worlds`. RC1 requires Archipelago 0.6.7 or later as declared in the template; future versions are not guaranteed compatible. Weighted choices use relative weights, not percentages. A single scalar can select a fixed choice; quote toggle choices (`'true'`, `'false'`). Dictionaries such as `starting_skills` are not weighted choices.

```yaml
name: Example
game: A Place for Every Potion
requires:
  version: 0.6.7
A Place for Every Potion:
  victory_condition: mixed_potion_count
  mixed_potion_goal: 1000
  potion_goal: 1
  potion_mixing_checks: 'true'
  potion_shelving_checks: 'false'
```

The unused `potion_goal` must still be at least 1. RC1 does not automatically cap potion checks at the victory goal. The optional goal-based check and license scaling is planned for 1.1.

## Complete option reference

### `progression_balancing`

A system that can move progression earlier, to try and prevent the player from getting stuck and bored early. A lower setting means more getting stuck. A higher setting means less getting stuck.

**Default:** `normal`.
**Range:** 0–99.

### `accessibility`

Set rules for reachability of your items/locations. **Full:** ensure everything can be reached and acquired. **Minimal:** ensure what is needed to reach your goal can be acquired.

**Default:** `full`.
**Choices:** `full`, `minimal`.

### `combined_unlocks`

Enable combined color, section and potion bundle unlock restrictions. When false, shelf_unlock_mode selects the legacy system.

**Default:** `false`.
**Choices:** `false`, `true`.

### `color_unlock`

Enable color unlock restrictions in combined mode.

**Default:** `true`.
**Choices:** `false`, `true`.

### `section_unlock`

Enable section unlock restrictions in combined mode.

**Default:** `true`.
**Choices:** `false`, `true`.

### `victory_condition`

full_lab: correctly shelve all 4,160 potions. potion_count: reach a configured shelving target mixed_potion_count: finish the configured number of potions without necessarily shelving them. Select the personal victory target. Choose full lab, shelved count or mixed count.

**Default:** `full_lab`.
**Choices:** `full_lab`, `potion_count`, `mixed_potion_count`.

### `potion_goal`

Number of correctly shelved potions required for potion_count victory.

**Default:** `500`.
**Range:** 1–4160.

### `mixed_potion_goal`

Number of finished potions required for mixed_potion_count victory. A finished potion contains four essences of the same family. This target does not require placing those potions on shelves.

**Default:** `500`.
**Range:** 1–4160.

### `trap_percentage`

Applies to available filler slots, not to the entire item pool. A value of 0 reserves no filler slots for traps; 100 reserves all eligible filler slots. Enabled trap types determine which traps can appear. Percentage of filler slots reserved for enabled traps.

**Default:** `5`.
**Range:** 0–100.

### `death_link`

Enable receiving and sending DeathLink events. Received events trigger the trap effects.

**Default:** `false`.
**Choices:** `false`, `true`.

### `death_link_duration`

Only relevant when DeathLink is enabled. Sets the duration of timed effects caused by a received DeathLink event; ordinary traps use trap_duration instead. Duration of all timed DeathLink effects, in seconds.

**Default:** `30`.
**Range:** 5–120.

### `trap_duration`

Controls the length of ordinary timed trap effects. Instant effects such as Drop Everything do not become timed effects merely by changing this value. Temporary trap duration in seconds.

**Default:** `20`.
**Range:** 5–120.

### `trap_separator_lock`

Allow the Separator Lock trap in the filler pool.

**Default:** `false`.
**Choices:** `false`, `true`.

### `trap_auto_shelve_lock`

Allow the Auto Shelve Lock trap in the filler pool.

**Default:** `false`.
**Choices:** `false`, `true`.

### `trap_sprint_lock`

Allow the Sprint Lock trap in the filler pool.

**Default:** `false`.
**Choices:** `false`, `true`.

### `trap_jump_lock`

Allow the Jump Lock trap in the filler pool.

**Default:** `false`.
**Choices:** `false`, `true`.

### `trap_drop_everything`

Allow the Drop Everything trap in the filler pool.

**Default:** `false`.
**Choices:** `false`, `true`.

### `potion_bundle_unlock`

In combined unlock mode, require potion bundle unlock items in addition to any enabled color and section restrictions. Disable to remove the bundle layer.

**Default:** `true`.
**Choices:** `false`, `true`.

### `filler_message`

Enable Hot Air filler messages.

**Default:** `true`.
**Choices:** `false`, `true`.

### `mysterious_notes`

Enable Mysterious Note hint filler.

**Default:** `false`.
**Choices:** `false`, `true`.

### `mysterious_note_percentage`

Percentage of eligible filler allocated to Mysterious Notes when mysterious_notes is enabled. Notes provide hints rather than progression unlocks.

**Default:** `2`.
**Range:** 0–100.

### `mysterious_notes_own_weight`

Relative weight for hints about your own items.

**Default:** `50`.
**Range:** 0–100.

### `mysterious_notes_other_weight`

Relative selection weight for hints about other players rather than your own world. This is a relative weight, not a guaranteed percentage of notes. Depends on the enabled note hint filters.

**Default:** `50`.
**Range:** 0–100.

### `mysterious_notes_local`

Allow local Mysterious Note hints.

**Default:** `true`.
**Choices:** `false`, `true`.

### `mysterious_notes_remote`

Allow remote Mysterious Note hints.

**Default:** `true`.
**Choices:** `false`, `true`.

### `mysterious_notes_prioritize_skills`

Prioritize skill items in Mysterious Note hints.

**Default:** `true`.
**Choices:** `false`, `true`.

### `potion_milestone_mode`

scaled uses predefined milestone thresholds custom uses potion_milestone_interval. Milestones award checks for total progress, rather than for a specific bottle. Global potion milestones; mixed for Mixed Potion Count, shelved otherwise.

**Default:** `scaled`.
**Choices:** `scaled`, `custom`.

### `potion_milestone_interval`

For example, 25 creates milestones at 25, 50, 75 and so on. Smaller intervals create more locations. Only used in custom milestone mode. Custom milestone spacing; ignored in scaled mode.

**Default:** `25`.
**Range:** 1–100.

### `section_completion_checks`

There are 52 sections in the full lab. Each section must contain all 80 correctly shelved potions for its completion check. Requires shelving sanity. One check for each section of 80 correctly shelved potions.

**Default:** `true`.
**Choices:** `false`, `true`.

### `shelf_completion_checks`

There are 13 color shelves, each containing four sections. Completing all 320 positions of a shelf awards its check. Requires shelving sanity. One check for each color shelf of 320 correctly shelved potions.

**Default:** `true`.
**Choices:** `false`, `true`.

### `potion_mixing_checks`

Awards a location check when an individual potion is finished. This is separate from placing the finished potion on its correct shelf. Mixed Potion Count requires mixing sanity. Mixing Sanity adds 4,160 location checks and can increase seed generation time.

**Default:** `false`.
**Choices:** `false`, `true`.

### `potion_shelving_checks`

Enable individual shelving count checks. Victory rules may adjust this setting.

**Default:** `true`.
**Choices:** `false`, `true`.

### `potion_bundle_size`

Controls the number of potions grouped into one unlock bundle in combined mode. Larger bundles generally require fewer unlock items. Use 0 for custom random bundle sizes. Fixed size, or 0 for custom seed-dependent random sizes.

**Default:** `20`.
**Range:** 0–50.

### `potion_bundle_colors`

Limits how many distinct potion label families may appear in a bundle. 1 restricts a bundle to one family; 13 allows every family. Use 0 to draw a limit from the configured random bounds. Maximum distinct label families, or 0 for custom random limits.

**Default:** `13`.
**Range:** 0–13.

### `potion_bundle_random_min`

Minimum random potion bundle size when potion_bundle_size is 0.

**Default:** `1`.
**Range:** 1–50.

### `potion_bundle_random_max`

Maximum random potion bundle size when potion_bundle_size is 0.

**Default:** `50`.
**Range:** 1–50.

### `beaker_bundle_random_min`

Lower bound for randomly sized beaker unlock bundles. Used when beaker_bundle_size is 0. Keep this at or below beaker_bundle_random_max.

**Default:** `1`.
**Range:** 1–50.

### `beaker_bundle_random_max`

Upper bound for randomly sized beaker unlock bundles. Used when beaker_bundle_size is 0. Keep this at or above beaker_bundle_random_min.

**Default:** `50`.
**Range:** 1–50.

### `potion_bundle_colors_random_min`

Lower bound for the randomly selected maximum number of families per potion bundle. Used when potion_bundle_colors is 0.

**Default:** `1`.
**Range:** 1–13.

### `potion_bundle_colors_random_max`

Upper bound for the randomly selected family limit. Used when potion_bundle_colors is 0. Keep it at or above the corresponding minimum.

**Default:** `13`.
**Range:** 1–13.

### `potion_bundle_randomization`

Choose random potion bundle sizes per seed or per bundle.

**Default:** `per_seed`.
**Choices:** `per_seed`, `per_bundle`.

### `beaker_bundle_randomization`

per_seed draws one random bundle size for the seed; per_bundle draws separately for each beaker bundle. Relevant only for random beaker bundle sizes. Draw custom random values once per seed or separately for each bundle.

**Default:** `per_seed`.
**Choices:** `per_seed`, `per_bundle`.

### `starting_bundles`

Number of potion bundles unlocked at the start in combined mode. The effective count cannot exceed the number of generated bundles. Other enabled unlock restrictions still apply.

**Default:** `1`.
**Range:** 1–4160.

### `hide_finished_potions`

Visual cleanup for Mixed Potion Count when shelving checks are disabled. Safely resting finished potions can be hidden; this is not an additional check or a shelving action. Hide safely resting finished potions in Mixed Potion Count without shelving checks.

**Default:** `false`.
**Choices:** `false`, `true`.

### `hide_unshelvable_potions`

Reduces visual clutter from loose potions whose contents cannot match an available family. Does not grant ownership or unlock a shelf. Empty unlocked vessels remain visible under this filter. Hide unlocked loose nonempty potions with no essence matching an available family. Empty unlocked vessels are not filtered; beaker ownership is independent.

**Default:** `true`.
**Choices:** `false`, `true`.

### `shelf_unlock_mode`

Legacy unlock selection when combined_unlocks is false. all opens all families; color unlocks whole families; section unlocks sections; potion unlocks packs of individual potion positions. All families available initially, or unlock families with items.

**Default:** `all`.
**Choices:** `all`, `color`, `section`, `potion`.

### `potion_pack_size`

Only relevant to legacy potion unlock mode. Each unlock covers a pack of the selected size. Smaller packs provide finer-grained progression. Number of bottles per unlock in potion mode.

**Default:** `twenty`.
**Choices:** `one`, `five`, `ten`, `twenty`, `forty`.

### `starting_shelves`

Number of color families initially unlocked when color restrictions apply. Each family contains 320 potion positions. Other enabled unlock layers may still restrict access. Number of initially available families in color mode.

**Default:** `1`.
**Range:** 1–13.

### `starting_sections`

Number of initially unlocked sections when section restrictions apply. Each section contains 80 potion positions. Other enabled unlock layers may still restrict access. Number of initially available sections in section mode.

**Default:** `1`.
**Range:** 1–52.

### `starting_shelf`

Selects the first family in the starting unlock order. Choose a named family for a preferred start, or random to let the generator choose. Does not by itself enable shelf restrictions. First family; red remains a legacy alias for Vitality.

**Default:** `vitality`.
**Choices:** `vitality`, `random`, `arcana`, `vigor`, `might`, `swiftness`, `remedy`, `sorcery`, `charms`, `wards`, `fortune`, `veils`, `venoms`, `curses`.

### `start_mode`

new_game starts with native new-game progression. new_game_plus starts with all native skills and no skill checks. new_game_plus_fresh allows a fresh progression setup with optional starting_skills. Native starting mode. New Game Plus has all skills and no skill checks.

**Default:** `new_game_plus_fresh`.
**Choices:** `new_game`, `new_game_plus`, `new_game_plus_fresh`.

### `starting_skills`

Dictionary of requested starting skills. Default: `{}`. The template documents the following entries:

```yaml
starting_skills:
  step_back: false          # Step Back ability.
  sprint: false             # Native Sprint ability.
  cohort_sight: false       # Cohort Sight ability.
  shelf_pour: false         # Shelf Pour ability.
  auto_shelve: false        # Native Auto Shelve ability.
  extra_hand: 0             # 0 to extra_hand_max_level (4-12); hand capacity.
  greater_vat: 0            # 0 to greater_vat_max_level (4-12); vat capacity.
  apron: 0                  # 0 to apron_max_level (4-12); apron capacity.
  big_jump: 0               # 0-2; Big Jump upgrades.
  kinship_sight: 0          # 0-4; Kinship Sight upgrades.
  separator_holder: 0       # 0-4; separator holder upgrades.
  separator_loop: 0         # 0 to separator_loop_max_level (6-12); loop capacity.
  separator_vat_link: 0     # 0-2; separator vat link upgrades.
  progressive_auto_collect: 0  # 0-3; F6 collects finished loose potions globally.
  progressive_auto_shelve: 0   # 0-5; F7 shelves eligible held finished potions globally.
  progressive_sprint: 0       # 0-5; +10/20/30/40/50% native sprint speed.
```

Prerequisites are granted automatically according to the template. Separator Holder rank 4 and Separator Loop rank 1 are automatically granted. Optional progressive upgrades require their corresponding top-level option. F6 Collect cooldowns: 30/15/5 seconds; F7 Shelve: 60/45/30/15/5 seconds; Sprint: +10/20/30/40/50% of native sprint speed.

### `progressive_sprint`

Adds five optional Sprint upgrades, each adding 10% of native sprint speed. Walking is unchanged.

**Default:** `false`.
**Choices:** `false`, `true`.

### `progressive_auto_collect`

Adds three optional Auto Collect upgrades. F6 collects finished loose potions globally. Cooldowns: 30, 15, 5 seconds.

**Default:** `false`.
**Choices:** `false`, `true`.

### `progressive_auto_shelve`

Adds five optional Auto Shelve upgrades. F7 shelves eligible held finished potions globally. Cooldowns: 60, 45, 30, 15, 5 seconds. Requires native Auto Shelve.

**Default:** `false`.
**Choices:** `false`, `true`.

### `potion_license`

Enables a separate limit on the number of completed potions. Receiving progressive license items increases the permitted total. Unlocking a shelf does not itself increase this limit. Limit completed potions by progressive licenses.

**Default:** `true`.
**Choices:** `false`, `true`.

### `starting_potion_limit`

Initial number of potions permitted before receiving additional licenses. Only relevant when potion_license is enabled. Lower values make early progression more restrictive.

**Default:** `50`.
**Range:** 1–4160.

### `potion_license_mode`

fixed uses potion_license_size for license progression. dynamic enables the dynamic license sizing system with configured minimum and maximum sizes. Only relevant when licenses are enabled.

**Default:** `fixed`.
**Choices:** `fixed`, `dynamic`.

### `potion_license_min_size`

Minimum configured size for dynamic potion licenses. Keep it at or below potion_license_max_size. Not the starting potion limit.

**Default:** `2`.
**Range:** 2–5.

### `potion_license_max_size`

Maximum configured size for dynamic potion licenses. Keep it at or above potion_license_min_size. Not the total number of licenses.

**Default:** `5`.
**Range:** 2–5.

### `potion_license_size`

Number of additional completed potions permitted per fixed-size license. For example, a starting limit of 50 and a size of 10 permit 60 after one license. Only relevant when licenses are enabled. Larger licenses make BK Mode less restrictive and can reduce seed generation time.

**Default:** `10`.
**Range:** 1–4160.

### `potion_license_remote_only`

In multiplayer, restrict this player's license items to other players' worlds. This encourages cross-world progression; it does not make all other items remote. Place licenses outside this player's world in multiplayer.

**Default:** `true`.
**Choices:** `false`, `true`.

### `skill_purchase_lock`

When enabled, skill progression is controlled through Archipelago checks and items instead of spending native skill points manually. Replace spendable skill points with individual checks and disable manual purchases.

**Default:** `true`.
**Choices:** `false`, `true`.

### `beaker_start_mode`

locked starts with locked beakers; empty_only and filled_only grant ownership based on original contents; limited_empty grants a configured number of empty beakers; vanilla disables the beaker unlock and check system. Initial beaker ownership based on original contents. Vanilla disables beaker checks and unlocks.

**Default:** `locked`.
**Choices:** `locked`, `empty_only`, `filled_only`, `vanilla`, `limited_empty`.

### `starting_beakers`

Only used in limited_empty mode. Controls initial ownership of empty beakers, not the number of potion bottles or the hand capacity. Number of initially owned empty beakers in limited_empty mode.

**Default:** `20`.
**Range:** 1–218.

### `beaker_bundle_size`

Number of beakers grouped per unlock bundle. Use 0 for random sizes within the configured beaker bounds. Larger bundles generally mean fewer unlock items. Beakers per bundle, 1-50, or random using configured bounds.

**Default:** `10`.
**Range:** 0–50.

### `beaker_checks`

Adds a location check for stowing each unlocked beaker. Beaker ownership alone is not the stowing check. Ignored in vanilla beaker mode. Award one check for stowing each unlocked beaker; ignored in vanilla mode.

**Default:** `false`.
**Choices:** `false`, `true`.

### `beaker_local_only`

Restricts items placed at this player's beaker locations to items belonging to this player. Does not force every beaker unlock item to be local. Only items for the owner may be placed at beaker locations.

**Default:** `false`.
**Choices:** `false`, `true`.

### `potion_shelved_local_percentage`

Restricts an evenly distributed share of count-based shelving locations to items for their owner. 0 imposes no restriction; 100 makes all such locations local. Other location types are unaffected by this setting. Percentage of count-based shelving checks restricted to the owner, evenly spaced.

**Default:** `0`.
**Range:** 0–100.

### `extra_hand_max_level`

Controls the maximum obtainable Extra Hand rank, not the starting rank. Ranks above the native maximum of 4 extend the hand capacity system. Experimental maximum rank for Extra Hand.

**Default:** `4`.
**Range:** 4–12.

### `greater_vat_max_level`

Controls the maximum obtainable Greater Vat rank. Ranks above 4 extend the native vat capacity progression; this does not change starting skills. Experimental maximum rank for Greater Vat.

**Default:** `4`.
**Range:** 4–12.

### `apron_max_level`

Controls the maximum obtainable Apron rank. Ranks above 4 extend apron storage progression; this does not change starting skills.

**Default:** `4`.
**Range:** 4–12.

### `separator_loop_max_level`

Controls the maximum obtainable Separator Loop rank. 6 is the native maximum; higher ranks extend the loop progression up to rank 12.

**Default:** `6`.
**Range:** 6–12.

### `separator_loop_max_capacity`

Target extended loop capacity at rank 12. This is a capacity setting, not a starting rank or a direct grant of separator upgrades. Maximum extended separator capacity at rank 12; native ranks remain unchanged.

**Default:** `100`.
**Range:** 100–500.

### `extended_grant_test`

Development-only option for testing extended hand and vat ranks without normal item progression. Leave false for regular seeds. Precollect all configured hand and vat ranks for disposable testing.

**Default:** `false`.
**Choices:** `false`, `true`.

### `local_items`

Forces these items to be in their native world.

**Default:** `[]`.

### `non_local_items`

Forces these items to be outside their native world.

**Default:** `[]`.

### `start_inventory`

Start with the specified amount of these items. Example: "Bomb: 1"

**Default:** `{}`.

### `start_hints`

Start with these item's locations prefilled into the ``!hint`` command.

**Default:** `[]`.

### `start_location_hints`

Start with these locations and their item prefilled into the ``!hint`` command.

**Default:** `[]`.

### `exclude_locations`

Prevent these locations from having an important item.

**Default:** `[]`.

### `priority_locations`

Prevent these locations from having an unimportant item.

**Default:** `[]`.

### `item_links`

Share part of your item pool with other players.

**Default:** `[]`.

### `plando_items`

Generic items plando.

**Default:** `[]`.
