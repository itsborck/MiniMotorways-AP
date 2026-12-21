from BaseClasses import Location

from .Cities import (
    CITIES,
    CITY_IDS,
    get_map_name
)


class MiniMotorwaysLocation(Location):
    game = "Mini Motorways"


# Location ID ranges

WEEKLY_LOCATION_BASE = 8810000
VANILLA_SCORE_BASE = 8850000

MAX_WEEKS = 20


# Vanilla city unlock requirements

VANILLA_REQUIREMENTS = {
    "LosAngeles": [200],
    "Beijing": [200],
    "Tokyo": [200],
    "DarEsSalaam": [200],
    "London": [200, 300],

    "Mumbai": [400],

    "Moscow": [250],
    "Munich": [250],
    "Zurich": [250],
    "Manila": [250],
    "RioDeJaneiro": [250],

    "Dubai": [300],
    "MexicoCity": [300],
    "Wellington": [300],
    "Warsaw": [300],
    "ChiangMai": [300],

    "Lisbon": [350],
    "Busan": [350],
    "Reykjavik": [350],
    "Vancouver": [350],
    "Cairns": [350],

    "Copenhagen": [400],
    "HongKong": [400],
    "CapeTown": [400],
    "Istanbul": [400],
    "Singapore": [400]
}


# Location tables

location_table = {}

weekly_locations = set()

vanilla_locations = set()


# Weekly locations

def weekly_location_name(city, mode, week):
    return (
        f"{get_map_name(city, mode)}"
        f" - Complete Week {week}"
    )


def weekly_location_id(city, mode, week):
    if mode != "normal":
        raise ValueError(
            f"Unsupported mode: {mode}"
        )

    return (
        WEEKLY_LOCATION_BASE
        + CITY_IDS[city] * 500
        + week - 1
    )


# Vanilla score locations

def vanilla_location_name(city, score):
    return f"{CITIES[city]} - {score} Trips"


def vanilla_location_id(city, score):
    return (
        VANILLA_SCORE_BASE
        + CITY_IDS[city] * 1000
        + score
    )


# Register weekly locations

for city in CITIES:

    for week in range(1, MAX_WEEKS + 1):

        name = weekly_location_name(
            city,
            "normal",
            week
        )

        location_table[name] = weekly_location_id(
            city,
            "normal",
            week
        )

        weekly_locations.add(name)


# Register vanilla score locations

for city, scores in VANILLA_REQUIREMENTS.items():

    for score in scores:

        name = vanilla_location_name(
            city,
            score
        )

        location_table[name] = vanilla_location_id(
            city,
            score
        )

        vanilla_locations.add(name)


# Archipelago location groups

location_name_groups = {
    "Weekly Checks": weekly_locations,
    "Vanilla Unlock Checks": vanilla_locations
}