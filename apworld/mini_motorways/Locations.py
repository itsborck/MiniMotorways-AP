from BaseClasses import Location


class MiniMotorwaysLocation(Location):
    game = "Mini Motorways"


score_thresholds = [
    1,
    5,
    10,
    25,
    50,
    100,
    250,
    500,
    750,
    1000
]


location_table = {
    f"Los Angeles - {score} Trips": 8800000 + index
    for index, score in enumerate(score_thresholds)
}


score_location_ids = {
    score: 8800000 + index
    for index, score in enumerate(score_thresholds)
}