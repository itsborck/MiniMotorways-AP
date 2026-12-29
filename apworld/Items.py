from BaseClasses import Item, ItemClassification

from .Cities import CITIES, CITY_IDS, MODE_IDS, MODES, get_map_name


class MiniMotorwaysItem(Item):
    game = "Mini Motorways"


CITY_ITEM_BASE = 8800100
WEEKLY_ITEM_BASE = 8801000
FILLER_BASE = 8802000


item_table = {}

city_unlock_items = set()
weekly_reward_items = set()


# Filler item name: (ID offset, weight)
FILLER_ITEMS = {
    "5 Road Tiles": (1, 35),
    "10 Road Tiles": (2, 20),
    "Traffic Light": (3, 15),
    "Roundabout": (4, 12),
    "Bridge": (5, 8),
    "Tunnel": (6, 5),
    "Motorway": (7, 5),
}

#Trap items
TRAP_ITEMS = {
    "Road Shortage": 8803001,
    "Budget Cuts": 8803002,
}


def city_item_name(city):
    return f"Unlock {CITIES[city]}"


def weekly_item_name(city, mode):
    return f"{get_map_name(city, mode)} - Progressive Weekly Rewards"


def weekly_item_id(city, mode):
    return WEEKLY_ITEM_BASE + CITY_IDS[city] * 10 + MODE_IDS[mode]


# City unlocks and weekly rewards
for city in CITIES:
    name = city_item_name(city)
    item_table[name] = (CITY_ITEM_BASE + CITY_IDS[city], ItemClassification.progression)
    city_unlock_items.add(name)
    for mode in MODES:
        name = weekly_item_name(city, mode)
        item_table[name] = (weekly_item_id(city, mode), ItemClassification.progression)
        weekly_reward_items.add(name)


# Consumable filler items
for name, (offset, weight) in FILLER_ITEMS.items():
    item_table[name] = (FILLER_BASE + offset, ItemClassification.filler)

# Trap items
for name, item_id in TRAP_ITEMS.items():
    item_table[name] = (item_id, ItemClassification.trap)


item_name_groups = {
    "City Unlocks": city_unlock_items,
    "Weekly Rewards": weekly_reward_items,
    "Filler Items": set(FILLER_ITEMS),
    "Trap Items": set(TRAP_ITEMS),
}