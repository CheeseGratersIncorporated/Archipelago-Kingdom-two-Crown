"""What each Kingdom Two Crowns campaign contains, island by island.

Source: the Kingdom fandom wiki (Islands in Two Crowns, Islands in Norse Lands, Gem, Mounts).
"""
from dataclasses import dataclass, field
from typing import Dict, FrozenSet, Tuple

EUROPE = 0
SHOGUN = 1
DEAD_LANDS = 2
NORSE_LANDS = 3

GEMS_PER_PACK = 3
# Enough to cover the largest value of Campaign.gem_shortfall in every campaign.
GUARANTEED_GEM_PACKS = 3


@dataclass(frozen=True)
class Campaign:
    # Everything below is indexed by island, starting with island 1.
    # Gem purchases: check name -> gem cost.
    gem_purchases: Tuple[Dict[str, int], ...]
    # Gems spent on things that are not checks (Norse Lands' Horn of Portals).
    other_gem_costs: Tuple[int, ...]
    gems: Tuple[int, ...]
    coin_chests: Tuple[int, ...]
    gem_chests: Tuple[int, ...]
    # Every portal except the cliff portal: the small ones plus the dock portal.
    portals: Tuple[int, ...]
    missing_milestones: FrozenSet[str] = field(default_factory=frozenset)
    # The Warrior hermit's towers are the only way past seven squad leaders.
    has_warrior_hermit: bool = True
    # The most archer towers a check may ask for. Islands are generated with four spots beside the campfire and
    # roughly 4 to 18 more, so this stays under what the unluckiest set of islands has room for.
    tower_limit: int = 40
    # Puzzle rewards the monarch can carry: check name -> island.
    artifacts: Dict[str, int] = field(default_factory=dict)

    @property
    def islands(self) -> int:
        return len(self.gem_purchases)

    def gem_shortfall(self, island: int) -> int:
        """Extra gems needed so that no buying order can lock the player out.

        This is the largest gap between total gem costs and total gems found, over this island and all
        later ones. Later islands count because the player may already be able to spend gems there.
        """
        gap, worst = 0, 0
        for index in range(self.islands):
            gap += sum(self.gem_purchases[index].values()) + self.other_gem_costs[index] - self.gems[index]
            if index + 1 >= island:
                worst = max(worst, gap)
        return worst


_BASE_STATUES_AND_HERMITS = (
    {"Archery Unlocks": 3, "Hermit Ballista Unlock": 3},
    {"Scythe Unlocks": 1, "Hermit Stable Unlock": 1},
    {"Building Unlocks": 3, "Hermit Bakery Unlock": 4},
    {"Hermit Warrior Unlock": 2},
    {"Knights Unlocks": 2, "Hermit Horn Unlock": 3},
)


def _base_campaign(mounts: Tuple[Dict[str, int], ...], missing: FrozenSet[str] = frozenset()) -> Campaign:
    return Campaign(
        gem_purchases=tuple({**shared, **extra} for shared, extra in zip(_BASE_STATUES_AND_HERMITS, mounts)),
        other_gem_costs=(0, 0, 0, 0, 0),
        gems=(0, 8, 10, 10, 10),
        coin_chests=(3, 2, 3, 1, 0),
        gem_chests=(0, 3, 3, 3, 3),
        portals=(1, 3, 5, 7, 7),
        missing_milestones=missing | {"Shields"},
    )


_EUROPE_MOUNTS = (
    {"Griffin P1 Unlocks": 2},
    {"Stag Unlocks": 1},
    {"Warhorse P1 Unlocks": 2, "Draft Horse Unlocks": 1},
    {"Bear Unlocks": 3, "Lizard Unlocks": 3},
    {"Unicorn Unlocks": 4},
)

CAMPAIGNS: Dict[int, Campaign] = {
    EUROPE: _base_campaign(_EUROPE_MOUNTS),
    # Shogun has ninjas in place of pikemen.
    SHOGUN: _base_campaign(_EUROPE_MOUNTS, frozenset({"Pikemen"})),
    DEAD_LANDS: _base_campaign((
        {"Gamigin Unlocks": 1},
        {"Stag Unlocks": 1},
        {"Bear Unlocks": 3, "Golem Unlocks": 2},
        {"Beetle Unlocks": 2, "Lizard Unlocks": 3},
        {"Unicorn Unlocks": 4},
    )),
    NORSE_LANDS: Campaign(
        gem_purchases=(
            {"Archery Unlocks": 3, "Hermit Horn Unlock": 1, "Day-Night Horse Unlocks": 1},
            {"Hermit Bakery Unlock": 4, "Stag Unlocks": 1, "Cat Chariot Unlocks": 3},
            {"Building Unlocks": 3, "Hermit Fire Tower Unlock": 3, "Sleipnir Unlocks": 3},
            {"Scythe Unlocks": 1, "Hermit Stable Unlock": 1, "Water Horse Unlocks": 3},
            {"Knights Unlocks": 2, "Golden Boar Unlocks": 3},
            {"Hermit Berserker Unlock": 3, "Blue Wolf Unlocks": 3},
        ),
        other_gem_costs=(3, 0, 0, 0, 0, 0),
        gems=(0, 8, 8, 8, 8, 9),
        coin_chests=(3, 3, 3, 1, 1, 1),
        # Islands 2 and 3 have two or three; only two are guaranteed.
        gem_chests=(0, 2, 2, 2, 2, 3),
        portals=(1, 3, 5, 5, 7, 7),
        missing_milestones=frozenset({"Pikemen", "Catapults"}),
        has_warrior_hermit=False,
        tower_limit=50,
        artifacts={"Horn of Portals": 1, "Thor's Hammer": 3, "Hel's Trophy": 4, "Loki's Staff": 6},
    ),
}


def use_item_name(purchase: str) -> str:
    """The item that lets the player use what a gem purchase unlocked."""
    return purchase.replace(" Unlocks", " Use").replace(" Unlock", " Use")
