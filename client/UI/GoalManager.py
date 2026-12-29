import hashlib
import json
from pathlib import Path


class GoalManager:
    UNIQUE_CITIES = 0
    INDIVIDUAL_MODES = 1
    ALL_MODES = 2
    GOAL_NAMES = {0: "Unique Cities", 1: "Individual Modes", 2: "All Modes"}

    def __init__(self, slot_data, seed, team, slot):
        self.cities = slot_data["cities"]
        self.modes = slot_data["enabled_modes"]
        self.goal_type = int(slot_data["goal_type"])
        self.required = int(slot_data["required_maps"])
        self.targets = slot_data["goal_scores"]
        self.completed = set()
        self.records = {}
        self.victory_sent = False
        identity = json.dumps(
            [
                "weekly-goals",
                seed,
                team,
                slot,
                self.cities,
                self.modes,
                self.goal_type,
                self.required,
                self.targets,
            ],
            sort_keys=True,
        )
        identifier = hashlib.sha256(identity.encode()).hexdigest()
        directory = Path.home() / ".mini-motorways-ap" / "goals"
        directory.mkdir(parents=True, exist_ok=True)
        self.path = directory / f"{identifier}.json"
        self.load()

    def load(self):
        if not self.path.exists():
            return
        data = json.loads(self.path.read_text(encoding="utf-8"))
        for city, record in data.get("records", {}).items():
            if city in self.cities and isinstance(record, dict):
                self.records[city] = {
                    key: value
                    for key, value in record.items()
                    if key in ("SCORE", "WEEK")
                    and type(value) in (int)
                    and value >= 0
                }

        for city, mode in data.get("completed", []):
            if city not in self.cities:
                continue
            if mode not in self.modes:
                continue
            self.completed.add((city, mode))

    def save(self):
        data = {
            "completed": sorted(self.completed),
            "records": self.records,
            }
        temporary = self.path.with_suffix(".tmp")
        temporary.write_text(json.dumps(data, indent=4), encoding="utf-8")
        temporary.replace(self.path)

    def record_best(self, city, command, value):
        record = self.records.get(city, {})

        if value <= record.get(command, -1):
            return False

        record[command] = value
        self.save()
        return True

    def update_score(self, city, mode, score):
        if city not in self.cities:
            return False
        if mode not in self.modes:
            return False
        if (city, mode) in self.completed:
            return False
        target = int(self.targets[mode])
        if score < target:
            return False
        self.completed.add((city, mode))
        self.save()
        return True

    def get_progress(self):
        counts = [
            sum((city, mode) in self.completed for mode in self.modes) for city in self.cities
        ]
        if self.goal_type == self.UNIQUE_CITIES:
            return sum(count > 0 for count in counts)
        if self.goal_type == self.INDIVIDUAL_MODES:
            return sum(counts)
        if self.goal_type == self.ALL_MODES:
            return sum(count == len(self.modes) for count in counts)
        raise ValueError("Unknown goal type.")

    def is_complete(self):
        return self.get_progress() >= self.required

    def get_summary(self):
        return f"Goal: {self.get_progress()}/{self.required}"

    def get_goal_name(self):
        return self.GOAL_NAMES[self.goal_type]
