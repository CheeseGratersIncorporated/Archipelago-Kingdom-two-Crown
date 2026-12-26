from BaseClasses import CollectionState, ItemClassification
from worlds.AutoWorld import WebWorld, World

from .Campaigns import CAMPAIGNS, GUARANTEED_GEM_PACKS, use_item_name
from .Items import CASTLE_TIERS, KTCItem, item_table
from .Locations import GOAL_LOCATION, MILESTONE_OPTIONS, enabled_milestones, location_table
from .Options import Goal, KingdomTwoCrownsOptions
from .Regions import create_regions
from .Rules import IRON, STONE, WALLS, KTCRules


class KingdomTwoCrownsWeb(WebWorld):
    pass


class KingdomTwoCrownsWorld(World):
    game = "Kingdom Two Crowns"
    topology_present = True
    item_name_to_id = item_table
    location_name_to_id = location_table
    web = KingdomTwoCrownsWeb()
    options_dataclass = KingdomTwoCrownsOptions
    options: KingdomTwoCrownsOptions

    LIGHTHOUSE_GOALS = (Goal.option_build_all_lighthouses, Goal.option_build_lighthouses)

    def generate_early(self):
        if self.options.goal.value in self.LIGHTHOUSE_GOALS and not self.options.lighthouse_checks.value:
            raise ValueError("Lighthouse goals require Lighthouse Checks to be enabled.")

        self.campaign = CAMPAIGNS[self.options.campaign.value]
        self.milestones = enabled_milestones(self.campaign, self.options)
        self.rules = KTCRules(self.player, self.campaign, bool(self.options.boat_locks.value),
                              bool(self.options.wall_lock.value))
        self.location_rules = self.rules.locations(self.milestones, bool(self.options.lighthouse_checks.value),
                                                   bool(self.options.artifact_checks.value))

        self.goal_islands = min(self.options.goal_island_count.value, self.campaign.islands)
        if self.options.goal.value in (Goal.option_liberate_all_islands, Goal.option_build_all_lighthouses):
            self.goal_islands = self.campaign.islands
        self.goal_portals = min(self.options.goal_portal_count.value, sum(self.campaign.portals))

    def create_regions(self):
        create_regions(self, [*self.location_rules, GOAL_LOCATION])

    def set_rules(self):
        for name, rule in self.location_rules.items():
            self.get_location(name).access_rule = rule
        self.get_location(GOAL_LOCATION).access_rule = self.goal_rule
        self.multiworld.completion_condition[self.player] = lambda state: state.has("Victory", self.player)

    def goal_rule(self, state):
        goal = self.options.goal.value
        if goal == Goal.option_destroy_small_portals:
            return self.location_rules[f"Destroy Portal Progressive {self.goal_portals}"](state)
        kind = "Lighthouse T1" if goal in self.LIGHTHOUSE_GOALS else "Liberation"
        done = sum(self.location_rules[f"Island {island} {kind}"](state)
                   for island in range(1, self.campaign.islands + 1))
        return done >= self.goal_islands

    def create_item(self, name: str) -> KTCItem:
        if name.startswith("Progressive Castle") or name.endswith(" Boat") or name in (STONE, IRON, WALLS, "Hermit Warrior Use",
                                                                  "Day-Night Horse Use", "Gem Pack", "Victory"):
            classification = ItemClassification.progression
        elif name.endswith(" Use"):
            classification = ItemClassification.useful
        else:
            classification = ItemClassification.filler
        return KTCItem(name, classification, item_table[name], self.player)

    def get_filler_item_name(self) -> str:
        return "Single Gold Coin"

    def create_items(self):
        names = [f"Progressive Castle Unlock T{tier}" for tier in range(1, CASTLE_TIERS + 1)]
        names += [STONE, IRON]
        names += [use_item_name(purchase) for purchases in self.campaign.gem_purchases for purchase in purchases]
        locks = []
        if self.options.wall_lock.value:
            locks.append(WALLS)
        if self.options.boat_locks.value:
            locks += [f"Island {island} Boat" for island in range(2, self.campaign.islands + 1)]
        # Leaving island 1 takes three castle upgrades and these, which all need somewhere to be. With few checks
        # open at the start, the player gets them right away.
        start = CollectionState(self.multiworld)
        early = [name for name in (WALLS, "Island 2 Boat") if name in locks]
        while early and sum(rule(start) for rule in self.location_rules.values()) < 4 + 2 * len(early):
            item = self.create_item(early.pop(0))
            locks.remove(item.name)
            self.multiworld.push_precollected(item)
            start.collect(item, True)
        names += locks
        names += ["Gem Pack"] * (GUARANTEED_GEM_PACKS + self.options.extra_gem_pack_count.value)

        spots = len(self.location_rules) - len(names)
        pouches = min(self.options.gold_pouch_count.value, spots)
        names += ["Gold Pouch"] * pouches
        names += [self.get_filler_item_name()] * (spots - pouches)
        self.multiworld.itempool += [self.create_item(name) for name in names]

        self.get_location(GOAL_LOCATION).place_locked_item(self.create_item("Victory"))

    def fill_slot_data(self):
        data = {
            "campaign": self.options.campaign.value,
            "island_count": self.campaign.islands,
            "coin_chest_count": sum(self.campaign.coin_chests),
            "gem_chest_count": sum(self.campaign.gem_chests),
            "portal_count": sum(self.campaign.portals),
            "goal": self.options.goal.value,
            "goal_island_count": self.goal_islands,
            "goal_portal_count": self.goal_portals,
            "deathlink_mode": self.options.deathlink_mode.value,
            "boat_locks": self.options.boat_locks.value,
            "wall_lock": self.options.wall_lock.value,
            "lighthouse_checks": self.options.lighthouse_checks.value,
        }
        # The highest threshold in use per milestone family; 0 means the family is off.
        data.update({option: max(self.milestones.get(family, []), default=0)
                     for family, option in MILESTONE_OPTIONS.items()})
        return data
