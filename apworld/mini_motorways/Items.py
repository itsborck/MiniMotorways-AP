from BaseClasses import Item, ItemClassification


class MiniMotorwaysItem(Item):
    game = "Mini Motorways"


item_table = {
    "10 Road Tiles": (
        8800000,
        ItemClassification.filler
    ),
    "20 Road Tiles": (
        8800001,
        ItemClassification.useful
    ),
    "Motorway": (
        8800002,
        ItemClassification.useful
    ),
    "Bridge": (
        8800003,
        ItemClassification.useful
    ),
    "Roundabout": (
        8800004,
        ItemClassification.useful
    ),
    "Traffic Lights": (
        8800005,
        ItemClassification.useful
    ),
    "Tunnel": (
        8800006,
        ItemClassification.useful
    )
}


item_pool = {
    "10 Road Tiles": 3,
    "20 Road Tiles": 2,
    "Motorway": 2,
    "Bridge": 1,
    "Roundabout": 1,
    "Traffic Lights": 1
}