import asyncio
import base64
import getpass
import ipaddress
import json
import math
import re
import sys
import time
import uuid
from collections import Counter
from types import SimpleNamespace

from GoalManager import GoalManager
from websockets.asyncio.client import connect
from websockets.exceptions import ConnectionClosed

# Archipelago constants

GAME = "Mini Motorways"
CITY_ITEM_BASE = 8800100
WEEKLY_ITEM_BASE = 8801000
FILLER_ITEM_ID = 8802000
FILLER_ITEMS = {
    8802001: ("Concrete", 5),
    8802002: ("Concrete", 10),
    8802003: ("TrafficLight", 1),
    8802004: ("Roundabout", 1),
    8802005: ("Bridge", 1),
    8802006: ("Tunnel", 1),
    8802007: ("Motorway", 1),

    # Traps
    8803001: ("RoadShortage", 5),
    8803002: ("BudgetCuts", 1),
}
FILLER_NAMES = {
    8802001: "5 Road Tiles",
    8802002: "10 Road Tiles",
    8802003: "Traffic Light",
    8802004: "Roundabout",
    8802005: "Bridge",
    8802006: "Tunnel",
    8802007: "Motorway",
}

TRAP_NAMES = {
    8803001: "Road Shortage",
    8803002: "Budget Cuts",
}
WEEKLY_LOCATION_BASE = 8810000
MOD_HOST = "127.0.0.1"
MOD_PORT = 38282
RECONNECT_DELAY = 5


def log(*fields):
    print(*fields, flush=True)


# Server address validation


def endpoint(host, port):
    host = host.strip()
    secure = host.lower().startswith("wss://")
    host = re.sub(r"^wss?://", "", host, flags=re.IGNORECASE)
    host = host.strip("[]").lower()
    try:
        address = ipaddress.ip_address(host)
        if address.version == 6:
            host = f"[{address}]"
    except ValueError:
        if not re.fullmatch(r"[a-z0-9][a-z0-9.-]*", host) or ".." in host:
            raise ValueError("Enter a valid server address.")
    if not port.isdecimal() or not 1 <= int(port) <= 65535:
        raise ValueError("Port must be between 1 and 65535.")
    scheme = "wss" if secure or host == "archipelago.gg" else "ws"
    return f"{scheme}://{host}:{int(port)}"

async def authenticate(args, stream, send):
    seed = None

    # Archipelago authentication
    async for packet in stream:
        command = packet["cmd"]
        if command == "RoomInfo":
            seed = packet["seed_name"]
            if packet["password"] and not args.password:
                raise ValueError("This room requires a password.")
            await send(
                "Connect",
                game=GAME,
                name=args.slot,
                password=args.password,
                uuid=args.uuid,
                tags=["AP"],
                items_handling=7,
                slot_data=True,
                version={"major": 0, "minor": 6, "build": 7, "class": "Version"},
            )
        elif command == "ConnectionRefused":
            raise ValueError(str(packet["errors"]))
        elif command == "Connected":
            break
    return seed, packet

def notify(message, category="RECEIVED"):
    message = " ".join(str(message).split())
    log(f"NOTIFY {category}|{message}")

def display_city(city):
    return re.sub(r"(?<=[a-z])(?=[A-Z])", " ", city)

def notify_item(item_id, sender, city_items, weekly_items):
    source = f" from {sender}" if sender else ""

    if item_id in city_items:
        city = display_city(city_items[item_id])

        notify(f"Unlocked {city}{source}", "CITY")
        return

    if item_id in weekly_items:
        city = display_city(weekly_items[item_id])

        notify(f"{city} - Weekly Reward{source}", "RECEIVED")
        return
    if item_id in TRAP_NAMES:
        name = TRAP_NAMES[item_id]
        
        notify(f"{name}{source}", "TRAP")
        return
    if item_id in FILLER_NAMES:
        name = FILLER_NAMES[item_id]

        notify(f"{name}{source}", "RECEIVED")
        return

