from typing import Dict, List

from BaseClasses import Location

from .Campaigns import Campaign


class KTCLocation(Location):
    game: str = "Kingdom Two Crowns"


# IDs 755180-755270 are reserved for the first nine milestone families, 755340-755353 for Shields and
# 755360-755369 for Trees. LATER_MILESTONE_IDS were added after those. Keep this order synchronized with
# Plugin.MilestoneFamilies and TreeTracker in the mod. IDs are assigned by position.
MILESTONES = {
    "Residents": [5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150],
    "Archers": [5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150],
    "Workers": [5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150],
    "Basic Knights": [1, 2, 4, 8, 12, 20],
    "Iron Knights": [1, 2, 4, 8, 12, 20],
    "Farmers": [2, 4, 6, 8, 12, 16, 20, 30, 40, 50, 65, 75],
    "Pikemen": [5, 10, 15, 20, 30, 40, 50, 65, 75],
    "Catapults": [1, 2, 4, 6, 8, 10],
    "Treasury": [5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150,
                 200, 250, 300, 400, 500, 650, 800, 1000],
    "Shields": [5, 10, 15, 20, 30, 40, 50, 65, 80, 95, 100, 115, 135, 150],
    # Trees felled in total, over every island and reign.
    "Trees": [10, 25, 50, 75, 100, 150, 200, 250, 300, 400],
    # Archer towers standing, over every island.
    "Towers": [2, 4, 6, 8, 12, 16, 20, 25, 30, 40, 50],
}
LATER_MILESTONE_IDS = {
    "Catapults 8": 755370,
    **{f"Treasury {coins}": 755371 + i for i, coins in enumerate([200, 250, 300, 400, 500, 650, 800, 1000])},
    **{f"Farmers {farmers}": 755379 + i for i, farmers in enumerate([2, 4, 6, 8, 12, 16])},
    **{f"Towers {towers}": 755389 + i for i, towers in enumerate(MILESTONES["Towers"])},
}
MILESTONE_OPTIONS = {
    "Residents": "population_checks",
    "Archers": "archer_checks",
    "Workers": "worker_checks",
    "Basic Knights": "basic_knight_checks",
    "Iron Knights": "iron_knight_checks",
    "Farmers": "farmer_checks",
    "Pikemen": "pikeman_checks",
    "Catapults": "catapult_checks",
    "Treasury": "treasury_checks",
    "Shields": "shield_checks",
    "Trees": "tree_checks",
    "Towers": "tower_checks",
}
PEOPLE_FAMILIES = {"Residents", "Archers", "Workers", "Farmers", "Pikemen", "Shields"}
KNIGHT_FAMILIES = {"Basic Knights", "Iron Knights"}
CATAPULTS_PER_ISLAND = 2
# Four from the town center plus three brought by boat.
MAX_KNIGHTS_WITHOUT_TOWERS = 7

GOAL_LOCATION = "Archipelago Goal"

