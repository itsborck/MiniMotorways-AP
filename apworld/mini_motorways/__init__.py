from BaseClasses import Region, ItemClassification
from worlds.AutoWorld import World

from .Items import (
    MiniMotorwaysItem,
    item_table,
    item_pool
)

from .Locations import (
    MiniMotorwaysLocation,
    location_table,
    score_thresholds
)

from .Options import MiniMotorwaysOptions


class MiniMotorwaysWorld(World):
    """Build roads, connect destinations and complete trips."""

    game = "Mini Motorways"

    options_dataclass = MiniMotorwaysOptions

    options: MiniMotorwaysOptions

    item_name_to_id = {
        name: data[0]
        for name, data in item_table.items()
    }

    location_name_to_id = location_table

    def create_item(self, name):
        code, classification = item_table[name]

        return MiniMotorwaysItem(
            name,
            classification,
            code,
            self.player
        )

    def get_filler_item_name(self):
        return "10 Road Tiles"

    def create_regions(self):
        menu = Region(
            "Menu",
            self.player,
            self.multiworld
        )

        los_angeles = Region(
            "Los Angeles",
            self.player,
            self.multiworld
        )

        self.multiworld.regions.extend([
            menu,
            los_angeles
        ])

        menu.connect(los_angeles)

        for name, code in location_table.items():
            location = MiniMotorwaysLocation(
                self.player,
                name,
                code,
                los_angeles
            )

            los_angeles.locations.append(location)

        victory_location = MiniMotorwaysLocation(
            self.player,
            "Victory",
            None,
            los_angeles
        )

        victory_item = MiniMotorwaysItem(
            "Victory",
            ItemClassification.progression,
            None,
            self.player
        )

        victory_location.place_locked_item(
            victory_item
        )

        los_angeles.locations.append(
            victory_location
        )

    def create_items(self):
        pool = []

        for name, quantity in item_pool.items():
            for _ in range(quantity):
                pool.append(self.create_item(name))

        self.multiworld.itempool.extend(pool)

    def set_rules(self):
        self.multiworld.completion_condition[
            self.player
        ] = lambda state: state.has(
            "Victory",
            self.player
        )

    def fill_slot_data(self):
        return {
            "goal_score": self.options.goal_score.value,
            "score_thresholds": score_thresholds,
            "starting_city": "LosAngeles"
        }