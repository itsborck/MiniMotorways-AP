"""LA prototype. Python 3.10+, pip install websockets==16.0. Run one copy."""
import argparse, asyncio, getpass, hashlib, json, uuid
from pathlib import Path
from websockets.asyncio.client import connect
from websockets.exceptions import ConnectionClosed

BASE = 8800000
STEPS = [1,5,10,25,50,100,250,500,750,1000]
ITEMS = ["Concrete 10","Concrete 20","Motorway 1","Bridge 1",
         "Roundabout 1","TrafficLight 2","Tunnel 1"]
HOME = Path.home()/".mini-motorways-ap"

async def session(args):
    async with connect(args.server, max_size=16777216, proxy=None) as ws:
        async def send(cmd, **fields):
            await ws.send(json.dumps([dict(cmd=cmd, **fields)]))
        async def packets():
            async for frame in ws:
                for p in json.loads(frame):
                    yield p
            raise ConnectionError("AP closed")
        stream = packets()
        async for p in stream:
            if p["cmd"] == "RoomInfo":
                seed = p["seed_name"]
                if p["password"] and not args.password:
                    args.password = getpass.getpass("Room password: ")
                await send("Connect", game="Mini Motorways", name=args.slot,
                           password=args.password, uuid=args.uuid, tags=["AP"],
                           items_handling=7, slot_data=True,
                           version=dict(major=0,minor=6,build=7,**{"class":"Version"}))
            elif p["cmd"] == "ConnectionRefused":
                raise SystemExit(str(p["errors"]))
            elif p["cmd"] == "Connected":
                break
        slot = p["slot_data"]
        missing = set(p["missing_locations"])
        if (slot.get("score_thresholds") != STEPS or
            missing.union(p["checked_locations"]) != set(range(BASE, BASE+10))):
            raise SystemExit("Expected the 10-check Los Angeles prototype.")
        goal = int(slot["goal_score"])
        key = json.dumps([seed,p["team"],p["slot"]])
        if args.key and key != args.key:
            raise SystemExit("Seed or slot changed. Restart for the new game.")
        args.key = key
        HOME.mkdir(exist_ok=True)
        path = HOME/(hashlib.sha256(key.encode()).hexdigest()+".json")
        state = json.loads(path.read_text()) if path.exists() else dict(index=0, pending=None, best=0)
        def save():
            tmp = path.with_suffix(".tmp")
            tmp.write_text(json.dumps(state))
            tmp.replace(path)
        print("AP connected:",seed,args.slot,"Goal:",goal,"State:",path)
        if state["pending"]:
            print("Unconfirmed grant:", state["pending"])
            answer = input("Check inventory. Type received to skip, retry to resend, or quit: ")
            if answer == "received":
                state["index"] += 1
            elif answer != "retry":
                raise SystemExit("Grant left pending.")
            state["pending"] = None
            save()

        reader, writer = await asyncio.open_connection("127.0.0.1",args.port)
        tasks = set()
        try:
            async def line():
                data = await reader.readline()
                if not data:
                    raise ConnectionError("Game disconnected")
                return data.decode("utf-8-sig").strip()
            if not (await asyncio.wait_for(line(),8)).startswith("CONNECTED MiniMotorwaysAP"):
                raise SystemExit("Unexpected local server.")
            print("Mod connected. Start Los Angeles in Normal mode.")
            async def command(text):
                writer.write((text+"\n").encode())
                await writer.drain()
            won = False
            async def report(score):
                nonlocal won
                if score > state["best"]:
                    state["best"] = score
                    save()
                ids = [BASE+i for i,n in enumerate(STEPS) if n<=score and BASE+i in missing]
                if ids:
                    await send("LocationChecks",locations=ids)
                    missing.difference_update(ids)
                    print("Sent checks:",[STEPS[i-BASE] for i in ids])
                if score >= goal and not won:
                    await send("StatusUpdate",status=30)
                    won = True
                    print("Goal sent!")
            await report(state["best"])
            queue = {}
            waiting = False
            async def status():
                nonlocal waiting
                if not waiting and not state["pending"]:
                    await command("STATUS")
                    waiting = True
            await status()
            ap = asyncio.create_task(stream.__anext__())
            game = asyncio.create_task(line())
            tasks = {ap,game}
            while True:
                done,_ = await asyncio.wait(tasks,timeout=2,return_when=asyncio.FIRST_COMPLETED)
                if not done:
                    await status()
                if ap in done:
                    p = ap.result()
                    tasks.remove(ap)
                    ap = asyncio.create_task(stream.__anext__())
                    tasks.add(ap)
                    if p["cmd"] == "ReceivedItems":
                        print("[AP] Received items packet")

                        if p["index"] == 0:
                            queue.clear()

                        for i, item in enumerate(
                            p["items"], p["index"]
                        ):
                            if i < state["index"]:
                                continue

                            print(f"[AP DEBUG] Raw item: {item}")

                            if isinstance(item, dict):
                                item_id = item["item"]
                            else:
                                item_id = item[0]

                            code = item_id - BASE

                            if not 0 <= code < len(ITEMS):
                                print(f"[AP ERROR] Unknown item: {item_id}")
                                continue

                            queue[i] = ITEMS[code]

                            print(
                                f"[AP] Queued item #{i}: "
                                f"{ITEMS[code]}"
                            )

                        if queue:
                            await status()
                    elif p["cmd"] in ("InvalidPacket","ConnectionRefused"):
                        raise SystemExit(str(p))
                if game in done:
                    msg = game.result()
                    tasks.remove(game)
                    game = asyncio.create_task(line())
                    tasks.add(game)
                    if msg.startswith(("SCORE ","CHECK ")):
                        await status()
                    elif msg.startswith("STATUS "):
                        waiting = False
                        parts = msg.split()
                        if len(parts)==5 and parts[1:3]==["LosAngeles","Normal"] and parts[4]=="True":
                            await report(int(parts[3]))
                            reward = queue.get(state["index"])
                            if reward and not state["pending"]:
                                state["pending"] = reward
                                save()
                                print("Sending",reward)
                                await command("ITEM "+reward)
                    elif msg.startswith("SUCCESS ") and msg[8:] == state["pending"]:
                        print("Confirmed",msg[8:])
                        queue.pop(state["index"],None)
                        state.update(index=state["index"]+1,pending=None)
                        save()
                        await status()
                    elif msg.startswith("ERROR"):
                        raise SystemExit(msg+" — restart after checking inventory.")
        finally:
            for task in tasks:
                task.cancel()
            await asyncio.gather(*tasks,return_exceptions=True)
            writer.close()

async def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--server",default="ws://127.0.0.1:38281")
    parser.add_argument("--slot",default="DovahMotorways")
    parser.add_argument("--port",type=int,default=38282,help="Local mod TCP port")
    args = parser.parse_args()
    if "://" not in args.server:
        args.server = "ws://"+args.server
    args.password = args.key = None
    args.uuid = str(uuid.uuid4())
    while True:
        try:
            await session(args)
        except (OSError,ConnectionClosed,asyncio.TimeoutError) as e:
            print("Connection interrupted:",e,"Retrying in 5 seconds.")
            await asyncio.sleep(5)

if __name__=="__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass
