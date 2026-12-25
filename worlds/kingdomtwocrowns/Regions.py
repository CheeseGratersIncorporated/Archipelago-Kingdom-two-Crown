from typing import Iterable

from BaseClasses import Region

from .Locations import KTCLocation, location_table


def create_regions(world, location_names: Iterable[str]) -> None:
    menu = Region("Menu", world.player, world.multiworld, "Kingdom Two Crowns")
    menu.locations += [KTCLocation(world.player, name, location_table[name], menu) for name in location_names]
    world.multiworld.regions.append(menu)
