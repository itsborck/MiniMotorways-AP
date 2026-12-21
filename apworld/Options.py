from dataclasses import dataclass

from apworld.Options import PerGameCommonOptions, Range


class GoalScore(Range):
    """Score required to complete Mini Motorways."""

    display_name = "Goal Score"

    range_start = 100
    range_end = 1000

    default = 1000


@dataclass
class MiniMotorwaysOptions(PerGameCommonOptions):
    goal_score: GoalScore