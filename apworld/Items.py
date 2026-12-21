from BaseClasses import Item, ItemClassification

from .Cities import (
    CITIES,
    CITY_IDS,
    MODES,
    MODE_IDS,
    get_map_name
)


class MiniMotorwaysItem(Item):
    game = "Mini Motorways"


CITY_ITEM_BASE = 8800100
WEEKLY_ITEM_BASE = 8801000
FILLER_BASE = 8802000


item_table = {}

city_unlock_items = set()
weekly_reward_items = set()


def city_item_name(city):
    return f"Unlock {CITIES[city]}"


def weekly_item_name(city, mode):
    return (
        f"{get_map_name(city, mode)}"
        " - Progressive Weekly Rewards"
    )


def weekly_item_id(city, mode):
    return (
        WEEKLY_ITEM_BASE
        + CITY_IDS[city] * 10
        + MODE_IDS[mode]
    )


for city in CITIES:
    name = city_item_name(city)

    item_table[name] = (
        CITY_ITEM_BASE + CITY_IDS[city],
        ItemClassification.progression
    )

    city_unlock_items.add(name)

    for mode in MODES:
        name = weekly_item_name(city, mode)

        item_table[name] = (
            weekly_item_id(city, mode),
            ItemClassification.progression
        )

        weekly_reward_items.add(name)


item_table["Nothing"] = (
    FILLER_BASE,
    ItemClassification.filler
)


item_name_groups = {
    "City Unlocks": city_unlock_items,
    "Weekly Rewards": weekly_reward_items
}