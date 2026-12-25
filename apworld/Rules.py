from worlds.generic.Rules import set_rule

from .Cities import get_map_name
from .Items import weekly_item_name
from .Locations import VANILLA_REQUIREMENTS, weekly_location_name, vanilla_location_name

# Estimated weekly rewards needed to reach
# each vanilla score requirement.

SCORE_REWARD_REQUIREMENTS = {200: 2, 250: 3, 300: 3, 350: 4, 400: 4}


def required_copies(world, count):
    """Never require the optional last reward for a city."""
    limit = min(count, world.weekly_checks - 1)
    return max(0, limit - world.options.starting_weekly_rewards.value)


def set_rules(world):
    player = world.player
    for city in world.selected_cities:
        reward = weekly_item_name(city, "normal")
        for name, threshold in thresholds(world, city):
            count = required_copies(world, threshold)
            if count:
                location = world.multiworld.get_location(name, player)
                set_rule(
                    location, lambda state, item=reward, n=count: state.has(item, player, n)
                )
    world.multiworld.completion_condition[player] = lambda state: can_complete_goal(
        world, state
    )


def thresholds(world, city):
    for week in range(1, world.weekly_checks + 1):
        yield weekly_location_name(city, "normal", week), week - 1
    if world.options.vanilla_unlock_checks.value:
        for score in VANILLA_REQUIREMENTS.get(city, ()):
            yield vanilla_location_name(city, score), SCORE_REWARD_REQUIREMENTS[score]


def can_complete_goal(world, state):
    player = world.player
    completed_cities = 0
    required_rewards = required_copies(world, world.weekly_checks - 1)
    for city in world.selected_cities:
        region = get_map_name(city, "normal")
        if not state.can_reach(region, "Region", player):
            continue
        reward = weekly_item_name(city, "normal")
        if required_rewards > 0:
            if not state.has(reward, player, required_rewards):
                continue
        completed_cities += 1
        if completed_cities >= world.required_maps:
            return True
    return False