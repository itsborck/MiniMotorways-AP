"""City prototype. Python 3.10+, pip install websockets==16.0. Run one copy."""
import argparse, asyncio, getpass, hashlib, json, uuid
from pathlib import Path
from websockets.asyncio.client import connect
from websockets.exceptions import ConnectionClosed

CITIES = "LosAngeles Beijing MexicoCity DarEsSalaam Moscow Tokyo Munich Manila Zurich RioDeJaneiro Dubai Wellington Warsaw ChiangMai Lisbon Busan London Mumbai NewYorkCity Reykjavik Vancouver Cairns Copenhagen HongKong CapeTown Istanbul Singapore Rome".split()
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
                    raise ValueError("Enter the room password.")
                await send("Connect", game="Mini Motorways", name=args.slot,
                           password=args.password, uuid=args.uuid, tags=["AP"],
                           items_handling=7, slot_data=True,
                           version=dict(major=0,minor=6,build=7,**{"class":"Version"}))
            elif p["cmd"] == "ConnectionRefused":
                raise ValueError(str(p["errors"]))
            elif p["cmd"] == "Connected":
                break
        slot = p["slot_data"]
        missing = set(p["missing_locations"])
        expected={BASE+100*i+j for i in range(len(CITIES)) for j in range(len(STEPS))}
        if (slot.get("city_version")!=2 or slot.get("cities")!=CITIES or
            slot.get("starting_city") not in CITIES or slot.get("score_thresholds")!=STEPS or
            missing.union(p["checked_locations"])!=expected):
            raise ValueError("Generate a fresh v0.2 city seed.")
        start=slot["starting_city"]
        goal = int(slot["goal_score"])
        key = json.dumps(["cities2",seed,p["team"],p["slot"]])
        if args.key and key != args.key:
            raise ValueError("Seed or slot changed. Restart for the new game.")
        args.key = key
        HOME.mkdir(exist_ok=True)
        path = HOME/(hashlib.sha256(key.encode()).hexdigest()+".json")
        state = json.loads(path.read_text()) if path.exists() else dict(index=0, pending=None, best={}, permits=[])
        def save():
            tmp = path.with_suffix(".tmp")
            tmp.write_text(json.dumps(state))
            tmp.replace(path)
        args.log("AP connected:",seed,args.slot,"Goal:",goal,"State:",path)
        if state["pending"]:
            args.log("Unconfirmed grant:", state["pending"])
            answer = input("Check inventory. Type received, retry or quit: ")
            if answer == "received":
                state["index"] += 1
            elif answer != "retry":
                raise ValueError("Grant left pending.")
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
                raise ValueError("Unexpected local server.")
            allowed={start,*state["permits"]}
            def announce():
                args.log("CITIES "+",".join([start]+sorted(allowed-{start})))
            announce()
            async def command(text):
                writer.write((text+"\n").encode())
                await writer.drain()
            won = False
            async def report(city,score):
                nonlocal won
                if city not in allowed: return
                best=state["best"]
                if score>best.get(city,0):
                    best[city]=score
                    save()
                base=BASE+100*CITIES.index(city)
                ids=[base+i for i,n in enumerate(STEPS) if n<=score and base+i in missing]
                if ids:
                    await send("LocationChecks",locations=ids)
                    missing.difference_update(ids)
                    args.log("Sent checks:",city,[STEPS[i-base] for i in ids])
                if not won and all(c in allowed and best.get(c,0)>=goal for c in CITIES):
                    await send("StatusUpdate",status=30)
                    won=True
                    args.log("Goal sent!")
            for c,v in list(state["best"].items()):
                await report(c,v)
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
                        if p["index"] == 0:
                            queue.clear()
                        for i,item in enumerate(p["items"],p["index"]):
                            code=(item["item"] if isinstance(item,dict) else item[0])-BASE
                            if 100<=code<100+len(CITIES):
                                allowed.add(CITIES[code-100])
                                reward=None
                            elif 0<=code<len(ITEMS):
                                reward=ITEMS[code]
                            else:
                                raise ValueError("Unknown item ID "+str(code+BASE))
                            if i>=state["index"]:queue[i]=reward
                        state["permits"]=sorted(allowed-{start})
                        while state["index"] in queue and queue[state["index"]] is None:
                            del queue[state["index"]]
                            state["index"]+=1
                        save()
                        announce()
                        if queue:await status()
                    elif p["cmd"] in ("InvalidPacket","ConnectionRefused"):
                        raise ValueError(str(p))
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
                        if len(parts)==5 and parts[1] in allowed and parts[2]=="Normal" and parts[4]=="True":
                            await report(parts[1],int(parts[3]))
                            reward = queue.get(state["index"])
                            if reward and not state["pending"]:
                                state["pending"] = reward
                                save()
                                args.log("Sending",reward)
                                await command("ITEM "+reward)
                    elif msg.startswith("SUCCESS ") and msg[8:] == state["pending"]:
                        args.log("Confirmed",msg[8:])
                        queue.pop(state["index"],None)
                        state.update(index=state["index"]+1,pending=None)
                        while state["index"] in queue and queue[state["index"]] is None:
                            del queue[state["index"]]
                            state["index"]+=1
                        save()
                        await status()
                    elif msg.startswith("ERROR"):
                        raise ValueError(msg+" — restart after checking inventory.")
        finally:
            for task in tasks:
                task.cancel()
            await asyncio.gather(*tasks,return_exceptions=True)
            writer.close()


