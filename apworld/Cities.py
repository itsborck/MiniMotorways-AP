CITIES = {
    "LosAngeles": "Los Angeles",
    "Beijing": "Beijing",
    "MexicoCity": "Mexico City",
    "DarEsSalaam": "Dar es Salaam",
    "Moscow": "Moscow",
    "Tokyo": "Tokyo",
    "Munich": "Munich",
    "Manila": "Manila",
    "Zurich": "Zurich",
    "RioDeJaneiro": "Rio de Janeiro",
    "Dubai": "Dubai",
    "Wellington": "Wellington",
    "Warsaw": "Warsaw",
    "ChiangMai": "Chiang Mai",
    "Lisbon": "Lisbon",
    "Busan": "Busan",
    "London": "London",
    "Mumbai": "Mumbai",
    "NewYorkCity": "New York City",
    "Reykjavik": "Reykjavik",
    "Vancouver": "Vancouver",
    "Cairns": "Cairns",
    "Copenhagen": "Copenhagen",
    "HongKong": "Hong Kong",
    "CapeTown": "Cape Town",
    "Istanbul": "Istanbul",
    "Singapore": "Singapore",
    "Rome": "Rome"
}


CITY_IDS = {
    city: index
    for index, city in enumerate(CITIES)
}


MODES = {
    "normal": "Normal",
    "expert": "Expert",
    "challenge_1": "Challenge 1",
    "challenge_2": "Challenge 2",
    "challenge_3": "Challenge 3"
}


MODE_IDS = {
    "normal": 0,
    "expert": 1,
    "challenge_1": 2,
    "challenge_2": 3,
    "challenge_3": 4
}


def get_enabled_modes(options):
    modes = ["normal"]

    if options.include_expert.value:
        modes.append("expert")

    if options.include_challenge_1.value:
        modes.append("challenge_1")

    if options.include_challenge_2.value:
        modes.append("challenge_2")

    if options.include_challenge_3.value:
        modes.append("challenge_3")

    return modes


def get_map_name(city, mode):
    return f"{CITIES[city]} - {MODES[mode]}"