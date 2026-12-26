from BaseClasses import Item


class KTCItem(Item):
    game: str = "Kingdom Two Crowns"


# 755178 was "Progressive Castle Unlock T7". The town center has only six upgrades, so it did nothing.
CASTLE_TIERS = 6

item_table = {
    # Progressive Castle Unlock (items)
    "Progressive Castle Unlock T1": 755091,
    "Progressive Castle Unlock T2": 755092,
    "Progressive Castle Unlock T3": 755093,
    "Progressive Castle Unlock T4": 755094,
    "Progressive Castle Unlock T5": 755095,
    "Progressive Castle Unlock T6": 755179,

    # Hermit Use
    "Hermit Ballista Use": 755097,
    "Hermit Bakery Use": 755099,
    "Hermit Horn Use": 755101,
    "Hermit Stable Use": 755103,
    "Hermit Warrior Use": 755105,
    "Hermit Fire Tower Use": 755400,
    "Hermit Berserker Use": 755401,

    # Mounts Use
    "Bear Use": 755150,
    "Stag Use": 755151,
    "Lizard Use": 755152,
    "Unicorn Use": 755153,
    "Warhorse P1 Use": 755155,
    "Griffin P1 Use": 755157,
    "Draft Horse Use": 755159,
    "Blue Wolf Use": 755165,
    "Gamigin Use": 755402,
    "Golem Use": 755403,
    "Beetle Use": 755404,
    "Day-Night Horse Use": 755405,
    "Cat Chariot Use": 755406,
    "Sleipnir Use": 755407,
    "Water Horse Use": 755408,
    "Golden Boar Use": 755409,

    # Status Use
    "Archery Use": 755167,
    "Scythe Use": 755168,
    "Building Use": 755169,
    "Knights Use": 755170,

    # Tech Use (Norse Lands: basic and advanced wood)
    "Stone Technology": 755175,
    "Iron Technology": 755176,

    # Boat locks: each lets the player sail to that island
    **{f"Island {island} Boat": 755408 + island for island in range(2, 7)},
    # Wall lock: lets the player build walls at all
    "Basic Walls": 755415,

    "Single Gold Coin": 755303,
    "Gold Pouch": 755300,
    "Gem Pack": 755301,
    "Victory": 755302,
}