class Notices:
    def __init__(self, connected):
        self.me = connected["slot"]
        self.team = connected["team"]

        self.players = {0: "Server"}
        self.slots = connected["slot_info"]

        self.names = {}
        self.waiting = {}
        self.sent = set()

        self.rename(connected)

    def rename(self, packet):
        for player in packet.get("players", []):
            if player["team"] == self.team:
                self.players[player["slot"]] = player["alias"] or player["name"]

    def player(self, slot):
        return self.players.get(slot, f"Player {slot}")

    def show_sent(self, game, item, destination):
        name = self.names[game].get(item, f"Item #{item}")

        notify(
            f"Sent {name} to {self.player(destination)}",
            "SENT",
        )

    async def handle(self, packet, send):

        # Load item names from other games.
        if packet["cmd"] == "DataPackage":
            for game, data in packet["data"]["games"].items():
                self.names[game] = {
                    item_id: name for name, item_id in data["item_name_to_id"].items()
                }

                for item, destination in self.waiting.pop(game, []):
                    self.show_sent(game, item, destination)

            return

        if packet.get("type") != "ItemSend":
            return

        item = packet["item"]
        destination = packet["receiving"]

        # Only announce items we sent to another player.
        if item["player"] != self.me:
            return

        if destination == self.me:
            return

        # Prevent duplicate notifications.
        key = (
            item["location"],
            destination,
            item["item"],
        )

        if key in self.sent:
            return

        self.sent.add(key)

        game = self.slots.get(str(destination), {}).get("game")

        if not game:
            notify(
                f"Sent an item to {self.player(destination)}",
                "SENT",
            )

        elif game in self.names:
            self.show_sent(
                game,
                item["item"],
                destination,
            )

        elif game in self.waiting:
            self.waiting[game].append((item["item"], destination))

        else:
            self.waiting[game] = [(item["item"], destination)]

            await send(
                "GetDataPackage",
                games=[game],
            )

class DeathLink:
    def __init__(self, slot, source, send):
        self.enabled = bool(slot.get("death_link", False))

        self.source = source
        self.send = send

        self.run = None
        self.last_heartbeat = 0

        self.received = {}
        self.remote_deaths = set()
        self.sent_deaths = set()

    def playing(self):
        return (
            self.run is not None
            and time.monotonic() - self.last_heartbeat < 3
        )

    async def initialize(self):
        if not self.enabled:
            log("[AP DEATHLINK] Disabled")
            return

        await self.send(
            "ConnectUpdate",
            tags=["AP", "DeathLink"],
        )

        log("[AP DEATHLINK] Enabled")

    async def receive(self, packet, send_mod):
        if not self.enabled:
            return

        tags = packet.get("tags", [])

        if not isinstance(tags, list):
            return

        if "DeathLink" not in tags:
            return

        data = packet.get("data")

        if not isinstance(data, dict):
            return

        source = data.get("source")
        timestamp = data.get("time")

        if not isinstance(source, str):
            return

        if not source.strip():
            return

        # Ignore our own DeathLink.
        if source == self.source:
            return

        if type(timestamp) not in (int, float):
            return

        if not 0 < timestamp < math.inf:
            return

        # Prevent duplicate packets.
        key = (source, timestamp)

        if key in self.received:
            return

        self.received[key] = True

        if len(self.received) > 512:
            self.received.pop(next(iter(self.received)))

        # Ignore deaths outside active gameplay.
        if not self.playing():
            log("[AP DEATHLINK] Ignored outside gameplay")
            return

        if self.run in self.remote_deaths:
            return

        self.remote_deaths.add(self.run)

        log(
            f"[AP DEATHLINK] Received from {source}"
        )

        await send_mod(
            f"APDEATH {self.run}"
        )

        notify(
            f"Death received from {source[:35]}",
            "DEATH",
        )

    async def local(self, parts, allowed, completed):
        if not self.enabled:
            return

        command = parts[0]

        # Gameplay ended.
        if command == "DEATH_END":
            if len(parts) == 2 and parts[1] == self.run:
                self.run = None

            return

        if len(parts) != 3:
            return

        run_id = parts[1]
        city = parts[2]

        if city not in allowed:
            return

        # Active gameplay heartbeat.
        if command == "DEATH_RUN":
            self.run = run_id
            self.last_heartbeat = time.monotonic()
            return

        if command != "DEATH_LOSS":
            return

        # Prevent duplicate deaths.
        if run_id in self.sent_deaths:
            return

        self.sent_deaths.add(run_id)

        # Prevent received deaths from being sent back.
        if run_id in self.remote_deaths:
            return

        # Prevent deaths from completed cities.
        if (city, "normal") in completed:
            return

        city_name = display_city(city)

        cause = (
            f"{self.source} couldn't handle "
            f"the traffic in {city_name}."
        )

        await self.send(
            "Bounce",
            tags=["DeathLink"],
            data={
                "time": time.time(),
                "source": self.source,
                "cause": cause,
            },
        )

        log(
            f"[AP DEATHLINK] Sent death from {city_name}"
        )

        notify(
            f"Death sent from {city_name}",
            "DEATH",
        )

