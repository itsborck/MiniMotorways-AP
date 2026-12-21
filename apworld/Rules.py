from worlds.generic.Rules import set_rule

from .Cities import get_map_name

from .Items import weekly_item_name

from .Locations import (
    VANILLA_REQUIREMENTS,
    weekly_location_name,
    vanilla_location_name
)


# Estimated weekly rewards needed to reach
# each vanilla score requirement.

SCORE_REWARD_REQUIREMENTS = {
    200: 2,
    250: 3,
    300: 3,
    350: 4,
    400: 4
}


def set_rules(world):

    player = world.player

    multiworld = world.multiworld

    starting_rewards = (
        world.options.starting_weekly_rewards.value
    )

    for city in world.selected_cities:

        reward = weekly_item_name(
            city,
            "normal"
        )

        # Weekly progression rules

        for week in range(
            1,
            world.weekly_checks + 1
        ):

            location = multiworld.get_location(
                weekly_location_name(
                    city,
                    "normal",
                    week
                ),
                player
            )

            required_rewards = max(
                0,
                week - 1 - starting_rewards
            )

            if required_rewards > 0:

                set_rule(
                    location,
                    lambda state,
                    item=reward,
                    count=required_rewards:
                        state.has(
                            item,
                            player,
                            count
                        )
                )

        # Vanilla score requirements

        if world.options.vanilla_unlock_checks.value:

            scores = VANILLA_REQUIREMENTS.get(
                city,
                []
            )

            for score in scores:

                location = multiworld.get_location(
                    vanilla_location_name(
                        city,
                        score
                    ),
                    player
                )

                estimated_rewards = (
                    SCORE_REWARD_REQUIREMENTS[score]
                )

                required_rewards = max(
                    0,
                    min(
                        estimated_rewards,
                        world.weekly_checks - 1
                    ) - starting_rewards
                )

                if required_rewards > 0:

                    set_rule(
                        location,
                        lambda state,
                        item=reward,
                        count=required_rewards:
                            state.has(
                                item,
                                player,
                                count
                            )
                    )

    # Victory condition

    multiworld.completion_condition[player] = (
        lambda state: can_complete_goal(
            world,
            state
        )
    )


def can_complete_goal(world, state):

    player = world.player

    completed_cities = 0

    starting_rewards = (
        world.options.starting_weekly_rewards.value
    )

    required_rewards = max(
        0,
        world.weekly_checks - 1 - starting_rewards
    )

    for city in world.selected_cities:

        region = get_map_name(
            city,
            "normal"
        )

        if not state.can_reach(
            region,
            "Region",
            player
        ):
            continue

        reward = weekly_item_name(
            city,
            "normal"
        )

        if required_rewards > 0:

            if not state.has(
                reward,
                player,
                required_rewards
            ):
                continue

        completed_cities += 1

        if completed_cities >= world.required_maps:
            return True

    return False