location_table = {
    # Progressive Portals (24-28 exist only in Norse Lands)
    **{f"Destroy Portal Progressive {i}": 755066 + i for i in range(1, 24)},
    **{f"Destroy Portal Progressive {i}": 755310 + i - 24 for i in range(24, 29)},

    # Hermit Unlock
    "Hermit Ballista Unlock": 755096,
    "Hermit Bakery Unlock": 755098,
    "Hermit Horn Unlock": 755100,
    "Hermit Stable Unlock": 755102,
    "Hermit Warrior Unlock": 755104,
    "Hermit Fire Tower Unlock": 755320,
    "Hermit Berserker Unlock": 755321,

    # Islands
    "Island 1 Liberation": 755106,
    "Island 2 Liberation": 755110,
    "Island 3 Liberation": 755117,
    "Island 4 Liberation": 755124,
    "Island 5 Liberation": 755129,
    "Island 6 Liberation": 755322,
    "Island 2 Dog": 755116,

    # Chests, counted in the order they are opened (coin chests 10-12 exist only in Norse Lands)
    "Progressive Coin Chest 1": 755107,
    "Progressive Coin Chest 2": 755108,
    "Progressive Coin Chest 3": 755109,
    "Progressive Coin Chest 4": 755111,
    "Progressive Coin Chest 5": 755112,
    "Progressive Coin Chest 6": 755118,
    "Progressive Coin Chest 7": 755119,
    "Progressive Coin Chest 8": 755120,
    "Progressive Coin Chest 9": 755125,
    "Progressive Coin Chest 10": 755323,
    "Progressive Coin Chest 11": 755324,
    "Progressive Coin Chest 12": 755325,
    "Progressive Coin Gem 1": 755113,
    "Progressive Coin Gem 2": 755114,
    "Progressive Coin Gem 3": 755115,
    "Progressive Coin Gem 4": 755121,
    "Progressive Coin Gem 5": 755122,
    "Progressive Coin Gem 6": 755123,
    "Progressive Coin Gem 7": 755126,
    "Progressive Coin Gem 8": 755127,
    "Progressive Coin Gem 9": 755128,
    "Progressive Coin Gem 10": 755130,
    "Progressive Coin Gem 11": 755131,
    "Progressive Coin Gem 12": 755132,

    # Mount Unlocks
    "Bear Unlocks": 755133,
    "Stag Unlocks": 755134,
    "Lizard Unlocks": 755135,
    "Unicorn Unlocks": 755136,
    "Warhorse P1 Unlocks": 755138,
    "Griffin P1 Unlocks": 755140,
    "Draft Horse Unlocks": 755142,
    "Blue Wolf Unlocks": 755148,
    "Gamigin Unlocks": 755330,
    "Golem Unlocks": 755331,
    "Beetle Unlocks": 755332,
    "Day-Night Horse Unlocks": 755333,
    "Cat Chariot Unlocks": 755334,
    "Sleipnir Unlocks": 755335,
    "Water Horse Unlocks": 755336,
    "Golden Boar Unlocks": 755337,

    # Status Unlocks
    "Archery Unlocks": 755171,
    "Scythe Unlocks": 755172,
    "Building Unlocks": 755173,
    "Knights Unlocks": 755174,

    # One check per island for the first lighthouse tier (285 is island 6)
    **{f"Island {i} Lighthouse T1": 755279 + i for i in range(1, 7)},

    # Norse Lands puzzle rewards
    "Horn of Portals": 755385,
    "Thor's Hammer": 755386,
    "Hel's Trophy": 755387,
    "Loki's Staff": 755388,

    # The selected objective is tracked as one Archipelago event location.
    GOAL_LOCATION: 755290,
}

_next_id = 755179
for _family, _thresholds in MILESTONES.items():
    if _family == "Shields":
        assert _next_id == 755270
        _next_id = 755339
    elif _family == "Farmers":
        _next_id += 3  # Used by the former Farmers 5, 10 and 15.
    elif _family == "Trees":
        assert _next_id == 755353
        _next_id = 755359
    for _threshold in _thresholds:
        _name = f"{_family} {_threshold}"
        if _name in LATER_MILESTONE_IDS:
            location_table[_name] = LATER_MILESTONE_IDS[_name]
            continue
        _next_id += 1
        location_table[_name] = _next_id
assert _next_id == 755369


def enabled_milestones(campaign: Campaign, options) -> Dict[str, List[int]]:
    """The milestone thresholds this slot gets, after campaign limits and player options."""
    result = {}
    for family, thresholds in MILESTONES.items():
        if family in campaign.missing_milestones or not getattr(options, MILESTONE_OPTIONS[family]).value:
            continue
        limit = max(thresholds)
        if family in PEOPLE_FAMILIES:
            limit = options.max_people_milestone.value
        elif family == "Treasury":
            limit = options.max_treasury_milestone.value
        elif family == "Trees":
            limit = options.max_trees_milestone.value
        elif family == "Towers":
            limit = min(options.max_towers_milestone.value, campaign.tower_limit)
        elif family == "Catapults":
            limit = CATAPULTS_PER_ISLAND * campaign.islands
        elif family in KNIGHT_FAMILIES and not campaign.has_warrior_hermit:
            limit = MAX_KNIGHTS_WITHOUT_TOWERS
        result[family] = [threshold for threshold in thresholds if threshold <= limit]
    return result
