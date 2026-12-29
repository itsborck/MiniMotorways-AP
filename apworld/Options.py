from dataclasses import dataclass

from Options import Choice, DefaultOnToggle, OptionDict, PerGameCommonOptions, Range, Toggle


class CityCount(Range):
    """Number of cities included in the randomizer."""
    display_name = "City Count"
    range_start = 1
    range_end = 28
    default = 28

class StartingCity(Choice):
    """
    Choose your starting city.

    Any selects a random starting city.
    """

    display_name = "Starting City"

    option_any = 0
    option_los_angeles = 1
    option_beijing = 2
    option_mexico_city = 3
    option_dar_es_salaam = 4
    option_moscow = 5
    option_tokyo = 6
    option_munich = 7
    option_manila = 8
    option_zurich = 9
    option_rio_de_janeiro = 10
    option_dubai = 11
    option_wellington = 12
    option_warsaw = 13
    option_chiang_mai = 14
    option_lisbon = 15
    option_busan = 16
    option_london = 17
    option_mumbai = 18
    option_new_york_city = 19
    option_reykjavik = 20
    option_vancouver = 21
    option_cairns = 22
    option_copenhagen = 23
    option_hong_kong = 24
    option_cape_town = 25
    option_istanbul = 26
    option_singapore = 27
    option_rome = 28

    default = 0


class StartingCityCount(Range):
    """
    Number of cities available at the start.

    Additional starting cities are selected randomly.
    """

    display_name = "Starting City Count"

    range_start = 1
    range_end = 28

    default = 1


class WeeklyChecks(Range):
    """
    Number of weekly locations available in each city.

    Completing a week sends a location check.
    """

    display_name = "Weekly Checks"

    range_start = 1
    range_end = 20

    default = 8


class StartingWeeklyRewards(Range):
    """
    Number of weekly upgrades initially unlocked
    for every selected city.
    """

    display_name = "Starting Weekly Rewards"

    range_start = 0
    range_end = 20

    default = 0


class VanillaUnlockChecks(DefaultOnToggle):
    """
    Adds score-based locations using the game's
    original city unlock requirements.

    Adds up to 27 additional locations.
    """

    display_name = "Vanilla Unlock Checks"


class RequiredMaps(Range):
    """
    Number of different cities required for victory.

    Zero requires all selected cities.
    """

    display_name = "Required Cities"

    range_start = 0
    range_end = 28

    default = 0


class NormalGoalScore(Range):
    """
    Number of trips required to complete a city.
    """

    display_name = "Goal Score"

    range_start = 100
    range_end = 10000

    default = 1000

class DeathLinkEnabled(Toggle):
    """
    When enabled, losing a city sends a DeathLink
    to other participating players.

    Receiving a DeathLink ends your current run.
    """

    display_name = "DeathLink"
    default = 0

class Traps(Toggle):
    """
    Enables trap items in the item pool.
    
    Traps replace eligible filler items.
    """

    display_name = "Traps"
    default = 0

class TrapPercentage(Range):
    """
    Percentage of available filler items replaced with traps.
    """

    display_name = "Trap Percentage"
    range_start = 0
    range_end = 100
    default = 15

class TrapWeights(OptionDict):
    """
    Relative likelihood of each trap.

    Set a weight to 0 to disable a trap.
    Weights do not need to total 100.
    """

    display_name = "Trap Weights"
    default = {
        "road_shortage": 60,
        "budget_cuts": 40,
    }

@dataclass
class MotorwaysOptions(PerGameCommonOptions):
    city_count: CityCount
    starting_city: StartingCity
    starting_city_count: StartingCityCount
    weekly_checks: WeeklyChecks
    starting_weekly_rewards: StartingWeeklyRewards
    vanilla_unlock_checks: VanillaUnlockChecks
    required_maps: RequiredMaps
    normal_goal_score: NormalGoalScore
    death_link: DeathLinkEnabled
    traps: Traps
    trap_percentage: TrapPercentage
    trap_weights: TrapWeights