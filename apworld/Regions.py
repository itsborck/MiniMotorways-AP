from BaseClasses import Region

from .Cities import get_map_name
from .Items import city_item_name
from .Locations import (
    MiniMotorwaysLocation,
    weekly_location_name,
    weekly_location_id,
    vanilla_location_name,
    vanilla_location_id,
    VANILLA_REQUIREMENTS,
)


def create_regions(world):
    multiworld = world.multiworld
    player = world.player

    # Main menu
    menu = Region("Menu", player, multiworld)
    multiworld.regions.append(menu)

    # City regions
    for city in world.selected_cities:
        mode = "normal"
        region = Region(get_map_name(city, mode), player, multiworld)
        multiworld.regions.append(region)

        # Starting cities are immediately accessible.
        if city in world.starting_cities:
            menu.connect(region)
        else:
            unlock_item = city_item_name(city)
            menu.connect(region, rule=lambda state, item=unlock_item: state.has(item, player))
        for name, location_id in city_locations(world, city):
            region.locations.append(MiniMotorwaysLocation(player, name, location_id, region))


def city_locations(world, city):
    for week in range(1, world.weekly_checks + 1):
        yield weekly_location_name(city, "normal", week), weekly_location_id(
            city, "normal", week
        )
    if world.options.vanilla_unlock_checks.value:
        for score in VANILLA_REQUIREMENTS.get(city, ()):
            yield vanilla_location_name(city, score), vanilla_location_id(city, score)
