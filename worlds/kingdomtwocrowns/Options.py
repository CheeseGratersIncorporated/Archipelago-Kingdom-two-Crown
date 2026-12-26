from dataclasses import dataclass
from Options import PerGameCommonOptions, Range, Toggle, Choice


class Campaign(Choice):
    """The campaign you will play. Only checks and items that exist in it are used, so start this campaign in-game."""
    display_name = "Campaign"
    option_europe = 0
    option_shogun = 1
    option_dead_lands = 2
    option_norse_lands = 3
    default = 0


class PopulationChecks(Toggle):
    """Enable all resident population milestone checks."""
    display_name = "Resident Checks"
    default = 1

class ArcherChecks(Toggle):
    """Enable all archer milestone checks."""
    display_name = "Archer Checks"
    default = 1

class WorkerChecks(Toggle):
    """Enable all worker milestone checks."""
    display_name = "Worker Checks"
    default = 1

class BasicKnightChecks(Toggle):
    """Enable basic knight milestone checks."""
    display_name = "Basic Knight Checks"
    default = 1

class IronKnightChecks(Toggle):
    """Enable iron-upgraded knight milestone checks."""
    display_name = "Iron Knight Checks"
    default = 1

class FarmerChecks(Toggle):
    """Enable all farmer milestone checks."""
    display_name = "Farmer Checks"
    default = 1

class PikemanChecks(Toggle):
    """Enable all pikeman milestone checks. Shogun and Norse Lands have no pikemen, so they never get these."""
    display_name = "Pikeman Checks"
    default = 1

class CatapultChecks(Toggle):
    """Enable catapult milestone checks, up to 10. Each island holds two, and all islands count together.
    Norse Lands has no catapults, so it never gets these."""
    display_name = "Catapult Checks"
    default = 1

class TreasuryChecks(Toggle):
    """Enable all castle treasury milestone checks."""
    display_name = "Castle Treasury Checks"
    default = 1

class ShieldChecks(Toggle):
    """Enable milestone checks for people carrying shields (builders and archers). Only Norse Lands has shields, so
    the other campaigns never get these."""
    display_name = "Shield Checks"
    default = 1

class TreeChecks(Toggle):
    """Enable milestone checks for trees cut down. Trees are counted in total, over every island and reign."""
    display_name = "Tree Checks"
    default = 1

class TowerChecks(Toggle):
    """Enable milestone checks for archer towers standing, of any level. All islands count together."""
    display_name = "Archer Tower Checks"
    default = 1

class ArtifactChecks(Toggle):
    """Enable checks for taking the four puzzle artifacts: Horn of Portals, Thor's Hammer, Hel's Trophy and Loki's
    Staff. Only Norse Lands has them, so the other campaigns never get these.
    Loki's Staff means having your crown knocked off. Put it in exclude_locations to keep important items off it."""
    display_name = "Artifact Checks"
    default = 1

class MaxPeopleMilestone(Range):
    """The largest number of residents, archers, workers, farmers, pikemen or shield carriers a check can ask for.
    Checks above it are not created. Recruiting takes roughly a minute per person."""
    display_name = "Maximum People Milestone"
    range_start = 5
    range_end = 150
    default = 50

class MaxTreasuryMilestone(Range):
    """The largest number of banked coins a castle treasury check can ask for. Checks above it are not created.
    Each island has its own bank, and interest adds at most 8 coins a day, so checks far above 150 take a long time."""
    display_name = "Maximum Castle Treasury Milestone"
    range_start = 5
    range_end = 1000
    default = 150

class MaxTreesMilestone(Range):
    """The largest number of cut trees a check can ask for. Checks above it are not created."""
    display_name = "Maximum Trees Milestone"
    range_start = 10
    range_end = 400
    default = 100

class MaxTowersMilestone(Range):
    """The largest number of archer towers a check can ask for. Checks above it are not created. Each island has four
    spots beside the campfire and usually 8 to 17 in total. Norse Lands goes up to 50 and the others up to 40."""
    display_name = "Maximum Archer Towers Milestone"
    range_start = 2
    range_end = 50
    default = 20

