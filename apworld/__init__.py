from dataclasses import dataclass
from BaseClasses import Item, ItemClassification as IC, Location, Region
from Options import PerGameCommonOptions, Range
from worlds.AutoWorld import World

CITIES = "LosAngeles Beijing MexicoCity DarEsSalaam Moscow Tokyo Munich Manila Zurich RioDeJaneiro Dubai Wellington Warsaw ChiangMai Lisbon Busan London Mumbai NewYorkCity Reykjavik Vancouver Cairns Copenhagen HongKong CapeTown Istanbul Singapore Rome".split()
NAMES = "Los Angeles|Beijing|Mexico City|Dar es Salaam|Moscow|Tokyo|Munich|Manila|Zurich|Rio de Janeiro|Dubai|Wellington|Warsaw|Chiang Mai|Lisbon|Busan|London|Mumbai|New York City|Reykjavik|Vancouver|Cairns|Copenhagen|Hong Kong|Cape Town|Istanbul|Singapore|Rome".split("|")
STEPS = [1,5,10,25,50,100,250,500,750,1000]
BASE = 8800000
SUPPLIES = ["10 Road Tiles","20 Road Tiles","Motorway","Bridge","Roundabout","Traffic Lights","Tunnel"]
KEYS = ["Unlock "+name for name in NAMES]
LOC = {f"{name} - {s} Trips":BASE+100*i+j for i,name in enumerate(NAMES) for j,s in enumerate(STEPS)}

class GoalScore(Range):
    """Score required in each city."""
    range_start=100
    range_end=1000
    default=100

@dataclass
class MotorwaysOptions(PerGameCommonOptions):
    goal_score: GoalScore

class MMItem(Item):
    game="Mini Motorways"

class MMLocation(Location):
    game="Mini Motorways"

class MotorwaysWorld(World):
    """Unlock the world one city at a time."""
    game="Mini Motorways"
    options_dataclass=MotorwaysOptions
    options: MotorwaysOptions
    item_name_to_id={**{n:BASE+i for i,n in enumerate(SUPPLIES)},**{n:BASE+100+i for i,n in enumerate(KEYS)}}
    location_name_to_id=LOC

    def generate_early(self):
        self.start_index=self.random.randrange(len(CITIES))

    def create_item(self,name):
        kind=IC.progression if name in KEYS else (IC.filler if name==SUPPLIES[0] else IC.useful)
        return MMItem(name,kind,self.item_name_to_id[name],self.player)

    def get_filler_item_name(self):
        return SUPPLIES[0]

    def create_regions(self):
        menu=Region("Menu",self.player,self.multiworld)
        self.multiworld.regions.append(menu)
        for i,name in enumerate(NAMES):
            region=Region(name,self.player,self.multiworld)
            self.multiworld.regions.append(region)
            if i==self.start_index:
                menu.connect(region)
            else:
                menu.connect(region,rule=lambda state,key=KEYS[i]:state.has(key,self.player))
            for s in STEPS:
                label=f"{name} - {s} Trips"
                region.locations.append(MMLocation(self.player,label,LOC[label],region))

    def create_items(self):
        pool=[key for i,key in enumerate(KEYS) if i!=self.start_index]
        weights=[0,0,0,1,1,2,2,3,4,5]
        pool.extend(SUPPLIES[self.random.choice(weights)] for _ in range(len(LOC)-len(pool)))
        self.multiworld.itempool.extend(self.create_item(n) for n in pool)

    def set_rules(self):
        self.multiworld.completion_condition[self.player]=lambda state:all(
            state.can_reach(name,"Region",self.player) for name in NAMES)

    def fill_slot_data(self):
        return dict(city_version=2,cities=CITIES,starting_city=CITIES[self.start_index],
                    goal_score=self.options.goal_score.value,score_thresholds=STEPS)