def inventory(history, starts, city_items, weekly_items):
    allowed = list(starts)
    counts = Counter()
    for item_id in history:
        # Consumables and legacy filler.
        if item_id == FILLER_ITEM_ID or item_id in FILLER_ITEMS:
            continue
        # Selected city unlocks.
        if item_id in city_items:
            city = city_items[item_id]
            if city not in allowed:
                allowed.append(city)
        # Selected weekly rewards.
        elif item_id in weekly_items:
            city = weekly_items[item_id]
            counts[city] += 1
        # Valid city unlock outside this seed.
        elif 0 <= item_id - CITY_ITEM_BASE < 28:
            continue
        # Valid Normal mode weekly reward outside this seed.
        elif item_id in range(
            WEEKLY_ITEM_BASE,
            WEEKLY_ITEM_BASE + 280,
            10,
        ):
            continue
        else:
            raise ValueError(f"Unknown item ID {item_id}")
    return allowed, counts

def apply_batch(history, packet, index):
    batch = [item["item"] if isinstance(item, dict) else item[0] for item in packet["items"]]

    # Index zero means a full inventory
    # synchronization.
    if index == 0:
        history.clear()
    history[index : index + len(batch)] = batch

def validate_slot(slot):
    if slot.get("progression_version") != 1:
        raise ValueError("Incompatible Mini Motorways seed.")
    if "city_ids" not in slot:
        raise ValueError("Generate a new seed using the updated APWorld.")
    cities = slot["cities"]
    city_ids = slot["city_ids"]
    starts = slot["starting_cities"]
    modes = slot["enabled_modes"]
    if modes != ["normal"]:
        raise ValueError("This client supports Normal mode only.")
    if not starts or not set(starts).issubset(cities) or set(city_ids) != set(cities):
        raise ValueError("Invalid city configuration.")

def weekly_ids(city_id, count):
    first = WEEKLY_LOCATION_BASE + city_id * 500
    return range(first, first + count)

def progress_line(slot, goals, allowed, counts, confirmed, locations):
    """Build a progress snapshot for the in-game menu."""
    cities = slot["cities"]

    header = (
        len(allowed),
        len(cities),
        goals.get_progress(),
        goals.required,
        len(confirmed & locations),
        len(locations),
        goals.targets["normal"],
    )

    rows = [",".join(map(str, header))]

    for city in cities:
        if city not in allowed:
            continue

        # Convert internal city names into readable names.
        title = display_city(city)

        # Weekly location progress
        weeks = set(
            weekly_ids(
                slot["city_ids"][city],
                slot["weekly_checks"],
            )
        )

        completed_weeks = len(weeks & confirmed)

        # Vanilla score locations
        scores = slot.get("vanilla_locations", {}).get(city, [])

        remaining = [
            str(location["score"])
            for location in scores
            if int(location["location"]) not in confirmed
        ]

        milestone = "No score checks"

        if scores:
            if remaining:
                milestone = f"Next check   {remaining[0]} trips"
            else:
                milestone = "All score checks done"

        # Progressive weekly rewards
        rewards = int(slot["starting_weekly_rewards"]) + counts[city]

        # Goal completion
        state = "Complete" if (city, "normal") in goals.completed else "Open"

        record = goals.records.get(city, {})

        score_floor = (int(goals.targets["normal"]) if state == "Complete" else 0)
        week_floor = max((week for week, location in enumerate(weekly_ids(slot["city_ids"][city], slot["weekly_checks"]), start=1,) if location in confirmed), default=0)

        def best(key, floor):
            value = record.get(key)

            if floor and (value is None or value < floor):
                return f"{floor}+"

            return "-" if value is None else str(value)

        best_score = record.get("SCORE", score_floor)
        best_week = record.get("WEEK", week_floor)

        state += f"   Best Score: {best_score}   Best Week: {best_week}"

        rows.append(f"{title},{state},{rewards},{completed_weeks}/{len(weeks)},{milestone}")

    return "PROGRESS " + "|".join(rows)

