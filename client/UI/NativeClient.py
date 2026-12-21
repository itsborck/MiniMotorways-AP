import asyncio
import base64
import getpass
import ipaddress
import json
import re
import sys
import uuid

from collections import Counter
from types import SimpleNamespace

from websockets.asyncio.client import connect
from websockets.exceptions import ConnectionClosed

from GoalManager import GoalManager


# Archipelago constants

GAME = "Mini Motorways"

CITY_ITEM_BASE = 8800100
WEEKLY_ITEM_BASE = 8801000
FILLER_ITEM_ID = 8802000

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

    host = re.sub(
        r"^wss?://",
        "",
        host,
        flags=re.I
    )

    host = host.strip("[]").lower()

    try:

        address = ipaddress.ip_address(host)

        if address.version == 6:
            host = f"[{address}]"

    except ValueError:

        if (
            not re.fullmatch(
                r"[a-z0-9][a-z0-9.-]*",
                host
            )
            or ".." in host
        ):
            raise ValueError(
                "Enter a valid server address."
            )

    if (
        not port.isdecimal()
        or not 1 <= int(port) <= 65535
    ):
        raise ValueError(
            "Port must be between 1 and 65535."
        )

    scheme = (
        "wss"
        if secure or host == "archipelago.gg"
        else "ws"
    )

    return f"{scheme}://{host}:{int(port)}"


# Main connection session

