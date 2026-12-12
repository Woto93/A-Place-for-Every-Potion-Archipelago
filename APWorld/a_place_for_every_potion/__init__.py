from .qol import QOL, pool as qol_pool, starting as qol_starting
from .local_checks import owner_only
from .count_locations import MIXED, SHELVED, active as count_active, goal as count_goal, normalize as normalize_sanity
from BaseClasses import Item, ItemClassification, Location, Region
from worlds.AutoWorld import World
from Options import PerGameCommonOptions, Toggle, Range, DefaultOnToggle, Choice, OptionDict
from dataclasses import dataclass
import json, pkgutil
from .tracker_sync import export, restore
from .filler import distribute
from .traps import TRAPS, trap_pool
D = json.loads(pkgutil.get_data(__name__, "data.json"))
SKILL_POINTS = {f"Skill Point {i:02d}": 150000000+i for i in range(1,64)}
FAMILIES = ["Vitality", "Arcana", "Vigor", "Might", "Swiftness", "Remedy", "Sorcery", "Charms", "Wards", "Fortune", "Veils", "Venoms", "Curses"]
COLORS = {f"Unlock {f}": 120001001+i for i,f in enumerate(FAMILIES)}
SECTIONS = {f"Unlock {f} Section {j+1}": 120001101+i*4+j for i,f in enumerate(FAMILIES) for j in range(4)}
SIZES = (1, 5, 10, 20, 40)
PACKS = {f"Unlock {f} Section {j+1} Pack {k+1} ({size})": 120010000+t*5000+(i*4+j)*80+k*size for t,size in enumerate(SIZES) for i,f in enumerate(FAMILIES) for j in range(4) for k in range(80//size)}
BUNDLES = {f"Potion Bundle {i+1:04d}": 120040000+i for i in range(4160)}
BEAKER_BUNDLES = {f"Beaker Bundle {i+1:04d}": 120050000+i for i in range(544)}
SECTION_COMPLETIONS = {f"{f} - Section {j+1} - Completed": 160000001+i*4+j for i,f in enumerate(FAMILIES) for j in range(4)}
SHELF_COMPLETIONS = {f"{f} - Shelf Completed": 160000101+i for i,f in enumerate(FAMILIES)}
MILESTONES = {f"Potions Shelved - {n}": 161000000+n for n in range(1,4161)}
MIXED_MILESTONES = {f"Potions Mixed - {n}": 162000000+n for n in range(1,4161)}
def milestone_thresholds(mode, interval):
    if mode == 0:
        return list(range(25,501,25)) + list(range(550,2001,50)) + list(range(2100,4161,100))
    if not 1 <= interval <= 100:
        raise ValueError("Invalid milestone interval")
    return list(range(interval,4161,interval))
class PotionMilestoneMode(Choice):
    """Global potion milestones; mixed for Mixed Potion Count, shelved otherwise."""
    option_scaled = 0
    option_custom = 1
    default = 0
class PotionMilestoneInterval(Range):
    """Custom milestone spacing; ignored in scaled mode."""
    range_start = 1
    range_end = 100
    default = 25
class SectionCompletionChecks(DefaultOnToggle):
    """One check for each section of 80 correctly shelved potions."""
class ShelfCompletionChecks(DefaultOnToggle):
    """One check for each color shelf of 320 correctly shelved potions."""
class BeakerStartMode(Choice):
    """Initial beaker ownership based on original contents. Vanilla disables beaker checks and unlocks."""
    option_locked = 0
    option_empty_only = 1
    option_filled_only = 2
    option_vanilla = 3
    option_limited_empty = 4
    default = 0
class StartingBeakers(Range):
    """Number of initially owned empty beakers in limited_empty mode."""
    range_start = 1
    range_end = 218
    default = 20
class BundleSize(Range):
    """Fixed size, or 0 for custom seed-dependent random sizes."""
    range_start = 0
    range_end = 50
    default = 20
class BeakerBundleSize(BundleSize):
    """Beakers per bundle, 1-50, or random using configured bounds."""
    default = 10
    @classmethod
    def from_text(cls, text):
        return cls(0) if text.lower() == "random" else super().from_text(text)
class BundleColors(BundleSize):
    """Maximum distinct label families, or 0 for custom random limits."""
    range_end = 13
    default = 13
class SizeMin(BundleSize):
    range_start = 1
    default = 1
class SizeMax(SizeMin):
    default = 50
class ColorMin(BundleColors):
    range_start = 1
    default = 1
class ColorMax(ColorMin):
    default = 13
class BundleRandomization(Choice):
    """Draw custom random values once per seed or separately for each bundle."""
    option_per_seed = 0
    option_per_bundle = 1
    default = 0
class StartingBundles(Range):
    range_start = 1
    range_end = 4160
    default = 1
class PackSize(Choice):
    """Number of bottles per unlock in potion mode."""
    option_one = 0
    option_five = 1
    option_ten = 2
    option_twenty = 3
    option_forty = 4
    default = 3
class EarlyTest(Toggle):
    """Disposable test only: place unlocks on every initially available potion, up to the number of remaining packs."""
class StartingSections(Range):
    """Number of initially available sections in section mode."""
    range_start = 1
    range_end = 52
    default = 1
class ShelfUnlockMode(Choice):
    """All families available initially, or unlock families with items."""
    option_all = 0
    option_color = 1
    option_section = 2
    option_potion = 3
    default = 0
class StartingShelves(Range):
    """Number of initially available families in color mode."""
    range_start = 1
    range_end = 13
    default = 1
class StartingShelf(Choice):
    """First family; red remains a legacy alias for Vitality."""
    option_vitality = 0
    alias_red = 0
    option_random = 1
    option_arcana = 2
    option_vigor = 3
    option_might = 4
    option_swiftness = 5
    option_remedy = 6
    option_sorcery = 7
    option_charms = 8
    option_wards = 9
    option_fortune = 10
    option_veils = 11
    option_venoms = 12
    option_curses = 13
    default = 0
class StartMode(Choice):
    """Native starting mode. New Game Plus has all skills and no skill checks."""
    display_name = "Start Mode"
    option_new_game = 0
    option_new_game_plus = 1
    option_new_game_plus_fresh = 2
    default = 2
class SkillPurchaseLock(DefaultOnToggle):
    """Replace spendable skill points with individual checks and disable manual purchases."""
    display_name = "Skill Purchase Lock"
class BeakerChecks(Toggle):
    """Award one check for stowing each unlocked beaker; ignored in vanilla mode."""
    display_name = "Beaker Checks"
class BeakerLocalOnly(Toggle):
    """Only items for the owner may be placed at beaker locations."""

class PotionShelvedLocalPercentage(Range):
    """Percentage of count-based shelving checks restricted to the owner, evenly spaced."""
    range_start = 0
    range_end = 100
    default = 0

class ExtraHandMax(Range):
    """Experimental maximum rank for Extra Hand."""
    display_name = "Extra Hand Max Level"
    range_start = 4
    range_end = 12
    default = 4
class GreaterVatMax(ExtraHandMax):
    """Experimental maximum rank for Greater Vat."""
    display_name = "Greater Vat Max Level"
class ApronMax(ExtraHandMax):
    display_name = "Apron Max Level"
class LoopMax(ExtraHandMax):
    display_name = "Separator Loop Max Level"
    range_start = 6
    default = 6
class LoopCapacity(Range):
    """Maximum extended separator capacity at rank 12; native ranks remain unchanged."""
    range_start = 100
    range_end = 500
    default = 100
class GrantTest(Toggle):
    """Precollect all configured hand and vat ranks for disposable testing."""
    display_name = "Extended Grant Test"
class HideFinishedPotions(Toggle):
    """Hide safely resting finished potions in Mixed Potion Count without shelving checks."""

class HideUnshelvablePotions(DefaultOnToggle):
    """Hide unlocked loose nonempty potions with no essence matching an available family. Empty unlocked vessels are not filtered; beaker ownership is independent."""


class TrapPercentage(Range):
    """Percentage of filler slots reserved for enabled traps."""
    range_start = 0
    range_end = 100
    default = 5
class NotePercentage(Range):
    range_start = 0
    range_end = 100
    default = 2
class NoteOwnWeight(NotePercentage):
    default = 50
class TrapDuration(Range):
    """Temporary trap duration in seconds."""
    range_start = 5
    range_end = 120
    default = 20

class DeathLinkDuration(Range):
    """Duration of all timed DeathLink effects, in seconds."""
    range_start = 5
    range_end = 120
    default = 30

class VictoryCondition(Choice):
    """Select the personal victory target. Choose full lab, shelved count or mixed count."""
    option_full_lab = 0
    option_potion_count = 3
    option_mixed_potion_count = 4
    default = 0
class PotionGoal(Range):
    range_start = 1
    range_end = 4160
    default = 500

class PotionMixingChecks(Toggle):
    """Mixing Sanity adds 4,160 location checks and can increase seed generation time."""

class PotionCheckScalingMode(Choice):
    """Select percentage or fixed count per enabled potion check category."""
    option_percentage = 0
    option_fixed = 1
    default = 0

class PotionCheckPercentage(Range):
    """Percentage of potion checks, used only in percentage mode."""
    range_start = 1
    range_end = 100
    default = 100

class PotionCheckCount(Range):
    """Number of potion checks per enabled category, used only in fixed mode."""
    range_start = 1
    range_end = 4160
    default = 500

class PotionLicense(DefaultOnToggle):
    """Limit completed potions by progressive licenses."""
class StartingPotionLimit(Range):
    range_start=1
    range_end=4160
    default=50
class PotionLicenseSize(Range):
    """Larger licenses make BK Mode less restrictive and can reduce seed generation time."""
    range_start=1
    range_end=4160
    default=10
class PotionLicenseMode(Choice):
    option_fixed = 0
    option_dynamic = 1
    default = 0
class PotionLicenseMinSize(Range):
    range_start = 2
    range_end = 5
    default = 2
class PotionLicenseMaxSize(PotionLicenseMinSize):
    default = 5
class PotionLicenseRemoteOnly(DefaultOnToggle):
    """Place licenses outside this player's world in multiplayer."""

class StartingSkills(OptionDict):
    """Starting ranks for New Game Plus Fresh; prerequisites are included."""
    default = {}

class TemplateProgressiveAutoShelve(Toggle):
    'Adds five optional Auto Shelve upgrades. F7 shelves eligible held finished potions globally. Cooldowns: 60, 45, 30, 15, 5 seconds. Requires native Auto Shelve.'

class TemplateProgressiveAutoCollect(Toggle):
    'Adds three optional Auto Collect upgrades. F6 collects finished loose potions globally. Cooldowns: 30, 15, 5 seconds.'

class TemplateProgressiveSprint(Toggle):
    'Adds five optional Sprint upgrades, each adding 10% of native sprint speed. Walking is unchanged.'

class TemplateVictoryCondition(VictoryCondition):
    'full_lab: correctly shelve all 4,160 potions.\npotion_count: reach a configured shelving target\nmixed_potion_count: finish the configured number of potions without necessarily shelving them.\nSelect the personal victory target. Choose full lab, shelved count or mixed count.'

class TemplatePotionGoal(PotionGoal):
    'Number of correctly shelved potions required for potion_count victory.'

class TemplateMixedPotionGoal(PotionGoal):
    'Number of finished potions required for mixed_potion_count victory. A finished potion contains\nfour essences of the same family. This target does not require placing those potions on\nshelves.'

class TemplateTrapPercentage(TrapPercentage):
    'Applies to available filler slots, not to the entire item pool. A value of 0 reserves no\nfiller slots for traps; 100 reserves all eligible filler slots. Enabled trap types determine\nwhich traps can appear.\nPercentage of filler slots reserved for enabled traps.'

class TemplateDeathLink(Toggle):
    'Enable receiving and sending DeathLink events. Received events trigger the trap effects.'

class TemplateDeathLinkDuration(DeathLinkDuration):
    'Only relevant when DeathLink is enabled. Sets the duration of timed effects caused by a\nreceived DeathLink event; ordinary traps use trap_duration instead.\nDuration of all timed DeathLink effects, in seconds.'

class TemplateTrapDuration(TrapDuration):
    'Controls the length of ordinary timed trap effects. Instant effects such as Drop Everything do\nnot become timed effects merely by changing this value.\nTemporary trap duration in seconds.'

class TemplateTrapDropEverything(Toggle):
    'Allow the Drop Everything trap in the filler pool.'

class TemplateTrapJumpLock(Toggle):
    'Allow the Jump Lock trap in the filler pool.'

class TemplateTrapSprintLock(Toggle):
    'Allow the Sprint Lock trap in the filler pool.'

class TemplateTrapAutoShelveLock(Toggle):
    'Allow the Auto Shelve Lock trap in the filler pool.'

class TemplateTrapSeparatorLock(Toggle):
    'Allow the Separator Lock trap in the filler pool.'

class TemplateFillerMessage(DefaultOnToggle):
    'Enable Hot Air filler messages.'

class TemplateMysteriousNotes(Toggle):
    'Enable Mysterious Note hint filler.'

class TemplateMysteriousNotePercentage(NotePercentage):
    'Percentage of eligible filler allocated to Mysterious Notes when mysterious_notes is enabled. Notes provide hints rather than progression unlocks.'

class TemplateMysteriousNotesOwnWeight(NoteOwnWeight):
    'Relative weight for hints about your own items.'

class TemplateMysteriousNotesOtherWeight(NoteOwnWeight):
    'Relative selection weight for hints about other players rather than your own world. This is a\nrelative weight, not a guaranteed percentage of notes. Depends on the enabled note hint\nfilters.'

class TemplateMysteriousNotesLocal(DefaultOnToggle):
    'Allow local Mysterious Note hints.'

class TemplateMysteriousNotesRemote(DefaultOnToggle):
    'Allow remote Mysterious Note hints.'

class TemplateMysteriousNotesPrioritizeSkills(DefaultOnToggle):
    'Prioritize skill items in Mysterious Note hints.'

class TemplatePotionMilestoneMode(PotionMilestoneMode):
    'scaled uses predefined milestone thresholds\ncustom uses potion_milestone_interval.\nMilestones award checks for total progress, rather than for a specific bottle.\nGlobal potion milestones; mixed for Mixed Potion Count, shelved otherwise.'

class TemplatePotionMilestoneInterval(PotionMilestoneInterval):
    'For example, 25 creates milestones at 25, 50, 75 and so on. Smaller intervals create more\nlocations. Only used in custom milestone mode.\nCustom milestone spacing; ignored in scaled mode.'

class TemplateSectionCompletionChecks(SectionCompletionChecks):
    'There are 52 sections in the full lab. Each section must contain all 80 correctly shelved\npotions for its completion check. Requires shelving sanity.\nOne check for each section of 80 correctly shelved potions.'

class TemplateShelfCompletionChecks(ShelfCompletionChecks):
    'There are 13 color shelves, each containing four sections. Completing all 320 positions of a\nshelf awards its check. Requires shelving sanity.\nOne check for each color shelf of 320 correctly shelved potions.'

class TemplatePotionMixingChecks(PotionMixingChecks):
    'Awards a location check when an individual potion is finished. This is separate from placing\nthe finished potion on its correct shelf. Mixed Potion Count requires mixing sanity.\nMixing Sanity adds 4,160 location checks and can increase seed generation time.'

class TemplatePotionShelvingChecks(DefaultOnToggle):
    'Enable individual shelving count checks. Victory rules may adjust this setting.'

class TemplateCombinedUnlocks(Toggle):
    'Enable combined color, section and potion bundle unlock restrictions. When false, shelf_unlock_mode selects the legacy system.'

class TemplateColorUnlock(DefaultOnToggle):
    'Enable color unlock restrictions in combined mode.'

class TemplateSectionUnlock(DefaultOnToggle):
    'Enable section unlock restrictions in combined mode.'

class TemplatePotionBundleUnlock(DefaultOnToggle):
    'In combined unlock mode, require potion bundle unlock items in addition to any enabled color\nand section restrictions. Disable to remove the bundle layer.'

class TemplatePotionBundleSize(BundleSize):
    'Controls the number of potions grouped into one unlock bundle in combined mode. Larger bundles\ngenerally require fewer unlock items. Use 0 for custom random bundle sizes.\nFixed size, or 0 for custom seed-dependent random sizes.'

class TemplatePotionBundleColors(BundleColors):
    'Limits how many distinct potion label families may appear in a bundle. 1 restricts a bundle to\none family; 13 allows every family. Use 0 to draw a limit from the configured random bounds.\nMaximum distinct label families, or 0 for custom random limits.'

class TemplatePotionBundleRandomMin(SizeMin):
    'Minimum random potion bundle size when potion_bundle_size is 0.'

class TemplatePotionBundleRandomMax(SizeMax):
    'Maximum random potion bundle size when potion_bundle_size is 0.'

class TemplatePotionBundleColorsRandomMin(ColorMin):
    'Lower bound for the randomly selected maximum number of families per potion bundle. Used when\npotion_bundle_colors is 0.'

class TemplatePotionBundleColorsRandomMax(ColorMax):
    'Upper bound for the randomly selected family limit. Used when potion_bundle_colors is 0. Keep\nit at or above the corresponding minimum.'

class TemplatePotionBundleRandomization(BundleRandomization):
    'Choose random potion bundle sizes per seed or per bundle.'

class TemplateStartingBundles(StartingBundles):
    'Number of potion bundles unlocked at the start in combined mode. The effective count cannot\nexceed the number of generated bundles. Other enabled unlock restrictions still apply.'

class TemplateHideFinishedPotions(HideFinishedPotions):
    'Visual cleanup for Mixed Potion Count when shelving checks are disabled. Safely resting\nfinished potions can be hidden; this is not an additional check or a shelving action.\nHide safely resting finished potions in Mixed Potion Count without shelving checks.'

class TemplateHideUnshelvablePotions(HideUnshelvablePotions):
    'Reduces visual clutter from loose potions whose contents cannot match an available family.\nDoes not grant ownership or unlock a shelf. Empty unlocked vessels remain visible under this\nfilter.\nHide unlocked loose nonempty potions with no essence matching an available family. Empty unlocked vessels are not filtered; beaker ownership is independent.'

class TemplateShelfUnlockMode(ShelfUnlockMode):
    'Legacy unlock selection when combined_unlocks is false. all opens all families; color unlocks\nwhole families; section unlocks sections; potion unlocks packs of individual potion positions.\nAll families available initially, or unlock families with items.'

class TemplatePotionPackSize(PackSize):
    'Only relevant to legacy potion unlock mode. Each unlock covers a pack of the selected size.\nSmaller packs provide finer-grained progression.\nNumber of bottles per unlock in potion mode.'

class TemplateStartingShelves(StartingShelves):
    'Number of color families initially unlocked when color restrictions apply. Each family\ncontains 320 potion positions. Other enabled unlock layers may still restrict access.\nNumber of initially available families in color mode.'

class TemplateStartingSections(StartingSections):
    'Number of initially unlocked sections when section restrictions apply. Each section contains\n80 potion positions. Other enabled unlock layers may still restrict access.\nNumber of initially available sections in section mode.'

class TemplateStartingShelf(StartingShelf):
    'Selects the first family in the starting unlock order. Choose a named family for a preferred\nstart, or random to let the generator choose. Does not by itself enable shelf restrictions.\nFirst family; red remains a legacy alias for Vitality.'

class TemplateStartMode(StartMode):
    'new_game starts with native new-game progression.\nnew_game_plus starts with all native skills and no skill checks.\nnew_game_plus_fresh allows a fresh progression setup with optional starting_skills.\nNative starting mode. New Game Plus has all skills and no skill checks.'

class TemplateStartingSkills(StartingSkills):
    'Starting skills for new_game_plus_fresh. This is a dictionary, not a weighted choice.\nLeave {} for no explicitly requested starting skills. To customize, remove the {}\nline and uncomment the desired entries below. Prerequisites are granted automatically.\nBoolean skills use true or false; progressive skills use integer ranks (not weights).\n\nNative single-rank skills:\nstep_back: false          # Step Back ability.\nsprint: false             # Native Sprint ability.\ncohort_sight: false       # Cohort Sight ability.\nshelf_pour: false         # Shelf Pour ability.\nauto_shelve: false        # Native Auto Shelve ability.\n\nNative progressive skills (0 = no explicitly requested ranks):\nextra_hand: 0             # 0 to extra_hand_max_level (4-12); hand capacity.\ngreater_vat: 0            # 0 to greater_vat_max_level (4-12); vat capacity.\napron: 0                  # 0 to apron_max_level (4-12); apron capacity.\nbig_jump: 0               # 0-2; Big Jump upgrades.\nkinship_sight: 0          # 0-4; Kinship Sight upgrades.\nseparator_holder: 0       # 0-4; separator holder upgrades.\nseparator_loop: 0         # 0 to separator_loop_max_level (6-12); loop capacity.\nseparator_vat_link: 0     # 0-2; separator vat link upgrades.\nSeparator Holder rank 4 and Separator Loop rank 1 are granted automatically.\n\nOptional progressive quality-of-life upgrades:\nThe corresponding top-level option must be enabled for a nonzero starting rank.\nThese ranks count additional upgrades, not the native prerequisite skill.\nprogressive_auto_collect: 0  # 0-3; F6 collects finished loose potions globally.\n  Rank 1: 30s; rank 2: 15s; rank 3: 5s cooldown.\nprogressive_auto_shelve: 0   # 0-5; F7 shelves eligible held finished potions globally.\n  Rank 1: 60s; rank 2: 45s; rank 3: 30s; rank 4: 15s; rank 5: 5s cooldown.\n  Native Auto Shelve is automatically granted for nonzero ranks.\nprogressive_sprint: 0       # 0-5; +10/20/30/40/50% native sprint speed.\n  Native Sprint is automatically granted for nonzero ranks; walking is unchanged.'

class TemplatePotionLicense(PotionLicense):
    'Enables a separate limit on the number of completed potions. Receiving progressive license\nitems increases the permitted total. Unlocking a shelf does not itself increase this limit.\nLimit completed potions by progressive licenses.'

class TemplateStartingPotionLimit(StartingPotionLimit):
    'Initial number of potions permitted before receiving additional licenses. Only relevant when\npotion_license is enabled. Lower values make early progression more restrictive.'

class TemplatePotionLicenseMode(PotionLicenseMode):
    'fixed uses potion_license_size for license progression. dynamic enables the dynamic license\nsizing system with configured minimum and maximum sizes. Only relevant when licenses are\nenabled.'

class TemplatePotionLicenseMinSize(PotionLicenseMinSize):
    'Minimum configured size for dynamic potion licenses. Keep it at or below\npotion_license_max_size. Not the starting potion limit.'

class TemplatePotionLicenseMaxSize(PotionLicenseMaxSize):
    'Maximum configured size for dynamic potion licenses. Keep it at or above\npotion_license_min_size. Not the total number of licenses.'

class TemplatePotionLicenseSize(PotionLicenseSize):
    'Number of additional completed potions permitted per fixed-size license. For example, a\nstarting limit of 50 and a size of 10 permit 60 after one license. Only relevant when licenses\nare enabled.\nLarger licenses make BK Mode less restrictive and can reduce seed generation time.'

class TemplatePotionLicenseRemoteOnly(PotionLicenseRemoteOnly):
    "In multiplayer, restrict this player's license items to other players' worlds. This encourages\ncross-world progression; it does not make all other items remote.\nPlace licenses outside this player's world in multiplayer."

class TemplateSkillPurchaseLock(SkillPurchaseLock):
    'When enabled, skill progression is controlled through Archipelago checks and items instead of\nspending native skill points manually.\nReplace spendable skill points with individual checks and disable manual purchases.'

class TemplateBeakerStartMode(BeakerStartMode):
    'locked starts with locked beakers; empty_only and filled_only grant ownership based on\noriginal contents; limited_empty grants a configured number of empty beakers; vanilla disables\nthe beaker unlock and check system.\nInitial beaker ownership based on original contents. Vanilla disables beaker checks and unlocks.'

class TemplateStartingBeakers(StartingBeakers):
    'Only used in limited_empty mode. Controls initial ownership of empty beakers, not the number\nof potion bottles or the hand capacity.\nNumber of initially owned empty beakers in limited_empty mode.'

class TemplateBeakerBundleSize(BeakerBundleSize):
    'Number of beakers grouped per unlock bundle. Use 0 for random sizes within the configured\nbeaker bounds. Larger bundles generally mean fewer unlock items.\nBeakers per bundle, 1-50, or random using configured bounds.'

class TemplateBeakerBundleRandomMin(SizeMin):
    'Lower bound for randomly sized beaker unlock bundles. Used when beaker_bundle_size is 0. Keep\nthis at or below beaker_bundle_random_max.'

class TemplateBeakerBundleRandomMax(SizeMax):
    'Upper bound for randomly sized beaker unlock bundles. Used when beaker_bundle_size is 0. Keep\nthis at or above beaker_bundle_random_min.'

class TemplateBeakerBundleRandomization(BundleRandomization):
    'per_seed draws one random bundle size for the seed; per_bundle draws separately for each\nbeaker bundle. Relevant only for random beaker bundle sizes.\nDraw custom random values once per seed or separately for each bundle.'

class TemplateBeakerChecks(BeakerChecks):
    'Adds a location check for stowing each unlocked beaker. Beaker ownership alone is not the\nstowing check. Ignored in vanilla beaker mode.\nAward one check for stowing each unlocked beaker; ignored in vanilla mode.'

class TemplateBeakerLocalOnly(BeakerLocalOnly):
    "Restricts items placed at this player's beaker locations to items belonging to this player.\nDoes not force every beaker unlock item to be local.\nOnly items for the owner may be placed at beaker locations."

class TemplatePotionShelvedLocalPercentage(PotionShelvedLocalPercentage):
    'Restricts an evenly distributed share of count-based shelving locations to items for their\nowner. 0 imposes no restriction; 100 makes all such locations local. Other location types are\nunaffected by this setting.\nPercentage of count-based shelving checks restricted to the owner, evenly spaced.'

class TemplateExtraHandMaxLevel(ExtraHandMax):
    'Controls the maximum obtainable Extra Hand rank, not the starting rank. Ranks above the native\nmaximum of 4 extend the hand capacity system.\nExperimental maximum rank for Extra Hand.'

class TemplateGreaterVatMaxLevel(GreaterVatMax):
    'Controls the maximum obtainable Greater Vat rank. Ranks above 4 extend the native vat capacity\nprogression; this does not change starting skills.\nExperimental maximum rank for Greater Vat.'

class TemplateApronMaxLevel(ApronMax):
    'Controls the maximum obtainable Apron rank. Ranks above 4 extend apron storage progression;\nthis does not change starting skills.'

class TemplateSeparatorLoopMaxLevel(LoopMax):
    'Controls the maximum obtainable Separator Loop rank. 6 is the native maximum; higher ranks\nextend the loop progression up to rank 12.'

class TemplateSeparatorLoopMaxCapacity(LoopCapacity):
    'Target extended loop capacity at rank 12. This is a capacity setting, not a starting rank or a\ndirect grant of separator upgrades.\nMaximum extended separator capacity at rank 12; native ranks remain unchanged.'

class TemplateExtendedGrantTest(GrantTest):
    'Development-only option for testing extended hand and vat ranks without normal item\nprogression. Leave false for regular seeds.\nPrecollect all configured hand and vat ranks for disposable testing.'

@dataclass
class PotionOptions(PerGameCommonOptions):
    combined_unlocks: TemplateCombinedUnlocks
    color_unlock: TemplateColorUnlock
    section_unlock: TemplateSectionUnlock
    victory_condition: TemplateVictoryCondition
    potion_goal: TemplatePotionGoal
    mixed_potion_goal: TemplateMixedPotionGoal
    trap_percentage: TemplateTrapPercentage
    death_link: TemplateDeathLink
    death_link_duration: TemplateDeathLinkDuration
    trap_duration: TemplateTrapDuration
    trap_separator_lock: TemplateTrapSeparatorLock
    trap_auto_shelve_lock: TemplateTrapAutoShelveLock
    trap_sprint_lock: TemplateTrapSprintLock
    trap_jump_lock: TemplateTrapJumpLock
    trap_drop_everything: TemplateTrapDropEverything
    potion_bundle_unlock: TemplatePotionBundleUnlock
    filler_message: TemplateFillerMessage
    mysterious_notes: TemplateMysteriousNotes
    mysterious_note_percentage: TemplateMysteriousNotePercentage
    mysterious_notes_own_weight: TemplateMysteriousNotesOwnWeight
    mysterious_notes_other_weight: TemplateMysteriousNotesOtherWeight
    mysterious_notes_local: TemplateMysteriousNotesLocal
    mysterious_notes_remote: TemplateMysteriousNotesRemote
    mysterious_notes_prioritize_skills: TemplateMysteriousNotesPrioritizeSkills
    potion_milestone_mode: TemplatePotionMilestoneMode
    potion_milestone_interval: TemplatePotionMilestoneInterval
    section_completion_checks: TemplateSectionCompletionChecks
    shelf_completion_checks: TemplateShelfCompletionChecks
    potion_mixing_checks: TemplatePotionMixingChecks
    potion_shelving_checks: TemplatePotionShelvingChecks
    potion_check_scaling_mode: PotionCheckScalingMode
    potion_check_percentage: PotionCheckPercentage
    potion_check_count: PotionCheckCount
    potion_bundle_size: TemplatePotionBundleSize
    potion_bundle_colors: TemplatePotionBundleColors
    potion_bundle_random_min: TemplatePotionBundleRandomMin
    potion_bundle_random_max: TemplatePotionBundleRandomMax
    beaker_bundle_random_min: TemplateBeakerBundleRandomMin
    beaker_bundle_random_max: TemplateBeakerBundleRandomMax
    potion_bundle_colors_random_min: TemplatePotionBundleColorsRandomMin
    potion_bundle_colors_random_max: TemplatePotionBundleColorsRandomMax
    potion_bundle_randomization: TemplatePotionBundleRandomization
    beaker_bundle_randomization: TemplateBeakerBundleRandomization
    starting_bundles: TemplateStartingBundles
    hide_finished_potions: TemplateHideFinishedPotions
    hide_unshelvable_potions: TemplateHideUnshelvablePotions
    shelf_unlock_mode: TemplateShelfUnlockMode
    potion_pack_size: TemplatePotionPackSize
    starting_shelves: TemplateStartingShelves
    starting_sections: TemplateStartingSections
    starting_shelf: TemplateStartingShelf
    start_mode: TemplateStartMode
    starting_skills: TemplateStartingSkills
    progressive_sprint: TemplateProgressiveSprint
    progressive_auto_collect: TemplateProgressiveAutoCollect
    progressive_auto_shelve: TemplateProgressiveAutoShelve
    potion_license: TemplatePotionLicense
    starting_potion_limit: TemplateStartingPotionLimit
    potion_license_mode: TemplatePotionLicenseMode
    potion_license_min_size: TemplatePotionLicenseMinSize
    potion_license_max_size: TemplatePotionLicenseMaxSize
    potion_license_size: TemplatePotionLicenseSize
    potion_license_remote_only: TemplatePotionLicenseRemoteOnly
    skill_purchase_lock: TemplateSkillPurchaseLock
    beaker_start_mode: TemplateBeakerStartMode
    starting_beakers: TemplateStartingBeakers
    beaker_bundle_size: TemplateBeakerBundleSize
    beaker_checks: TemplateBeakerChecks
    beaker_local_only: TemplateBeakerLocalOnly
    potion_shelved_local_percentage: TemplatePotionShelvedLocalPercentage
    extra_hand_max_level: TemplateExtraHandMaxLevel
    greater_vat_max_level: TemplateGreaterVatMaxLevel
    apron_max_level: TemplateApronMaxLevel
    separator_loop_max_level: TemplateSeparatorLoopMaxLevel
    separator_loop_max_capacity: TemplateSeparatorLoopMaxCapacity
    extended_grant_test: TemplateExtendedGrantTest
class PotionWorld(World):
    game = "A Place for Every Potion"
    beaker_location_names = frozenset(D["beakers"])
    options_dataclass = PotionOptions
    item_name_to_id = D['items'] | TRAPS | {'Hot Air': 120099999, 'Mysterious Note': 120099997, 'Progressive Potion License': 120099998} | COLORS | SECTIONS | PACKS | BUNDLES | BEAKER_BUNDLES | {name: code for name,code,count in QOL.values()}
    ut_can_gen_without_yaml = True
    apfep_build = "0.0.82i"
    @staticmethod
    def interpret_slot_data(slot_data):
        return slot_data
    def generate_early(self):
        passthrough = getattr(self.multiworld, "re_gen_passthrough", {}) or {}
        fake = getattr(self.multiworld, "generation_is_fake", False)
        print(f"APFEP BUILD {self.apfep_build}: fake={fake}, snapshot={self.game in passthrough}, source={__file__}", flush=True)
        if fake and self.game not in passthrough:
            raise ValueError("APFEP tracker requires original seed snapshot")
        if self.game in passthrough:
            restore(self, passthrough[self.game].get("apfep_tracker"))
            from .victory import goal_spec
            self.witness_goal_ids, self.witness_goal_target = goal_spec(D["potions"], self.options.victory_condition.current_key, self.options.potion_goal.value, self.options.mixed_potion_goal.value)
            self.goal_ids, self.goal_target = count_goal(self.options.victory_condition.current_key, self.options.potion_goal.value, self.options.mixed_potion_goal.value)
            self.pack_items = {name: code for name,code in PACKS.items() if (code-120010000)//5000 == self.options.potion_pack_size.value}
            return
        # Normalize new seeds only; tracker reconstruction preserves original locations.
        if self.multiworld.players == 1:
            self.options.potion_license.value = 0
            self.options.local_items.value.discard('Progressive Potion License')
            self.options.non_local_items.value.discard('Progressive Potion License')
        keys = ("potion_mixing_checks", "potion_shelving_checks", "section_completion_checks", "shelf_completion_checks")
        values = [getattr(self.options, k).value for k in keys]
        for k, old, new in zip(keys, values, normalize_sanity(self.options.victory_condition.current_key, *values)):
            if bool(old) != new:
                print(f"APFEP WARNING player={self.player}: {k} adjusted to {new} for victory condition", flush=True)
                getattr(self.options, k).value = int(new)
        if self.options.victory_condition.current_key != "mixed_potion_count" or self.options.potion_shelving_checks.value:
            self.options.hide_finished_potions.value = 0
        if not fake and self.options.potion_license.value and self.options.potion_license_mode.value:
            from .license_retry import retry_minimum
            self.options.potion_license_min_size.value = retry_minimum(self.options.potion_license_min_size.value, self.options.potion_license_max_size.value)
        from .victory import goal_spec
        self.witness_goal_ids, self.witness_goal_target = goal_spec(D['potions'], self.options.victory_condition.current_key, self.options.potion_goal.value, self.options.mixed_potion_goal.value)
        self.goal_ids, self.goal_target = count_goal(self.options.victory_condition.current_key, self.options.potion_goal.value, self.options.mixed_potion_goal.value)
        from .starting import family_order
        order = family_order(self.random, self.options.starting_shelf.value)
        mode = self.options.shelf_unlock_mode.value
        self.start_mask = 8191 if mode == 0 else sum(1 << i for i in order[:self.options.starting_shelves.value])
        section_order = [i*4+j for i in order for j in range(4)]
        self.section_mask = sum(1 << i for i in section_order[:self.options.starting_sections.value]) if mode == 2 else sum(15 << (i*4) for i in range(13) if self.start_mask & (1 << i))
        self.combined = bool(self.options.combined_unlocks.value)
        if self.combined:
            o = self.options
            self.start_mask = sum(1 << i for i in order[:o.starting_shelves.value]) if o.color_unlock.value else 8191
            self.section_mask = sum(1 << i for i in section_order[:o.starting_sections.value]) if o.section_unlock.value else (1<<52)-1
            from .bundles import build_bundles
            self.bundle_map, self.bundle_count = build_bundles(self.random, self.start_mask, self.section_mask, o.potion_bundle_size.value, o.potion_bundle_colors.value, o.potion_bundle_random_min.value, o.potion_bundle_random_max.value, o.potion_bundle_colors_random_min.value, o.potion_bundle_colors_random_max.value, bool(o.potion_bundle_randomization.value)) if o.potion_bundle_unlock.value else ([0]*4160, 1)
            self.bundle_start = min(o.starting_bundles.value, self.bundle_count)
        from .beakers import build_beakers
        o = self.options
        catalog = json.loads(pkgutil.get_data(__name__, "essence_catalog.json"))
        self.beaker_map, self.beaker_count = build_beakers(self.random, catalog, o.beaker_start_mode.current_key, o.beaker_bundle_size.value, o.beaker_bundle_random_min.value, o.beaker_bundle_random_max.value, bool(o.beaker_bundle_randomization.value), o.starting_beakers.value)
        self.pack_size = SIZES[self.options.potion_pack_size.value]
        self.pack_start = order[0]*320
        self.pack_items = {name: code for name,code in PACKS.items() if (code-120010000)//5000 == self.options.potion_pack_size.value}
        if self.license_count() and self.options.potion_license_remote_only.value and self.multiworld.players>1:
            if 'Progressive Potion License' in self.options.local_items.value:
                raise ValueError('Potion licenses cannot be both local and remote-only')
            self.options.non_local_items.value.add('Progressive Potion License')
    def progression_certificate(self):
        if not hasattr(self, "_progression_certificate"):
            self.pack_names = {code:name for name,code in self.pack_items.items()}
            from .strict_access import build
            self._progression_certificate = build(
                json.loads(pkgutil.get_data(__name__, 'essence_catalog.json')),
                self.strict_requirements, self.beaker_map, FAMILIES)
        return self._progression_certificate

    def license_target(self):
        horizon = self.progression_horizon()
        if horizon == 4160:
            return 4160
        if hasattr(self, "_license_target"):
            return self._license_target
        from .license_preview import LicensedWitness
        from .strict_logic import guaranteed_xp, skill_points
        cert = self.progression_certificate()
        goal_indices = {self.potion_index(name) for name, code in D['potions'].items()
                        if code + (20000000 if self.options.victory_condition.value == 4 else 0) in self.witness_goal_ids}
        witness = LicensedWitness(cert.finished, cert.initial, goal_indices,
                                  lambda m,d,s: skill_points(guaranteed_xp(mixed=m,shelved=d,sections=s)))
        target = horizon
        for name in self.completion_locations():
            start, size = ((SECTION_COMPLETIONS[name]-160000001)*80, 80) if name in SECTION_COMPLETIONS else ((SHELF_COMPLETIONS[name]-160000101)*320, 320)
            rank, _ = witness.section_requirements(start, size)
            target = max(target, rank)
        mask = sum(witness.bits.values())
        needed_points = len(self.skill_point_locations())
        def sufficient(cap):
            count, points, goals, _ = witness.evaluate(mask, cap)
            return count >= horizon and points >= needed_points and goals >= self.witness_goal_target
        if target > 4160 or not sufficient(4160):
            raise ValueError("APFEP: reduced progression requirements exceed the available witness")
        lo, hi = target, 4160
        while lo < hi:
            mid = (lo + hi) // 2
            if sufficient(mid):
                hi = mid
            else:
                lo = mid + 1
        self._license_target = lo
        return lo

    def license_count(self):
        from .license_preview import required
        return required(self.options.starting_potion_limit.value,self.options.potion_license_size.value,self.license_target()) if self.options.potion_license.value else 0
    def license_limit(self,state):
        from .license_preview import limit
        if not self.options.potion_license.value:return 4160
        return limit(self.options.starting_potion_limit.value,self.options.potion_license_size.value,state.count('Progressive Potion License',self.player))
    def pack_item(self, index):
        start = index//self.pack_size*self.pack_size
        code = 120010000+self.options.potion_pack_size.value*5000+start
        return self.pack_names[code]
    location_name_to_id = MIXED_MILESTONES | MILESTONES | SECTION_COMPLETIONS | SHELF_COMPLETIONS | MIXED | SHELVED | D['beakers'] | SKILL_POINTS
    def progression_horizon(self):
        from .count_locations import scaled_count
        o = self.options
        count = scaled_count(o.potion_check_scaling_mode.current_key, o.potion_check_percentage.value, o.potion_check_count.value)
        goal = (o.mixed_potion_goal.value if o.victory_condition.current_key == "mixed_potion_count"
                else o.potion_goal.value if o.victory_condition.current_key == "potion_count" else 4160)
        return max(count, goal)

    def milestone_locations(self):
        mixed = self.options.victory_condition.current_key == "mixed_potion_count" and not getattr(self, "legacy_milestones", False)
        prefix, base = ("Potions Mixed", 162000000) if mixed else ("Potions Shelved", 161000000)
        o = self.options
        horizon = self.progression_horizon()
        thresholds = milestone_thresholds(o.potion_milestone_mode.value, o.potion_milestone_interval.value)
        return {f"{prefix} - {n}": base+n for n in thresholds if n <= horizon}
    def completion_locations(self):
        o = self.options
        horizon = self.progression_horizon()
        sections = dict(sorted(SECTION_COMPLETIONS.items(), key=lambda pair: pair[1])[:horizon // 80])
        shelves = dict(sorted(SHELF_COMPLETIONS.items(), key=lambda pair: pair[1])[:horizon // 320])
        return (sections if o.section_completion_checks.value else {}) | (shelves if o.shelf_completion_checks.value else {})
    def completion_requirements(self, name):
        if name in SECTION_COMPLETIONS:
            start = (SECTION_COMPLETIONS[name]-160000001)*80
            end = start+80
        else:
            start = (SHELF_COMPLETIONS[name]-160000101)*320
            end = start+320
        if self.combined:
            return set(item for i in range(start,end) for item in self.requirements(i))
        mode = self.options.shelf_unlock_mode.value
        if mode == 3:
            return {self.pack_item(i) for i in range(start,end) if not self.pack_start <= i < self.pack_start+self.pack_size}
        if mode == 2:
            return {f"Unlock {FAMILIES[i//4]} Section {i%4+1}" for i in range(start//80,end//80) if not self.section_mask & (1<<i)}
        return {f"Unlock {FAMILIES[start//320]}"} if not self.start_mask & (1<<(start//320)) else set()
    def potion_locations(self):
        from .count_locations import scaled_count, scaled_thresholds
        o = self.options
        active = count_active(o.potion_mixing_checks.value, o.potion_shelving_checks.value, o.victory_condition.current_key)
        count = scaled_count(o.potion_check_scaling_mode.current_key, o.potion_check_percentage.value, o.potion_check_count.value)
        if count == 4160:
            return active
        # Experimental generation: preserve the physical count encoded in each ID.
        # Reduced checks should be available by the personal victory target
        # whenever the requested number fits within that target.
        thresholds = set(scaled_thresholds(count, self.progression_horizon()))
        return {name: code for name, code in active.items()
                if (code - (170000000 if name in MIXED else 171000000)) in thresholds}
    def beaker_checks_enabled(self):
        return bool(self.options.beaker_checks.value and self.options.beaker_start_mode.value != 3)
    def skill_checks(self):
        return self.options.start_mode.value != 1 and bool(self.options.skill_purchase_lock.value)
    def skill_point_locations(self):
        if not self.skill_checks():
            return {}
        from .strict_logic import guaranteed_xp, skill_points
        horizon = self.progression_horizon()
        if horizon == 4160:
            return SKILL_POINTS
        # Conservative lower bound: witness guarantees shelving XP even
        # when all prefix potions were already mixed at the start.
        maximum = skill_points(guaranteed_xp(shelved=horizon))
        return {name: code for name, code in SKILL_POINTS.items()
                if code - 150000000 <= maximum}

    def create_regions(self):
        self.pack_names = {code:name for name,code in self.pack_items.items()}
        region = Region("Menu", self.player, self.multiworld)
        active = self.milestone_locations() | self.completion_locations() | self.potion_locations() | (D['beakers'] if self.beaker_checks_enabled() else {})
        active.update(self.skill_point_locations())
        for name, code in active.items():
            loc = Location(self.player, name, code, region)
            if owner_only(self, name):
                loc.item_rule = lambda item, owner=self.player: item.player == owner
            if not getattr(self.multiworld, 'generation_is_fake', False) and self.game not in (getattr(self.multiworld, 're_gen_passthrough', {}) or {}) and (name in SECTION_COMPLETIONS or name in SHELF_COMPLETIONS):
                previous_rule = loc.item_rule
                loc.item_rule = lambda item, rule=previous_rule: rule(item) and not (item.game == self.game and item.name == 'Progressive Potion License')
            region.locations.append(loc)
        self.multiworld.regions.append(region)
    def create_item(self, name):
        return Item(name, (ItemClassification.trap if name in TRAPS else ItemClassification.progression if name == "Progressive Potion License" or name in COLORS or name in SECTIONS or name in PACKS or name in BUNDLES or name in BEAKER_BUNDLES else (ItemClassification.filler if name in ("Hot Air", "Mysterious Note") else ItemClassification.useful)), self.item_name_to_id[name], self.player)
    def create_items(self):
        from .license_budget import prepare_shared
        prepare_shared(self)
        grouped = {s for chain in D['progressive'].values() for s in chain}
        names = [x['Id'] for x in D['skills'] if x['Id'] not in grouped]
        names += [name for name, chain in D['progressive'].items() for _ in chain]
        names += ['Progressive Extra Hand'] * (self.options.extra_hand_max_level.value - 4)
        names += ['Progressive Greater Vat'] * (self.options.greater_vat_max_level.value - 4)
        names += ['Progressive Apron'] * (self.options.apron_max_level.value - 4)
        names += ['Progressive Separator Loop'] * (self.options.separator_loop_max_level.value - 6)
        qol_names = qol_pool(self.options)
        if self.options.start_mode.current_key == 'new_game_plus_fresh':
            native_start, qol_start = qol_starting(self.options.starting_skills.value, self.options)
            from .start_skills import resolve
            maxima = {'Progressive Extra Hand': self.options.extra_hand_max_level.value,
                      'Progressive Greater Vat': self.options.greater_vat_max_level.value,
                      'Progressive Apron': self.options.apron_max_level.value,
                      'Progressive Separator Loop': self.options.separator_loop_max_level.value}
            for name in resolve(native_start,D,maxima):
                names.remove(name)
                self.multiworld.push_precollected(self.create_item(name))
        if self.options.start_mode.value == 1:
            names = []
            # Native skills are absent from the pool in fully unlocked mode.
        if self.options.start_mode.current_key == 'new_game_plus_fresh':
            for name in qol_start:
                qol_names.remove(name)
                self.multiworld.push_precollected(self.create_item(name))
        names += qol_names
        if self.options.extended_grant_test.value:
            for name in names:
                self.multiworld.push_precollected(self.create_item(name))
            names = []
        if self.combined:
            names += [name for name,code in COLORS.items() if not self.start_mask & (1 << (code-120001001))]
            names += [name for name,code in SECTIONS.items() if not self.section_mask & (1 << (code-120001101))]
            names += [f"Potion Bundle {i+1:04d}" for i in range(self.bundle_start,self.bundle_count)]
        elif self.options.shelf_unlock_mode.value == 3:
            unlocks = [name for name in self.pack_items if name != self.pack_item(self.pack_start)]
            names += unlocks
        elif self.options.shelf_unlock_mode.value == 2:
            names += [name for name, code in SECTIONS.items() if not self.section_mask & (1 << (code-120001101))]
        else:
            names += [f'Unlock {f}' for i,f in enumerate(FAMILIES) if not self.start_mask & (1 << i)]
        if self.options.potion_license.value and self.options.potion_license_mode.value and not getattr(self.multiworld, 'generation_is_fake', False):
            from .license_preview import choose_size
            remote = self.options.potion_license_remote_only.value and self.multiworld.players > 1
            from .license_budget import eligible_remote_locations
            slots = sum(1 for _ in eligible_remote_locations(self, self.multiworld.get_locations())) if remote else sum(1 for loc in self.multiworld.get_locations() if loc.address is not None and loc.item is None and loc.item_rule(self.create_item('Progressive Potion License')))
            own = sum(loc.address is not None and loc.item is None for loc in self.multiworld.get_locations(self.player)) - len(names) - self.beaker_count
            self.options.potion_license_size.value = choose_size(self.options.starting_potion_limit.value, (self.options.potion_license_size.value if remote else self.options.potion_license_min_size.value), self.options.potion_license_max_size.value, min(slots, own), self.license_target())
            print(f'APFEP DYNAMIC LICENSE player={self.player} size={self.options.potion_license_size.value} max={self.options.potion_license_max_size.value} budget={min(slots, own)}', flush=True)
        licenses=self.license_count()
        if licenses and self.options.potion_license_remote_only.value and self.multiworld.players>1:
            if 'Progressive Potion License' in self.options.local_items.value:
                raise ValueError('Potion licenses cannot be both local and remote-only')
            self.options.non_local_items.value.add('Progressive Potion License')
            from .license_budget import eligible_remote_locations
            remote_slots=sum(1 for _ in eligible_remote_locations(self, self.multiworld.get_locations()))
            if remote_slots<licenses:raise ValueError(f'APFEP: {licenses} remote licenses require at least that many foreign locations; only {remote_slots} available')
        names += ['Progressive Potion License']*licenses
        beaker_names = [f"Beaker Bundle {i+1:04d}" for i in range(self.beaker_count)]
        names += beaker_names
        count = sum(loc.address is not None and loc.item is None
                    for loc in self.multiworld.get_locations(self.player))
        if len(names)>count:
            raise ValueError(
                f"APFEP player {self.player}: {len(names)} required items "
                f"(including {licenses} potion licenses) exceed {count} available locations. "
                "Increase potion check scaling, increase license size, or reduce required unlock items."
            )
        enabled = [n for n in TRAPS if getattr(self.options, "trap_" + n.lower().replace(" ", "_")).value]
        extras = distribute(count, len(names), self.options.trap_percentage.value, enabled, self.random,
                            self.options.mysterious_notes.value, self.options.mysterious_note_percentage.value)
        if len(names) + len(extras) != count:
            raise ValueError('APFEP: item budget mismatch')
        print(f'APFEP ITEM BUDGET player={self.player} locations={count} required={len(names)} traps={sum(n in TRAPS for n in extras)} notes={extras.count("Mysterious Note")} hot_air={extras.count("Hot Air")}', flush=True)
        self.multiworld.itempool.extend(self.create_item(n) for n in names + extras)
    @staticmethod
    def potion_index(name):
        uid = int(name.removesuffix(" - Mixed").split()[-1])
        return ((uid//1000000-1)*4+(uid//100000%10-1))*80+uid%100000-1
    def initially_open(self, index):
        return bool(self.start_mask & (1 << (index//320)) and self.section_mask & (1 << (index//80)) and self.bundle_map[index] < self.bundle_start)
    def requirements(self,index):
        f,s,b=index//320,index//80,self.bundle_map[index]
        return ([f"Unlock {FAMILIES[f]}"] if not self.start_mask & (1<<f) else []) + ([f"Unlock {FAMILIES[f]} Section {s%4+1}"] if not self.section_mask & (1<<s) else []) + ([f"Potion Bundle {b+1:04d}"] if b>=self.bundle_start else [])
    def milestone_reachable(self, state, threshold, indices=None):
        count = 0
        mode = self.options.shelf_unlock_mode.value
        for i in (range(4160) if indices is None else indices):
            if self.combined:
                req = self.requirements(i)
            elif mode == 3:
                req = [] if self.pack_start <= i < self.pack_start+self.pack_size else [self.pack_item(i)]
            elif mode == 2:
                req = [] if self.section_mask & (1 << (i//80)) else [f"Unlock {FAMILIES[i//320]} Section {i//80%4+1}"]
            else:
                req = [] if self.start_mask & (1 << (i//320)) else [f"Unlock {FAMILIES[i//320]}"]
            if all(state.has(item,self.player) for item in req):
                count += 1
                if count >= threshold: return True
        return False
    def strict_requirements(self,i):
        if self.combined:return self.requirements(i)
        mode=self.options.shelf_unlock_mode.value
        if mode==3:return [] if self.pack_start<=i<self.pack_start+self.pack_size else [self.pack_item(i)]
        if mode==2:return [] if self.section_mask & (1<<(i//80)) else [f"Unlock {FAMILIES[i//320]} Section {i//80%4+1}"]
        return [] if self.start_mask & (1<<(i//320)) else [f"Unlock {FAMILIES[i//320]}"]
    def set_rules(self):
        from .strict_access import build
        from .strict_logic import skill_points, guaranteed_xp
        cert=self.progression_certificate()
        print(f"APFEP STRICT WITNESS: {len(cert.finished)} finished, {len(cert.reachable(set()))} initially reachable, {len(cert.moves)} transfers; native assumptions unverified")
        def has(state,req):return all(state.has(item,self.player) for item in req)
        # Native Slot fallback reports Mixed on correct shelving, including initially
        # finished bottles. Match the actual check semantics; XP remains conservative.
        goal_indices={self.potion_index(name) for name,code in D['potions'].items() if code+(20000000 if self.options.victory_condition.value==4 else 0) in self.witness_goal_ids}
        # Validation baseline: all rules use the same causal witness.
        from .alternative_access import AlternativeAccess
        cache=AlternativeAccess([cert],goal_indices,
            lambda m,d,s:skill_points(guaranteed_xp(mixed=m,shelved=d,sections=s)))
        print("APFEP VALIDATION: single shared witness; alternative paths disabled", flush=True)
        from .license_preview import LicensedWitness
        licensed=LicensedWitness(cert.finished,cert.initial,goal_indices,lambda m,d,s:skill_points(guaranteed_xp(mixed=m,shelved=d,sections=s)))
        # Options are finalized before set_rules. Keep the same validated
        # arithmetic, but avoid imports and option lookups on every rule call.
        from .license_preview import limit
        license_enabled=bool(self.options.potion_license.value)
        player=self.player
        if license_enabled:
            start=self.options.starting_potion_limit.value
            size=self.options.potion_license_size.value
            def cap_for(state, license_start=start, license_size=size):
                return limit(license_start,license_size,state.count('Progressive Potion License',player))
            def metrics(state):
                return licensed.get(state,player,cap_for(state))[:3]
        else:
            def metrics(state):
                return cache.get(state,player)
        from .perf_probe import Probe, enabled
        profiling = enabled()
        if profiling:
            probe=Probe(self.player, [("licensed_evaluate",licensed.evaluate), ("licensed_section_requirements",licensed.section_requirements)] + [(f"reach_{i}",c.evaluate) for i,c in enumerate(cache.caches)])
            metrics=probe.wrap("metrics",metrics)
            licensed.get=probe.wrap("licensed_get",licensed.get)
            licensed.section=probe.wrap("licensed_section",licensed.section)
            self.license_limit=probe.wrap("license_limit",self.license_limit)
            print(f"APFEP PERF ENABLED player={self.player} stride={probe.stride}",flush=True)
        tracker_only = bool(getattr(self.multiworld, "generation_is_fake", False) and self.game in (getattr(self.multiworld, "re_gen_passthrough", {}) or {}))
        # Tracker must use the same causal, licensed witness as generation.
        # Observed count checks are not proof that additional bottles are reachable.
        def count_bound(state):
            return metrics(state)[0]
        if tracker_only:
            print("APFEP TRACKER: conservative generation witness; no observed-count inflation", flush=True)
        from .license_preview import minimum_licenses, gated_count_rule, direct_licensed_count_rule
        from functools import lru_cache
        @lru_cache(maxsize=4160)
        def count_rule(n):
            if license_enabled and not tracker_only:
                if not profiling:
                    return direct_licensed_count_rule(n, license_start, license_size, player, licensed.get)
                return gated_count_rule(n, minimum_licenses(n, license_start, license_size), player, count_bound)
            return lambda state: count_bound(state)>=n
        if license_enabled:
            license_start=self.options.starting_potion_limit.value
            license_size=self.options.potion_license_size.value
        for loc in self.multiworld.get_locations(self.player):
            name=loc.name
            if name in MILESTONES:
                loc.access_rule=lambda state,n=MILESTONES[name]-161000000:metrics(state)[0]>=n
            elif name in MIXED_MILESTONES:
                loc.access_rule=count_rule(MIXED_MILESTONES[name]-162000000)
            elif name in SECTION_COMPLETIONS or name in SHELF_COMPLETIONS:
                start=(SECTION_COMPLETIONS[name]-160000001)*80 if name in SECTION_COMPLETIONS else (SHELF_COMPLETIONS[name]-160000101)*320
                size=80 if name in SECTION_COMPLETIONS else 320
                req=cache.section_requirements(start,size)
                loc.access_rule=lambda state,r=req,a=start,b=size: (licensed.section(state,self.player,self.license_limit(state),a,b) if self.options.potion_license.value else any(has(state,x) for x in r))
            elif name in SKILL_POINTS:
                loc.access_rule=lambda state,n=SKILL_POINTS[name]-150000000:metrics(state)[1]>=n
            elif name in D['beakers']:
                b=self.beaker_map[D['beakers'][name]-114000001]
                if b>=0:loc.access_rule=lambda state,r=f'Beaker Bundle {b+1:04d}':state.has(r,self.player)
            elif name in MIXED or name in SHELVED:
                n=(MIXED[name]-170000000) if name in MIXED else (SHELVED[name]-171000000)
                loc.access_rule=count_rule(n)
        self.multiworld.completion_condition[self.player]=lambda state:metrics(state)[2]>=self.witness_goal_target
        class EmptyInventory:
            def has(self, *args): return False
            def count(self,*args):return 0
        from collections import Counter
        counts=Counter()
        for loc in self.multiworld.get_locations(self.player):
            if loc.access_rule(EmptyInventory()):
                name=loc.name
                kind=('beaker' if name in D['beakers'] else 'skill' if name in SKILL_POINTS else 'mixed' if name in MIXED else 'shelved' if name in SHELVED else 'other')
                counts[kind]+=1
        print(f"APFEP RULE AUDIT {self.apfep_build}: empty inventory={dict(counts)}, total={sum(counts.values())}", flush=True)

    def note_slot_data(self):
        import random, hashlib
        from .note_hints import build_deck
        o = self.options
        if not o.mysterious_notes.value or getattr(self.multiworld, 'generation_is_fake', False):
            return {}
        locations = list(self.multiworld.get_locations())
        budget = sum(l.item is not None and l.item.player == self.player and l.item.name == 'Mysterious Note' for l in locations)
        seed = int.from_bytes(hashlib.sha256(f'{self.multiworld.seed_name}:{self.player}:notes-v1'.encode()).digest(), 'big')
        skills = set(D['progressive']) | {x['Id'] for x in D['skills']}
        deck = build_deck(locations, self.player, budget, random.Random(seed),
                          o.mysterious_notes_own_weight.value, o.mysterious_notes_other_weight.value,
                          o.mysterious_notes_local.value, o.mysterious_notes_remote.value,
                          o.mysterious_notes_prioritize_skills.value, skills)
        return {'apfep_note_schema': 1, 'apfep_note_deck': deck}
    def fill_slot_data(self):
        return {key: getattr(self.options,key).value for key in QOL} | self.note_slot_data() | {"apfep_tracker": export(self), "potion_license":self.options.potion_license.value,"starting_potion_limit":self.options.starting_potion_limit.value,"potion_license_size":self.options.potion_license_size.value} | ({'combined_color_mask': self.start_mask, 'bundle_map': self.bundle_map, 'bundle_start': self.bundle_start} if self.combined else {}) | {'potion_milestone_mode': self.options.potion_milestone_mode.current_key, 'potion_milestone_interval': self.options.potion_milestone_interval.value, 'trap_duration': self.options.trap_duration.value, 'filler_message': self.options.filler_message.value, 'death_link': self.options.death_link.value, 'death_link_duration': self.options.death_link_duration.value, 'apfep_protocol': 31, 'victory_internal_count': 1, 'victory_condition': self.options.victory_condition.current_key, 'victory_locations': sorted(self.goal_ids), 'victory_target': self.goal_target, 'hide_finished_potions': self.options.hide_finished_potions.value, 'potion_shelving_checks': self.options.potion_shelving_checks.value, 'hide_unshelvable_potions': self.options.hide_unshelvable_potions.value, 'pack_size': self.pack_size if not self.combined and self.options.shelf_unlock_mode.value == 3 else 0, 'pack_start': self.pack_start, 'color_start_mask': self.start_mask, 'section_start_mask': self.section_mask, 'start_mode': self.options.start_mode.current_key, 'skill_purchase_lock': int(self.skill_checks()), 'extra_hand_max_level': self.options.extra_hand_max_level.value, 'greater_vat_max_level': self.options.greater_vat_max_level.value, 'apron_max_level': self.options.apron_max_level.value, 'separator_loop_max_level': self.options.separator_loop_max_level.value, 'separator_loop_max_capacity': self.options.separator_loop_max_capacity.value, 'beaker_checks': int(self.beaker_checks_enabled()), 'beaker_map': self.beaker_map}
    def get_filler_item_name(self):
        return 'Hot Air'