class LighthouseChecks(Toggle):
    """Enable the per-island first lighthouse tier checks."""
    display_name = "Lighthouse Checks"
    default = 1

class BoatLocks(Toggle):
    """Lock every island after the first until its "Island 2 Boat" to "Island 6 Boat" item arrives. Islands still open
    in order, so a boat for a later island only helps once you have the ones before it.
    If most other checks are off, you start with the Island 2 Boat, because island 1 would have too few checks."""
    display_name = "Boat Locks"
    default = 0

class WallLock(Toggle):
    """No walls can be built until the "Basic Walls" item arrives. The free walls from castle upgrades are held back
    too. Upgrading walls works as usual once you have the item.
    If most other checks are off, you start with the item, because island 1 would have too few checks."""
    display_name = "Wall Lock"
    default = 0

class Goal(Choice):
    """Select the in-game condition that completes this Archipelago slot."""
    display_name = "Goal"
    option_liberate_all_islands = 0
    option_build_all_lighthouses = 1
    option_liberate_islands = 2
    option_build_lighthouses = 3
    option_destroy_small_portals = 4
    default = 0

class GoalIslandCount(Range):
    """Island count for custom liberation or lighthouse goals. Capped at the number of islands in the campaign
    (six in Norse Lands, five in the others)."""
    display_name = "Custom Goal Island Count"
    range_start = 1
    range_end = 6
    default = 5

class GoalPortalCount(Range):
    """Number of small (non-cliff) portals to destroy for the custom portal goal. Capped at the number of portals in
    the campaign (28 in Norse Lands, 23 in the others)."""
    display_name = "Custom Goal Small Portal Count"
    range_start = 1
    range_end = 28
    default = 23

class DeathLinkMode(Choice):
    """Choose what happens when another DeathLink player dies.
    deathlink: you drop all your coins. deathlink_hard: your crown is knocked off, but you can pick it up again.
    deathlink_extreme: you lose the crown for good and your reign ends.
    When enabled, losing your crown for good is sent to the other players."""
    display_name = "DeathLink Mode"
    option_disabled = 0
    option_deathlink = 1
    option_deathlink_hard = 2
    option_deathlink_extreme = 3
    default = 0

class GoldPouchCount(Range):
    """Number of random 5-10 coin rewards in the item pool."""
    display_name = "Gold Pouches in Item Pool"
    range_start = 0
    range_end = 34
    default = 10

class ExtraGemPackCount(Range):
    """Gem Packs (3 gems each) in the item pool on top of the 3 that are always there.
    The first 3 cover every purchase as long as no gems are lost.
    The mod returns your gems after you lose the crown."""
    display_name = "Extra Gem Packs in Item Pool"
    range_start = 0
    range_end = 10
    default = 2

@dataclass
class KingdomTwoCrownsOptions(PerGameCommonOptions):
    campaign: Campaign
    population_checks: PopulationChecks
    archer_checks: ArcherChecks
    worker_checks: WorkerChecks
    basic_knight_checks: BasicKnightChecks
    iron_knight_checks: IronKnightChecks
    farmer_checks: FarmerChecks
    pikeman_checks: PikemanChecks
    catapult_checks: CatapultChecks
    treasury_checks: TreasuryChecks
    shield_checks: ShieldChecks
    tree_checks: TreeChecks
    tower_checks: TowerChecks
    artifact_checks: ArtifactChecks
    max_people_milestone: MaxPeopleMilestone
    max_treasury_milestone: MaxTreasuryMilestone
    max_trees_milestone: MaxTreesMilestone
    max_towers_milestone: MaxTowersMilestone
    lighthouse_checks: LighthouseChecks
    boat_locks: BoatLocks
    wall_lock: WallLock
    goal: Goal
    goal_island_count: GoalIslandCount
    goal_portal_count: GoalPortalCount
    deathlink_mode: DeathLinkMode
    gold_pouch_count: GoldPouchCount
    extra_gem_pack_count: ExtraGemPackCount
