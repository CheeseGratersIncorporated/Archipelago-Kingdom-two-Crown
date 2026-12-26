"""Access rules for one slot.

Castle items T1-T6 are the six town center upgrades after the campfire is lit:
tents, walls, town hall, stone fortifications (needs Stone), castle keep, and iron keep (needs Iron).
Squad leaders, and so every portal assault, need the castle keep. The cave bomb needs the iron keep.
"""
from itertools import accumulate
from typing import Callable, Dict, Tuple

from BaseClasses import CollectionState

from .Campaigns import Campaign, GEMS_PER_PACK
from .Items import CASTLE_TIERS
from .Locations import CATAPULTS_PER_ISLAND, KNIGHT_FAMILIES, MAX_KNIGHTS_WITHOUT_TOWERS

Rule = Callable[[CollectionState], bool]

STONE = "Stone Technology"
IRON = "Iron Technology"
WALLS = "Basic Walls"
KEEP_TIER = 5


def free(state: CollectionState) -> bool:
    return True


class KTCRules:
    def __init__(self, player: int, campaign: Campaign, boat_locks: bool, wall_lock: bool) -> None:
        self.player = player
        self.boat_locks = boat_locks
        self.wall_lock = wall_lock
        self.campaign = campaign
        self.walls: Rule = (lambda state: state.has(WALLS, player)) if wall_lock else free
        self.town_hall = self._castle(3)
        self.stone_fort = self._castle(4, STONE)
        self.keep = self._castle(KEEP_TIER, STONE)
        self.iron_keep = self._castle(CASTLE_TIERS, STONE, IRON)

        # Sailing itself needs no items. These keep the player from being sent somewhere they cannot survive.
        self.island_access: Tuple[Rule, ...] = (free, self.town_hall, self.stone_fort) + \
            (self.keep,) * (campaign.islands - 4) + (self.iron_keep,)

    def _castle(self, last_tier: int, *technologies: str) -> Rule:
        """The town center upgrades, plus walls, because nothing past the first days is safe without them."""
        needed = tuple(f"Progressive Castle Unlock T{tier}" for tier in range(1, last_tier + 1)) + technologies
        if self.wall_lock:
            needed += (WALLS,)
        return lambda state: state.has_all(needed, self.player)

    def boats(self, island: int) -> Rule:
        """Islands open in order, so reaching one takes every boat up to it."""
        if not self.boat_locks or island == 1:
            return free
        needed = tuple(f"Island {number} Boat" for number in range(2, island + 1))
        return lambda state: state.has_all(needed, self.player)

    def access(self, island: int) -> Rule:
        return self._all(self.island_access[island - 1], self.boats(island))

    def _all(self, *rules: Rule) -> Rule:
        return lambda state: all(rule(state) for rule in rules)

    def gem_purchase(self, island: int) -> Rule:
        """Open once the player can afford every purchase they might have made first."""
        routes = []
        for reached in range(island, self.campaign.islands + 1):
            packs = -(-self.campaign.gem_shortfall(reached) // GEMS_PER_PACK)
            routes.append((self.access(reached), packs))
        return lambda state: any(state.has("Gem Pack", self.player, packs) and rule(state)
                                 for rule, packs in routes)

    def milestone(self, family: str, threshold: int) -> Rule:
        if family in KNIGHT_FAMILIES:
            base = self.iron_keep if family == "Iron Knights" else self.keep
            if threshold <= MAX_KNIGHTS_WITHOUT_TOWERS:
                return base
            warrior_island = next(index for index, purchases in enumerate(self.campaign.gem_purchases, 1)
                                  if "Hermit Warrior Unlock" in purchases)
            return self._all(base, self.gem_purchase(warrior_island),
                             lambda state: state.has("Hermit Warrior Use", self.player))
        if family == "Catapults":
            islands_needed = -(-threshold // CATAPULTS_PER_ISLAND)
            return self._all(self.stone_fort, self.access(islands_needed))
        if family == "Pikemen":
            return self.stone_fort
        if family == "Treasury":
            if threshold < 80:
                return self.town_hall
            return self.keep if threshold <= 150 else self.iron_keep
        if family == "Farmers":
            return self.town_hall if threshold < 50 else self.stone_fort
        if family == "Trees":
            # Cutting only needs builders, but reaching this many trees means holding more ground on more islands.
            if threshold <= 25:
                return free
            if threshold <= 50:
                return self.town_hall
            if threshold <= 100:
                return self._all(self.town_hall, self.boats(2))
            if threshold <= 200:
                return self._all(self.keep, self.boats(3))
            return self._all(self.iron_keep, self.boats(4))
        if family == "Towers":
            # Four spots stand beside every campfire. The rest are spread out, and clearing portals frees more room.
            if threshold <= 4:
                return free
            return self.access(next(island for island, total in ((2, 12), (3, 20), (4, 30), (5, 40), (6, 50))
                                    if threshold <= total))
        if threshold <= 20:
            # Shield shops come with the town hall.
            if family == "Shields":
                return self.town_hall
            return free if threshold <= 10 else self.walls
        if threshold <= 50:
            return self.town_hall
        # Counts this high take the people of more than one island.
        if threshold <= 95:
            return self._all(self.keep, self.boats(2))
        return self._all(self.iron_keep, self.boats(3))

    def locations(self, milestones, lighthouses: bool, artifacts: bool) -> Dict[str, Rule]:
        """Every check in this slot except the goal, with its rule."""
        campaign = self.campaign
        rules: Dict[str, Rule] = {}
        for island, purchases in enumerate(campaign.gem_purchases, 1):
            rules.update(dict.fromkeys(purchases, self.gem_purchase(island)))
            rules[f"Island {island} Liberation"] = self._all(self.access(island), self.iron_keep)
            if lighthouses:
                # The dock portal has to be destroyed first.
                rules[f"Island {island} Lighthouse T1"] = self._all(self.access(island), self.keep)
        rules["Island 2 Dog"] = self.access(2)
        if artifacts:
            # Thor's and Loki's puzzles only take coins. Hel's takes the gear of a squad leader and shielded archers,
            # which reaching its island already covers.
            rules.update({name: self.access(island) for name, island in campaign.artifacts.items()})
            if "Horn of Portals" in campaign.artifacts:
                # Its pillars only take gems from a monarch riding the day-night horse.
                rules["Horn of Portals"] = self._all(self.gem_purchase(campaign.artifacts["Horn of Portals"]),
                                                     lambda state: state.has("Day-Night Horse Use", self.player))

        # These are counted across islands, so number N needs the island where the running total reaches N.
        for name, counts, extra in (
                ("Progressive Coin Chest", campaign.coin_chests, free),
                ("Progressive Coin Gem", campaign.gem_chests, free),
                ("Destroy Portal Progressive", campaign.portals, self.keep)):
            totals = list(accumulate(counts))
            for number in range(1, totals[-1] + 1):
                island = next(index for index, total in enumerate(totals, 1) if total >= number)
                rules[f"{name} {number}"] = self._all(self.access(island), extra)

        for family, thresholds in milestones.items():
            for threshold in thresholds:
                rules[f"{family} {threshold}"] = self.milestone(family, threshold)
        return rules