# Main connection session
async def session(args):
    async with connect(args.server, max_size=16777216, proxy=None) as ws:

        async def send(cmd, **fields):
            packet = {"cmd": cmd, **fields}
            await ws.send(json.dumps([packet]))

        async def packets():
            async for frame in ws:
                for packet in json.loads(frame):
                    yield packet
            raise ConnectionError("Archipelago disconnected.")

        stream = packets()
        seed, packet = await authenticate(args, stream, send)
        notices = Notices(packet)

        # Load slot information
        slot = packet["slot_data"]
        validate_slot(slot)
        cities = slot["cities"]
        city_ids = slot["city_ids"]
        starts = slot["starting_cities"]
        weeks = int(slot["weekly_checks"])
        starting_rewards = int(slot["starting_weekly_rewards"])
        vanilla_locations = slot.get("vanilla_locations", {})
        missing_locations = set(packet["missing_locations"])
        confirmed_checks = set(packet["checked_locations"])

        # Location notification names
        location_names = {}

        for city in cities:
            name = display_city(city)

            for week, location_id in enumerate(
                weekly_ids(city_ids[city], weeks),
                start=1,
            ):
                location_names[location_id] = f"{name} - Week {week}"

            for requirement in vanilla_locations.get(city, []):
                location_id = int(requirement["location"])
                score = int(requirement["score"])

                location_names[location_id] = f"{name} - {score:,} Trips"

        all_locations = confirmed_checks | missing_locations

        reward_counts = Counter()
        unlocked_cities = set(starts)

        def update_tracker():
            log(
                progress_line(
                    slot, goals, unlocked_cities, reward_counts, confirmed_checks, all_locations
                )
            )

        # Prevent switching seeds during reconnect
        key = (seed, packet["team"], packet["slot"])
        if args.key is not None and args.key != key:
            raise ValueError("Seed changed. Restart the client.")
        args.key = key

        # Initialize victory tracking
        goals = GoalManager(slot, seed, packet["team"], packet["slot"])
        death_link = DeathLink(slot, args.slot, send)
        await death_link.initialize()

        # Item lookup tables
        city_items = {}
        weekly_items = {}
        for city in cities:
            city_index = city_ids[city]
            city_items[CITY_ITEM_BASE + city_index] = city
            weekly_items[WEEKLY_ITEM_BASE + city_index * 10] = city
        log("Room joined. Waiting for game...")

        # Connect to Mini Motorways
        reader, writer = await asyncio.open_connection(MOD_HOST, MOD_PORT)
        history = []
        tasks = set()

        notification_path = goals.path.with_suffix(".notifications")

        try:
            notified_count = int(notification_path.read_text(encoding="utf-8"))
        except (OSError, ValueError):
            notified_count = None
        delivered_fillers = set()
        pending_fillers = {}
        try:
            hello = await asyncio.wait_for(reader.readline(), timeout=8)
            if not hello.startswith(b"CONNECTED MiniMotorwaysAP"):
                raise ConnectionError("Unexpected local server.")

            # Send commands to MelonLoader
            async def send_mod(command):
                writer.write((command + "\n").encode("ascii"))
                await writer.drain()

            def update_fillers():
                """Reconstruct outstanding filler items from AP history."""

                pending_fillers.clear()

                for index, item_id in enumerate(history):
                    if item_id not in FILLER_ITEMS:
                        continue

                    if index in delivered_fillers:
                        continue

                    pending_fillers[index] = item_id

            async def deliver_filler(city):
                """Offer one outstanding filler item per score update."""

                if not pending_fillers:
                    return

                index = next(iter(pending_fillers))
                item_id = pending_fillers[index]

                item, quantity = FILLER_ITEMS[item_id]

                await send_mod(f"FILLER {goals.path.stem} {index} {city} {item} {quantity}")

            # Synchronize weekly rewards
            async def sync_rewards(counts):
                commands = [f"WEEKLY_BEGIN {starting_rewards} {goals.path.stem}"]
                for city, count in sorted(counts.items()):
                    commands.append(f"WEEKLY_SET {city} normal {count}")
                commands.append("WEEKLY_END")
                payload = "\n".join(commands)
                await send_mod(payload)

            # Reconstruct received inventory
            async def publish_inventory():
                allowed, counts = inventory(history, starts, city_items, weekly_items)
                unlocked_cities.clear()
                unlocked_cities.update(allowed)

                # Native menu city lock communication
                log("CITIES " + ",".join(allowed))
                await sync_rewards(counts)

                reward_counts.clear()
                reward_counts.update(counts)

                update_tracker()

            # Victory reporting
            async def check_victory():
                if goals.victory_sent:
                    return
                if not goals.is_complete():
                    return
                await send("StatusUpdate", status=30)
                goals.victory_sent = True
                notify("All required cities completed!", "VICTORY")
                log("GOAL COMPLETE! " + goals.get_summary())

            # Send location checks
            async def send_checks(locations, description):
                locations = sorted(set(locations) & missing_locations)
                if not locations:
                    return
                await send("LocationChecks", locations=locations)
                missing_locations.difference_update(locations)
                log(f"Check sent: {description}")

            # Weekly location checks
            async def check_week(city, completed_week):
                if completed_week < 1:
                    return
                locations = weekly_ids(city_ids[city], min(completed_week, weeks))
                await send_checks(locations, f"{city} | Week {completed_week}")

            # Vanilla score checks
            async def check_vanilla_locations(city, score):
                requirements = vanilla_locations.get(city, [])
                locations = []
                for requirement in requirements:
                    required_score = int(requirement["score"])
                    location_id = int(requirement["location"])
                    if score >= required_score:
                        locations.append(location_id)
                await send_checks(locations, f"{city} | {score} trips")

            # Process received Archipelago packets
            async def receive():
                nonlocal notified_count
                async for packet in stream:
                    command = packet["cmd"]
                    if command == "Bounced":
                        await death_link.receive(packet, send_mod)
                        continue
                    if command in ("PrintJSON", "DataPackage"):
                        await notices.handle(packet, send)
                        continue
                    if command == "InvalidPacket":
                        raise ValueError(str(packet))
                    if command == "ConnectionRefused":
                        raise ValueError(str(packet["errors"]))
                    if command == "RoomUpdate":
                        notices.rename(packet)
                        confirmed = set(packet.get("checked_locations", []))
                        new_checks = confirmed - confirmed_checks
                        missing_locations.difference_update(confirmed)
                        confirmed_checks.update(confirmed)
                        for location_id in sorted(new_checks):
                            description = location_names.get(location_id)
                            if description:
                                notify(description, "CHECK")
                        if new_checks:
                            update_tracker()
                        continue
                    if command != "ReceivedItems":
                        continue
                    index = int(packet["index"])
                    if index > len(history):
                        await send("Sync")
                        continue
                    apply_batch(history, packet, index)
                    # Ignore historical inventory on the first connection.
                    previous_count = notified_count
                    if notified_count is None:
                        notified_count = len(history)
                    elif len(history) > notified_count:
                        for offset, raw_item in enumerate(packet["items"]):
                            absolute_index = index + offset
                            if absolute_index < notified_count:
                                continue
                            if isinstance(raw_item, dict):
                                item_id = raw_item["item"]
                                sender_id = raw_item["player"]
                            else:
                                item_id = raw_item[0]
                                sender_id = raw_item[2]
                            sender = None if sender_id == notices.me else notices.player(sender_id)
                            notify_item(
                                item_id,
                                sender,
                                city_items,
                                weekly_items,
                            )
                        notified_count = len(history)

                    if notified_count != previous_count:
                        try:
                            temporary = notification_path.with_suffix(".notifications.tmp")
                            temporary.write_text(str(notified_count), encoding="utf-8")
                            temporary.replace(notification_path)
                        except OSError as error:
                            log(f"Notification save failed: {error}")

                    update_fillers()

                    await publish_inventory()

            # Process Mini Motorways messages
            async def monitor():
                while True:
                    data = await reader.readline()
                    if not data:
                        raise ConnectionError("Game disconnected.")
                    message = data.decode("utf-8-sig").strip()
                    if not message:
                        continue
                    parts = message.split()
                    # DeathLink communication
                    if parts[0].startswith("DEATH_"):
                        await death_link.local(parts, unlocked_cities, goals.completed)
                        continue
                    # Filler delivery confirmation
                    if len(parts) == 3 and parts[0] == "FILLER_OK":
                        if parts[1] != goals.path.stem:
                            continue

                        try:
                            index = int(parts[2])
                        except ValueError:
                            continue

                        delivered_fillers.add(index)
                        pending_fillers.pop(index, None)

                        continue

                    if len(parts) != 4:
                        continue
                    command = parts[0]
                    city = parts[1]
                    mode = parts[2]
                    if command not in ("SCORE", "WEEK"):
                        continue
                    if city not in unlocked_cities:
                        continue
                    if mode != "normal":
                        continue
                    try:
                        value = int(parts[3])
                    except ValueError:
                        continue
                    if value < 0:
                        continue

                    # Update personal records
                    if goals.record_best(city, command, value):
                        update_tracker()

                    # Weekly checks
                    if command == "WEEK":
                        await check_week(city, value)
                        continue

                    # Score checks and victory
                    if command == "SCORE":
                        await deliver_filler(city)
                        await check_vanilla_locations(city, value)
                        completed = goals.update_score(city, mode, value)
                        if completed:
                            city_name = display_city(city)
                            notify(
                                f"{city_name} - {value:,} Trips "
                                f"({goals.get_progress()}/{goals.required})",
                                "COMPLETE",
                            )
                            log(f"Completed {city} | {value} trips | {goals.get_summary()}")
                            update_tracker()
                            await check_victory()

            # Initialize connection
            await publish_inventory()
            log(goals.get_goal_name() + " | " + goals.get_summary())
            await check_victory()

            # Run both connections simultaneously
            tasks = {asyncio.create_task(receive()), asyncio.create_task(monitor())}
            done, _ = await asyncio.wait(tasks, return_when=asyncio.FIRST_COMPLETED)
            for task in done:
                task.result()
        finally:
            for task in tasks:
                task.cancel()
            if tasks:
                await asyncio.gather(*tasks, return_exceptions=True)
            writer.close()
            try:
                await writer.wait_closed()
            except OSError:
                pass


