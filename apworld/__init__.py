from worlds.AutoWorld import World

from .Cities import (
    CITIES,
    CITY_IDS
)

from .Items import (
    MiniMotorwaysItem,
    item_table,
    city_item_name,
    weekly_item_name
)

from .Locations import (
    location_table,
    location_name_groups,
    VANILLA_REQUIREMENTS,
    vanilla_location_id
)

from .Options import MotorwaysOptions

from .Regions import create_regions

from .Rules import set_rules


# Only expose Normal mode items to Archipelago.

CITY_ITEMS = {
    city_item_name(city)
    for city in CITIES
}

WEEKLY_ITEMS = {
    weekly_item_name(city, "normal")
    for city in CITIES
}

AVAILABLE_ITEMS = (
    CITY_ITEMS
    | WEEKLY_ITEMS
    | {"Nothing"}
)


class MotorwaysWorld(World):
    """
    Unlock cities, collect progressive weekly
    upgrades, and build successful road networks
    around the world.
    """

    game = "Mini Motorways"

    options_dataclass = MotorwaysOptions
    options: MotorwaysOptions

    item_name_to_id = {
        name: item_table[name][0]
        for name in AVAILABLE_ITEMS
    }

    location_name_to_id = location_table

    item_name_groups = {
        "City Unlocks": CITY_ITEMS,
        "Weekly Rewards": WEEKLY_ITEMS
    }

    location_name_groups = location_name_groups

    def generate_early(self):

        options = self.options

        all_cities = list(CITIES)

        city_count = options.city_count.value

        starting_count = (
            options.starting_city_count.value
        )

        starting_rewards = (
            options.starting_weekly_rewards.value
        )

        self.weekly_checks = (
            options.weekly_checks.value
        )

        self.enabled_modes = ["normal"]

        # Validate options

        if starting_count > city_count:

            raise ValueError(
                "Starting city count cannot exceed "
                "the selected city count."
            )

        if starting_rewards > self.weekly_checks:

            raise ValueError(
                "Starting weekly rewards cannot "
                "exceed weekly checks."
            )

        # Select starting city

        starting_choice = (
            options.starting_city.value
        )

        if starting_choice == 0:

            first_city = self.random.choice(
                all_cities
            )

        else:

            first_city = all_cities[
                starting_choice - 1
            ]

        # Select remaining cities

        remaining_cities = [
            city
            for city in all_cities
            if city != first_city
        ]

        self.selected_cities = [
            first_city
        ] + self.random.sample(
            remaining_cities,
            city_count - 1
        )

        self.starting_cities = (
            self.selected_cities[:starting_count]
        )

        # Victory requirements

        requested_maps = options.required_maps.value

        maximum_maps = len(self.selected_cities)

        if requested_maps == 0:

            self.required_maps = maximum_maps

        else:

            self.required_maps = requested_maps

        if self.required_maps > maximum_maps:

            raise ValueError(
                f"Required cities is "
                f"{self.required_maps}, "
                f"but only {maximum_maps} "
                f"cities are included."
            )

    def create_regions(self):

        create_regions(self)

    def create_item(self, name):

        item_id, classification = item_table[name]

        return MiniMotorwaysItem(
            name,
            classification,
            item_id,
            self.player
        )

    def get_filler_item_name(self):

        return "Nothing"

    def create_items(self):

        pool = []

        starting_rewards = (
            self.options.starting_weekly_rewards.value
        )

        # City unlock items

        for city in self.selected_cities:

            if city in self.starting_cities:
                continue

            pool.append(
                city_item_name(city)
            )

        # Required progressive weekly rewards

        rewards_per_city = max(
            0,
            self.weekly_checks
            - 1
            - starting_rewards
        )

        for city in self.selected_cities:

            reward = weekly_item_name(
                city,
                "normal"
            )

            pool.extend(
                [reward] * rewards_per_city
            )

        # Calculate available locations

        location_count = len(
            self.multiworld.get_unfilled_locations(
                self.player
            )
        )

        if len(pool) > location_count:

            raise ValueError(
                f"Mini Motorways has "
                f"{len(pool)} items but only "
                f"{location_count} locations."
            )

        # Add final weekly rewards where space permits.

        remaining = location_count - len(pool)

        if starting_rewards < self.weekly_checks:

            extra_rewards = [
                weekly_item_name(
                    city,
                    "normal"
                )
                for city in self.selected_cities
            ]

            self.random.shuffle(extra_rewards)

            pool.extend(
                extra_rewards[:remaining]
            )

        # Fill unused locations

        while len(pool) < location_count:

            pool.append(
                self.get_filler_item_name()
            )

        self.multiworld.itempool.extend(
            self.create_item(name)
            for name in pool
        )

    def set_rules(self):

        set_rules(self)

    def fill_slot_data(self):

        options = self.options

        vanilla_checks = {}

        # Send vanilla score checks to the client.

        if options.vanilla_unlock_checks.value:

            for city in self.selected_cities:

                scores = VANILLA_REQUIREMENTS.get(
                    city,
                    []
                )

                if not scores:
                    continue

                vanilla_checks[city] = [
                    {
                        "score": score,
                        "location": vanilla_location_id(
                            city,
                            score
                        )
                    }
                    for score in scores
                ]

        return {
            "progression_version": 1,

            "cities": self.selected_cities,

            "city_ids": {
                city: CITY_IDS[city]
                for city in self.selected_cities
            },

            "starting_cities": self.starting_cities,

            "enabled_modes": self.enabled_modes,

            "weekly_checks": self.weekly_checks,

            "starting_weekly_rewards":
                options.starting_weekly_rewards.value,

            "vanilla_unlock_checks":
                bool(options.vanilla_unlock_checks.value),

            "vanilla_locations": vanilla_checks,

            "goal_type": 0,

            "required_maps": self.required_maps,

            "goal_scores": {
                "normal":
                    options.normal_goal_score.value
            }
        }