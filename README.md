# Mini Motorways Archipelago

**In development · Windows / Steam**

Start in one randomly chosen city. Complete trips to send items into an
[Archipelago](https://archipelago.gg/) multiworld, then use the city unlocks and
supplies you receive to build networks across all 28 cities.

## How to play

1. Join your room from the **Archipelago** button on the main menu.
2. Check the starting city shown in the connection panel. Close the panel and
   start that city in **Classic** mode, labeled `Normal` in the log.
3. Complete trips. Each milestone is a location check that can send an item to
   you or another player.
4. When you receive an item such as **Unlock Cairns**, reopen city selection to
   play it.

**Goal** — Reach your configured score in every city. The default is **100 trips
in each of 28 cities**. The client records your best score per city, so separate
attempts do not add together.

| Per-city milestones                         | Checks per city | Total checks |
| ------------------------------------------- | --------------: | -----------: |
| 1, 5, 10, 25, 50, 100, 250, 500, 750, 1,000 |              10 |          280 |

Checks above your goal still matter. For example, a city unlock can be at 500
trips even when your goal is 100. Each location counts once per seed.

### What you can receive

| Reward                         | Effect                                        |
| ------------------------------ | --------------------------------------------- |
| Unlock [City]                  | Opens that city for the current seed and slot |
| 10 Road Tiles or 20 Road Tiles | Adds roads to the active run                  |
| Motorway, Bridge or Roundabout | Adds one of the named upgrade                 |
| Traffic Lights                 | Adds two traffic lights                       |

The standard pool contains **27 city unlocks and 253 supply items**. Your
starting city is already open. Tunnel is registered in the item table but
currently has no weight in the standard pool.

City access persists across runs. Supplies are delivered once and do not
replenish when you restart. If the game is paused or you're in the menu, resume
active gameplay to process queued supplies.

## Installation

You’ll need Mini Motorways on Steam for Windows,
[MelonLoader](https://github.com/LavaGang/MelonLoader) and
[Archipelago](https://github.com/ArchipelagoMW/Archipelago) for generating
multiworlds.

### 1. Set up the game

In Steam, right-click **Mini Motorways → Manage → Browse local files**. This is
your game folder. Install MelonLoader for the game's **x86** architecture, then
launch and close the game once.

If startup fails with `Could not find a field with name CharSet`, use the
following Steam launch option. Adjust the path to match your Steam library.

```text
--melonloader.monosearchpathoverride "C:\Program Files (x86)\Steam\steamapps\common\Mini Motorways\MelonLoader\Dependencies\MonoBleedingEdgePatches"
```

This was the working configuration on the tested build. Leave the game's
original managed DLLs in place.

### 2. Install both mods

Close the game before replacing files. Keep backups outside the Mods folder.

| File                                            | Destination relative to the game folder |
| ----------------------------------------------- | --------------------------------------- |
| Core gameplay mod                               | `Mods/MiniMotorwaysAP.dll`              |
| Native menu and city locks                      | `Mods/NativeMenu.dll`                   |
| Multi-city Python client                        | `UserData/APMenu/NativeClient.py`       |
| Text file containing the Python executable path | `UserData/APMenu/python.txt`            |

**Both DLLs are required.** The menu project builds only `NativeMenu.dll`. If
you have the gameplay source, build `MiniMotorwaysAP.csproj` separately and keep
the working gameplay DLL installed.

To build the menu from source, install the
[.NET SDK](https://dotnet.microsoft.com/download), put `CityLocks.cs` beside
`NativeMenu.csproj`, and run this from that directory.

```bash
dotnet build NativeMenu.csproj -c Release
```

For a custom Steam library, specify the game folder.

```bash
dotnet build NativeMenu.csproj -c Release "-p:GameDir=D:\SteamLibrary\steamapps\common\Mini Motorways"
```

Copy `NativeMenu.dll` from the target framework folder under `bin/Release` into
`Mods`. Only keep one copy of each mod DLL there.

### 3. Configure Python

Use [Python](https://www.python.org/downloads/windows/). In a terminal, run both
commands with the same interpreter.

```bash
python -m pip install websockets
python -c "import sys, websockets; print(sys.executable)"
```

Create `UserData/APMenu/python.txt` and paste the printed path to `python.exe`
on one line without quotation marks. Check that Windows hasn't added another
`.txt` extension.

The menu starts the Python helper automatically. Close any standalone test
client, old overlay or command-line client before connecting.

## Generate a multiworld

If someone else hosts your game, send them your player YAML and make sure
they're using the multi-city APWorld. Only the person generating the seed needs
to perform these steps.

1. Close Archipelago Launcher. Place `mini_motorways.apworld` in
   `custom_worlds`, keeping only one copy of the Mini Motorways world.
2. Save the example below as a YAML file in `Players`. Choose a unique name for
   your slot.
3. Open Archipelago Launcher and select **Generate**. Host the generated
   multiworld and share the server address and port with your players.

```yaml
name: Motorist
game: Mini Motorways

Mini Motorways:
  goal_score: 100
  accessibility: items
```

`goal_score` accepts **100–1,000** and defaults to **100**. It sets the target
for each city. The 28 cities and 10 milestones per city are fixed. Changing the
YAML requires generating a new seed.

## Connect in-game

Open **Archipelago** on the main menu before opening city selection.

| Field                 | What to enter                                |
| --------------------- | -------------------------------------------- |
| Server IP or hostname | `archipelago.gg` or your host's address      |
| Room port             | The port shown on your Archipelago room page |
| Slot name             | The exact YAML name, such as `Motorist`      |
| Password              | Leave blank unless the room requires one     |

Click **Connect** and wait for **Connected** and your starting city. On a fresh
seed, expect **1/28 open**. Click **Close** to keep playing. Use **Disconnect**
to restore vanilla city access.

The helper uses secure WebSockets automatically for `archipelago.gg`. For
another secure server, enter `wss://hostname` and supply its port separately.
The menu remembers the host, port and slot. It does not save the password.

The gameplay mod listens on `127.0.0.1:38282` for the local helper. Leave this
address alone and enter the Archipelago room port in the menu. No port
forwarding is needed for the local connection.

## Troubleshooting

| Symptom                                 | What to check                                                                                                                                                                           |
| --------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| No Archipelago button                   | Confirm both DLLs loaded. Check `[AP MENU] Screen:` in the log. If automatic detection missed the main menu, put its exact full class name in `UserData/APMenu/screen.txt` and restart. |
| Helper fails to start                   | Verify `python.txt`, `NativeClient.py` and the Python dependency using the commands above.                                                                                              |
| Connected but no rewards                | Return to an unlocked Classic run and unpause. Close any older client holding the local connection.                                                                                     |
| New city still looks locked             | Leave city selection and reopen it. Check the open-city count and the latest `[AP GUARD]` lines.                                                                                        |
| A locked city looks playable            | Try selecting it. The lock artwork can lag behind access. A blocked action logs `[AP GUARD] BLOCK`.                                                                                     |
| Client asks for a fresh city seed       | Check that the host generated the 280-location world using the matching APWorld.                                                                                                        |
| An item was interrupted during delivery | Follow the recovery steps below before reconnecting.                                                                                                                                    |

### Recover an interrupted reward

The client stores best scores, permits and delivery progress under
`%USERPROFILE%\.mini-motorways-ap`, separately for each seed, team and slot.
Keep these files to avoid replaying items.

If the client reports a pending reward, disconnect the menu helper, inspect your
inventory, then run this from `UserData/APMenu` with the game open.

```bash
python NativeClient.py --resolve
```

Enter the same host, port and slot. Type `received` if the item already arrived,
`retry` if it did not, or `quit` if unsure. Close the recovery client before
reconnecting through the menu.

## Known limits

- Use Classic mode. Continue, challenges and alternate entry paths have not been
  fully tested.
- The APWorld models city access during generation. The Python client reports
  victory after every city reaches the score target. Full completion still needs
  end-to-end verification.
- The mod overrides city access during a session. Normal gameplay may still
  update vanilla scores and saves.
- Weekly checks, permanent supply bonuses, traps and DeathLink are not included.

## Credits

An unofficial community integration for Mini Motorways by Dinosaur Polo Club.
Built with [Archipelago](https://github.com/ArchipelagoMW/Archipelago),
[MelonLoader](https://github.com/LavaGang/MelonLoader) and
[Harmony](https://github.com/pardeike/Harmony). Inspired by
[Mini Metro Archipelago](https://github.com/Slimm160/Mini-Metro-Archipelago).