# Read native menu connection information
def read_connection_info():
    if "--resolve" in sys.argv:
        return [
            input("Server: "),
            input("Port: "),
            input("Slot: "),
            getpass.getpass("Optional password: "),
        ]
    values = []
    for _ in range(4):
        line = sys.stdin.buffer.readline()
        if not line:
            raise ValueError("Missing connection information.")
        encoded = line.decode("utf-8-sig").strip()
        value = base64.b64decode(encoded, validate=True).decode("utf-8")
        values.append(value)
    return values


# Application startup
async def start():
    host, port, slot, password = read_connection_info()
    host = host.strip()
    port = port.strip()
    slot = slot.strip()
    if not slot:
        raise ValueError("Enter your Archipelago slot name.")
    url = endpoint(host, port)
    if (
        password
        and url.startswith("ws://")
        and host.lower() not in ("localhost", "127.0.0.1", "::1", "[::1]")
    ):
        raise ValueError("Use wss:// for password-protected remote servers.")
    args = SimpleNamespace(
        server=url, slot=slot, password=password or None, uuid=str(uuid.uuid4()), key=None
    )

    # Automatic reconnection
    while True:
        try:
            await session(args)
        except (OSError, ConnectionClosed, asyncio.TimeoutError) as ex:
            log("Retrying: " + str(ex)[:95])
        await asyncio.sleep(RECONNECT_DELAY)


if __name__ == "__main__":
    try:
        asyncio.run(start())
    except KeyboardInterrupt:
        pass
    except Exception as ex:
        log("Error: " + str(ex)[:150])
        sys.exit(1)