async def session(args):

    async with connect(
        args.server,
        max_size=16777216,
        proxy=None
    ) as ws:

        async def send(cmd, **fields):

            packet = {
                "cmd": cmd,
                **fields
            }

            await ws.send(
                json.dumps([packet])
            )

        async def packets():

            async for frame in ws:

                for packet in json.loads(frame):

                    yield packet

            raise ConnectionError(
                "Archipelago disconnected."
            )

        stream = packets()

        seed = None

        # Archipelago authentication

        async for packet in stream:

            command = packet["cmd"]

            if command == "RoomInfo":

                seed = packet["seed_name"]

                if (
                    packet["password"]
                    and not args.password
                ):
                    raise ValueError(
                        "This room requires a password."
                    )

                await send(
                    "Connect",
                    game=GAME,
                    name=args.slot,
                    password=args.password,
                    uuid=args.uuid,
                    tags=["AP"],
                    items_handling=7,
                    slot_data=True,
                    version={
                        "major": 0,
                        "minor": 6,
                        "build": 7,
                        "class": "Version"
                    }
                )

            elif command == "ConnectionRefused":

                raise ValueError(
                    str(packet["errors"])
                )

            elif command == "Connected":

                break

        # Load slot information

        slot = packet["slot_data"]

        if slot.get("progression_version") != 1:

            raise ValueError(
                "Incompatible Mini Motorways seed."
            )

        if "city_ids" not in slot:

            raise ValueError(
                "Generate a new seed using the updated APWorld."
            )

        cities = slot["cities"]

        city_ids = slot["city_ids"]

        starts = slot["starting_cities"]

        modes = slot["enabled_modes"]

        weeks = int(slot["weekly_checks"])

        starting_rewards = int(
            slot["starting_weekly_rewards"]
        )

        vanilla_locations = slot.get(
            "vanilla_locations",
            {}
        )

        if modes != ["normal"]:

            raise ValueError(
                "This client supports Normal mode only."
            )

        if (
            not starts
            or not set(starts).issubset(cities)
            or set(city_ids) != set(cities)
        ):
            raise ValueError(
                "Invalid city configuration."
            )

        missing_locations = set(
            packet["missing_locations"]
        )

        checked_locations = set(
            packet["checked_locations"]
        )

        unlocked_cities = set(starts)

        # Prevent switching seeds during reconnect

        key = (
            seed,
            packet["team"],
            packet["slot"]
        )

        if args.key is not None and args.key != key:

            raise ValueError(
                "Seed changed. Restart the client."
            )

        args.key = key

        # Initialize victory tracking

        goals = GoalManager(
            slot,
            seed,
            packet["team"],
            packet["slot"]
        )

        # Item lookup tables

        city_items = {}

        weekly_items = {}

        for city in cities:

            city_index = city_ids[city]

            city_items[
                CITY_ITEM_BASE + city_index
            ] = city

            weekly_items[
                WEEKLY_ITEM_BASE + city_index * 10
            ] = city

        log("Room joined. Waiting for game...")

        # Connect to Mini Motorways

        reader, writer = await asyncio.open_connection(
            MOD_HOST,
            MOD_PORT
        )

        history = []

        tasks = set()

        try:

            hello = await asyncio.wait_for(
                reader.readline(),
                timeout=8
            )

            if not hello.startswith(
                b"CONNECTED MiniMotorwaysAP"
            ):
                raise ConnectionError(
                    "Unexpected local server."
                )

            # Send commands to MelonLoader

            async def send_mod(command):

                writer.write(
                    (command + "\n").encode("ascii")
                )

                await writer.drain()

            # Synchronize weekly rewards

            async def sync_rewards(counts):

                commands = [
                    f"WEEKLY_BEGIN {starting_rewards} {goals.path.stem}"
                ]

                for city, count in sorted(
                    counts.items()
                ):

                    commands.append(
                        f"WEEKLY_SET {city} normal {count}"
                    )

                commands.append("WEEKLY_END")

                payload = "\n".join(commands)

                await send_mod(payload)

            # Reconstruct received inventory

            async def publish_inventory():

                allowed = list(starts)

                counts = Counter()

                for item_id in history:

                    if item_id == FILLER_ITEM_ID:
                        continue

                    if item_id in city_items:

                        city = city_items[item_id]

                        if city not in allowed:

                            allowed.append(city)

                    elif item_id in weekly_items:

                        city = weekly_items[item_id]

                        counts[city] += 1

                    else:

                        raise ValueError(
                            f"Unknown item ID {item_id}"
                        )

                unlocked_cities.clear()

                unlocked_cities.update(allowed)

                # Native menu city lock communication

                log(
                    "CITIES " + ",".join(allowed)
                )

                await sync_rewards(counts)

            # Victory reporting

            async def check_victory():

                if goals.victory_sent:
                    return

                if not goals.is_complete():
                    return

                await send(
                    "StatusUpdate",
                    status=30
                )

                goals.victory_sent = True

                log(
                    "GOAL COMPLETE! "
                    + goals.get_summary()
                )

            # Send location checks

            async def send_checks(locations, description):

                locations = sorted(
                    set(locations)
                    & missing_locations
                )

                if not locations:
                    return

                await send(
                    "LocationChecks",
                    locations=locations
                )

                missing_locations.difference_update(
                    locations
                )

                log(
                    f"Check sent: {description}"
                )

            # Weekly location checks

            async def check_week(city, completed_week):

                if completed_week < 1:
                    return

                city_index = city_ids[city]

                locations = []

                for week in range(
                    1,
                    min(completed_week, weeks) + 1
                ):

                    location_id = (
                        WEEKLY_LOCATION_BASE
                        + city_index * 500
                        + week - 1
                    )

                    locations.append(location_id)

                await send_checks(
                    locations,
                    f"{city} | Week {completed_week}"
                )

            # Vanilla score checks

            async def check_vanilla_locations(
                city,
                score
            ):

                requirements = vanilla_locations.get(
                    city,
                    []
                )

                locations = []

                for requirement in requirements:

                    required_score = int(
                        requirement["score"]
                    )

                    location_id = int(
                        requirement["location"]
                    )

                    if score >= required_score:

                        locations.append(location_id)

                await send_checks(
                    locations,
                    f"{city} | {score} trips"
                )

            # Process received Archipelago packets

            async def receive():

                async for packet in stream:

                    command = packet["cmd"]

                    if command == "InvalidPacket":

                        raise ValueError(
                            str(packet)
                        )

                    if command == "ConnectionRefused":

                        raise ValueError(
                            str(packet["errors"])
                        )

                    if command == "RoomUpdate":

                        confirmed = packet.get(
                            "checked_locations",
                            []
                        )

                        checked_locations.update(
                            confirmed
                        )

                        missing_locations.difference_update(
                            confirmed
                        )

                        continue

                    if command != "ReceivedItems":

                        continue

                    index = int(packet["index"])

                    if index > len(history):

                        await send("Sync")

                        continue

                    batch = [
                        item["item"]
                        if isinstance(item, dict)
                        else item[0]
                        for item in packet["items"]
                    ]

                    # Index zero means a full inventory
                    # synchronization.

                    if index == 0:

                        history.clear()

                    history[
                        index:index + len(batch)
                    ] = batch

                    await publish_inventory()

            # Process Mini Motorways messages

            async def monitor():

                while True:

                    data = await reader.readline()

                    if not data:

                        raise ConnectionError(
                            "Game disconnected."
                        )

                    message = data.decode(
                        "utf-8-sig"
                    ).strip()

                    if not message:
                        continue

                    parts = message.split()

                    if len(parts) != 4:
                        continue

                    command = parts[0]

                    city = parts[1]

                    mode = parts[2]

                    if command not in (
                        "SCORE",
                        "WEEK"
                    ):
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

                    # Weekly checks

                    if command == "WEEK":

                        await check_week(
                            city,
                            value
                        )

                        continue

                    # Score checks and victory

                    if command == "SCORE":

                        await check_vanilla_locations(
                            city,
                            value
                        )

                        completed = goals.update_score(
                            city,
                            mode,
                            value
                        )

                        if completed:

                            log(
                                f"Completed {city} | "
                                f"{value} trips | "
                                f"{goals.get_summary()}"
                            )

                            await check_victory()

            # Initialize connection

            await publish_inventory()

            log(
                goals.get_goal_name()
                + " | "
                + goals.get_summary()
            )

            await check_victory()

            # Run both connections simultaneously

            tasks = {
                asyncio.create_task(receive()),
                asyncio.create_task(monitor())
            }

            done, _ = await asyncio.wait(
                tasks,
                return_when=asyncio.FIRST_COMPLETED
            )

            for task in done:

                task.result()

        finally:

            for task in tasks:

                task.cancel()

            if tasks:

                await asyncio.gather(
                    *tasks,
                    return_exceptions=True
                )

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
            getpass.getpass("Optional password: ")
        ]

    values = []

    for _ in range(4):

        line = sys.stdin.buffer.readline()

        if not line:

            raise ValueError(
                "Missing connection information."
            )

        encoded = line.decode(
            "utf-8-sig"
        ).strip()

        value = base64.b64decode(
            encoded,
            validate=True
        ).decode("utf-8")

        values.append(value)

    return values


# Application startup

async def start():

    host, port, slot, password = (
        read_connection_info()
    )

    host = host.strip()

    port = port.strip()

    slot = slot.strip()

    if not slot:

        raise ValueError(
            "Enter your Archipelago slot name."
        )

    url = endpoint(host, port)

    if (
        password
        and url.startswith("ws://")
        and host.lower() not in (
            "localhost",
            "127.0.0.1",
            "::1",
            "[::1]"
        )
    ):

        raise ValueError(
            "Use wss:// for password-protected "
            "remote servers."
        )

    args = SimpleNamespace(
        server=url,
        slot=slot,
        password=password or None,
        uuid=str(uuid.uuid4()),
        key=None
    )

    # Automatic reconnection

    while True:

        try:

            await session(args)

        except (
            OSError,
            ConnectionClosed,
            asyncio.TimeoutError
        ) as ex:

            log(
                "Retrying: " + str(ex)[:95]
            )

        await asyncio.sleep(RECONNECT_DELAY)


if __name__ == "__main__":

    try:

        asyncio.run(start())

    except KeyboardInterrupt:

        pass

    except Exception as ex:

        log(
            "Error: " + str(ex)[:150]
        )

        sys.exit(1)