import os, re, types, ipaddress

def endpoint(host,port):
    host=host.strip()
    secure=host.lower().startswith("wss://")
    host=re.sub(r"^wss?://","",host,flags=re.I).strip("[]").lower()
    try:
        ip=ipaddress.ip_address(host)
        if ip.version==6: host="["+str(ip)+"]"
    except ValueError:
        if not re.fullmatch(r"[a-z0-9][a-z0-9.-]*",host) or ".." in host:
            raise ValueError("Enter only the IP or host. Use the separate port field.")
    if not port.isdecimal() or not 1<=int(port)<=65535:
        raise ValueError("Port must be 1 to 65535.")
    scheme="wss" if secure or host=="archipelago.gg" else "ws"
    return f"{scheme}://{host}:{int(port)}"

import base64, sys

async def start():
    if "--resolve" in sys.argv:
        raw=[input("Server: "),input("Port: "),input("Slot: "),getpass.getpass("Optional password: ")]
    else:
        raw=[base64.b64decode(sys.stdin.buffer.readline().decode("utf-8-sig").strip(),validate=True).decode() for _ in range(4)]
    host,port,slot,password=raw
    url=endpoint(host,port)
    if password and url.startswith("ws://") and host not in ("127.0.0.1","localhost"):
        raise ValueError("For a password use wss:// or localhost.")
    def log(*fields):
        if fields[0]=="Unconfirmed grant:" and "--resolve" not in sys.argv:
            raise ValueError("Pending reward. Run NativeClient.py --resolve")
        if fields[0]=="AP connected:": print("Room joined. Waiting for game...",flush=True)
        elif fields[0].startswith("Mod connected"): print("Connected",flush=True)
        else: print(*fields,flush=True)
    args=types.SimpleNamespace(server=url,slot=slot,password=password or None,key=None,
        uuid=str(uuid.uuid4()),port=38282,log=log)
    while True:
        try: await session(args)
        except (OSError,ConnectionClosed,asyncio.TimeoutError) as ex:
            print("Retrying: "+str(ex)[:95],flush=True)
            await asyncio.sleep(5)

if __name__=="__main__":
    try: asyncio.run(start())
    except Exception as e:
        print("Error: "+str(e)[:115],flush=True)
        sys.exit(1)
