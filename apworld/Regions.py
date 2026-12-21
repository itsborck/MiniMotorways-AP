from BaseClasses import Region

from .Cities import get_map_name

from .Items import city_item_name

from .Locations import (
    MiniMotorwaysLocation,
    weekly_location_name,
    weekly_location_id,
    vanilla_location_name,
    vanilla_location_id,
    VANILLA_REQUIREMENTS
)


def create_regions(world):

    multiworld = world.multiworld
    player = world.player

    # Main menu

    menu = Region(
        "Menu",
        player,
        multiworld
    )

    multiworld.regions.append(menu)

    # City regions

    for city in world.selected_cities:

        mode = "normal"

        region = Region(
            get_map_name(city, mode),
            player,
            multiworld
        )

        multiworld.regions.append(region)

        # Starting cities are immediately accessible.

        if city in world.starting_cities:

            menu.connect(region)

        else:

            unlock_item = city_item_name(city)

            menu.connect(
                region,
                rule=lambda state, item=unlock_item:
                    state.has(item, player)
            )

        # Weekly checks

        for week in range(
            1,
            world.weekly_checks + 1
        ):

            name = weekly_location_name(
                city,
                mode,
                week
            )

            location_id = weekly_location_id(
                city,
                mode,
                week
            )

            location = MiniMotorwaysLocation(
                player,
                name,
                location_id,
                region
            )

            region.locations.append(location)

        # Vanilla score checks

        if world.options.vanilla_unlock_checks.value:

            scores = VANILLA_REQUIREMENTS.get(
                city,
                []
            )

            for score in scores:

                name = vanilla_location_name(
                    city,
                    score
                )

                location_id = vanilla_location_id(
                    city,
                    score
                )

                location = MiniMotorwaysLocation(
                    player,
                    name,
                    location_id,
                    region
                )

                region.locations.append(location)