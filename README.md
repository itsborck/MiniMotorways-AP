# Mini Motorways Archipelago

An unofficial [Archipelago](https://archipelago.gg/) integration for
[Mini Motorways](https://store.steampowered.com/app/1127500/Mini_Motorways/).

Build road networks, unlock cities, and collect progressive weekly upgrades
while playing alongside other Archipelago players.

> [!IMPORTANT]
> This project is currently in public testing. Bugs and compatibility
> issues may occur. Please report any issues you encounter through
> GitHub Issues.

## Features

- All 28 cities supported
- Randomized starting cities
- Configurable city selection
- Multiple starting cities
- Randomized city unlocks
- Progressive weekly rewards for each city
- Weekly location checks
- Optional vanilla city unlock score checks
- Configurable victory conditions
- Native Archipelago connection menu
- Automatic reconnection
- Persistent progression
- Saved-game restoration
- Bundled Archipelago client

## Supported Platforms

| Platform | Supported |
| --- | --- |
| Windows (Steam) | Yes |
| macOS | No |
| Linux | Untested |
| Mobile | No |
| Nintendo Switch | No |

## Supported Game Modes

| Game Mode | Supported |
| --- | --- |
| Classic / Normal | Yes |
| Expert | Planned |
| City Challenges | Planned |
| Endless | No |
| Creative | No |
| Daily Challenges | No |
| Weekly Challenges | No |

---

# Installation

## Requirements

- [Mini Motorways](https://store.steampowered.com/app/1127500/Mini_Motorways/)
- [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (tested working on 0.7.4)

The default Mini Motorways installation directory is:

```text
C:\Program Files (x86)\Steam\steamapps\common\Mini Motorways
```

You can locate your installation directory through Steam by selecting:

**Mini Motorways → Manage → Browse local files**

## Install the Archipelago mod

1. Download `MiniMotorways-Archipelago.zip` from the latest release.
2. Close Mini Motorways.
3. Extract the contents of the ZIP into your Mini Motorways installation directory.
4. Merge the included folders with the existing folders.

Your installation should look like this:

```text
Mini Motorways/
├── Mini Motorways.exe
├── Mini Motorways_Data/
├── MelonLoader/
├── Mods/
│   ├── client.dll
│   └── NativeMenu.dll
└── UserData/
    ├── Loader.cfg
    └── APMenu/
        ├── MiniMotorwaysClient.exe
        └── _internal/
```

> [!WARNING]
> If you already have a customized `UserData/Loader.cfg`, back it up
> before installing. You can manually merge the required setting
> instead of replacing your existing configuration.

The required MelonLoader configuration is:

```toml
[unityengine]
mono_search_path_override = "MelonLoader/Dependencies/MonoBleedingEdgePatches"
```

Keep the entire `_internal` directory alongside
`MiniMotorwaysClient.exe`.


# Connecting to Archipelago

1. Launch Mini Motorways through Steam.
2. Select **Archipelago** from the main menu.
3. Enter your connection information.
4. Select **Connect**.
5. Wait for the connection to complete.
6. Close the connection panel and select your starting city.

| Field | Description |
| --- | --- |
| Server | Archipelago server address |
| Port | Archipelago room port |
| Slot Name | Your player name from your YAML |
| Password | Optional room password |

### Example connection

```text
Server: archipelago.gg
Port: 12345
Slot Name: Player
Password:
```

For locally hosted games, use `127.0.0.1` as the server address and
the port provided by your Archipelago server.

The bundled client starts automatically when you connect.

No additional client application needs to be opened manually.

---

# How to Play

At the beginning of a randomizer, you will have access to one or more
starting cities.

Other cities remain locked until you receive their corresponding
Archipelago unlock items.

Start an available city in **Classic mode** and complete weeks to send
location checks into the multiworld.

As you play, you can receive new cities and progressive weekly rewards
from yourself or other players.

## City Unlocks

Each city has its own unlock item.

Examples:

- Unlock Los Angeles
- Unlock Tokyo
- Unlock London
- Unlock Manila
- Unlock Rio de Janeiro

Receiving a city unlock makes that city available for the current
Archipelago seed.

City unlocks persist between runs and are restored when reconnecting.

If a newly unlocked city does not immediately appear available,
reopen the city selection screen.

## Progressive Weekly Rewards

Weekly upgrades are randomized independently for each city.

Receiving a Progressive Weekly Rewards item increases the number of
weekly upgrade selections available in that city.

For example, receiving:

```text
Los Angeles - Normal - Progressive Weekly Rewards
```

three times allows you to select upgrades after completing the first
three weeks in Los Angeles.

| Completed Week | Location Check | Weekly Upgrade |
| --- | --- | --- |
| Week 1 | Yes | Yes |
| Week 2 | Yes | Yes |
| Week 3 | Yes | Yes |
| Week 4 | Yes | No |
| Week 5 | Yes | No |
| Week 6 | Yes | No |
| Week 7 | Yes | No |
| Week 8 | Yes | No |

This example assumes eight weekly checks are enabled.

When a weekly reward is locked, the game continues normally without
presenting the upgrade selection screen.

The map will continue expanding, and you can continue earning location
checks.

Progressive weekly rewards:

- Are specific to each city.
- Stack when received multiple times.
- Persist when restarting a city.
- Are restored when reconnecting.
- Do not automatically grant upgrades for previously skipped weeks.

Starting road tiles and other initial resources remain unchanged.

## Weekly Location Checks

Completing a week sends a location check to Archipelago, regardless of
whether you have unlocked that week's upgrade.

Example locations:

```text
Los Angeles - Normal - Complete Week 1
Los Angeles - Normal - Complete Week 2
Los Angeles - Normal - Complete Week 3
Tokyo - Normal - Complete Week 1
London - Normal - Complete Week 1
```

Each location can only be completed once per Archipelago seed.

Restarting a city allows you to attempt additional weeks without
duplicating completed checks.

## Vanilla Unlock Checks

When enabled, the original score requirements used to unlock cities
in Mini Motorways become additional Archipelago locations.

Completing one of these requirements sends a location check.
City access is controlled separately by randomized city unlock items.

| Required Trips | Cities |
| ---: | --- |
| 200 | Los Angeles, Beijing, Tokyo, Dar es Salaam, London |
| 250 | Moscow, Munich, Zurich, Manila, Rio de Janeiro |
| 300 | London, Dubai, Mexico City, Wellington, Warsaw, Chiang Mai |
| 350 | Lisbon, Busan, Reykjavik, Vancouver, Cairns |
| 400 | Mumbai, Copenhagen, Hong Kong, Cape Town, Istanbul, Singapore |

London contains two separate score checks.

New York City and Rome have weekly checks but no additional vanilla
unlock score checks.

Enabling this option adds up to **27 additional locations**.

---

# Items

| Item | Description |
| --- | --- |
| Unlock [City] | Grants access to the specified city. |
| [City] - Normal - Progressive Weekly Rewards | Unlocks an additional weekly upgrade selection for the specified city. |
| Nothing | A filler item with no gameplay effect. |

Weekly upgrades are selected through the game's original weekly
upgrade selection system.

Road tiles, motorways, bridges, tunnels, roundabouts, and traffic
lights can be obtained through those upgrade selections.

---

# Victory Conditions

Your objective is to reach a configurable number of trips in a
configurable number of different cities.

For example:

```yaml
required_maps: 10
normal_goal_score: 1000
```

You must reach at least 1,000 trips in each of 10 different cities.

| City | Score | Completed |
| --- | ---: | --- |
| Los Angeles | 1,250 | Yes |
| Beijing | 1,032 | Yes |
| Tokyo | 847 | No |
| London | 1,104 | Yes |
| Manila | 632 | No |

In this example, your victory progress would be **3/10**.

Scores must be reached within a single run. Scores from separate
attempts are not added together.

Once a city reaches its required score, it remains completed for
that Archipelago seed.

You can continue playing after reaching the required score to
collect additional location checks.

Once your victory requirements are satisfied, completion is
automatically reported to Archipelago.

Depending on the server's configuration, remaining locations may
also be released automatically.

---

# YAML Configuration

Download the included `MiniMotorways.yaml` file and customize it
before generating your multiworld.

## Example YAML

```yaml
name: Player

game: Mini Motorways

description: Mini Motorways Archipelago

Mini Motorways:

  progression_balancing: 50
  accessibility: items

  city_count: 28
  starting_city: any
  starting_city_count: 1

  weekly_checks: 8
  starting_weekly_rewards: 0

  vanilla_unlock_checks: true

  required_maps: 10
  normal_goal_score: 1000
```

## Available Options

| Option | Values | Example |
| --- | --- | --- |
| `city_count` | 1–28 | 28 |
| `starting_city` | `any` or a city name | `any` |
| `starting_city_count` | 1–28 | 1 |
| `weekly_checks` | 1–20 | 8 |
| `starting_weekly_rewards` | 0–20 | 0 |
| `vanilla_unlock_checks` | `true` / `false` | `true` |
| `required_maps` | 0–28 | 10 |
| `normal_goal_score` | 100–10,000 | 1000 |

### City Count

Determines how many cities are included in the randomizer.

Cities outside the selected pool will not be required for progression
or victory.

```yaml
city_count: 15
```

### Starting City

Determines which city is available at the beginning of the game.

Use `any` to select a random starting city.

```yaml
starting_city: los_angeles
```

<details>
<summary>Available starting cities</summary>

| City | YAML Value |
| --- | --- |
| Random | `any` |
| Los Angeles | `los_angeles` |
| Beijing | `beijing` |
| Mexico City | `mexico_city` |
| Dar es Salaam | `dar_es_salaam` |
| Moscow | `moscow` |
| Tokyo | `tokyo` |
| Munich | `munich` |
| Manila | `manila` |
| Zurich | `zurich` |
| Rio de Janeiro | `rio_de_janeiro` |
| Dubai | `dubai` |
| Wellington | `wellington` |
| Warsaw | `warsaw` |
| Chiang Mai | `chiang_mai` |
| Lisbon | `lisbon` |
| Busan | `busan` |
| London | `london` |
| Mumbai | `mumbai` |
| New York City | `new_york_city` |
| Reykjavik | `reykjavik` |
| Vancouver | `vancouver` |
| Cairns | `cairns` |
| Copenhagen | `copenhagen` |
| Hong Kong | `hong_kong` |
| Cape Town | `cape_town` |
| Istanbul | `istanbul` |
| Singapore | `singapore` |
| Rome | `rome` |

</details>

### Starting City Count

Determines how many cities are initially available.

Additional starting cities are randomly selected.

```yaml
starting_city_count: 3
```

This value cannot exceed `city_count`.

### Weekly Checks

Determines how many weekly locations are available in each city.

```yaml
weekly_checks: 8
```

Completing additional weeks beyond this limit does not generate
additional weekly checks.

### Starting Weekly Rewards

Determines how many weekly upgrade selections are initially available
for every included city.

```yaml
starting_weekly_rewards: 2
```

This allows players to receive upgrades after Weeks 1 and 2 without
collecting any progressive weekly reward items.

This value cannot exceed `weekly_checks`.

### Vanilla Unlock Checks

Enables additional score-based locations using the original city
unlock requirements.

```yaml
vanilla_unlock_checks: true
```

Keeping this option enabled is recommended during public testing.

### Required Maps

Determines how many different cities must reach the required score.

```yaml
required_maps: 10
```

Setting this value to `0` requires every included city.

The required number cannot exceed `city_count`.

### Goal Score

Determines the number of trips required to complete a city.

```yaml
normal_goal_score: 1000
```

Higher values increase the difficulty and expected length of the
randomizer.

# Troubleshooting

## The Archipelago button is missing

Make sure MelonLoader is installed correctly and both mod DLLs are
present.

```text
Mods/client.dll
Mods/NativeMenu.dll
```

Verify that you installed the x86 version of MelonLoader.

## The game fails to launch with a CharSet error

If MelonLoader reports the following error:

```text
System.Reflection.CustomAttributeFormatException:
Could not find a field with name CharSet
```

Open:

```text
UserData/Loader.cfg
```

Verify that it contains:

```toml
[unityengine]
mono_search_path_override = "MelonLoader/Dependencies/MonoBleedingEdgePatches"
```

Also verify that the corresponding MelonLoader dependency folder
exists.

## The client cannot start

Verify that both of the following exist:

```text
UserData/APMenu/MiniMotorwaysClient.exe
UserData/APMenu/_internal/
```

The executable requires the bundled `_internal` directory.

Re-extract the complete release ZIP if any files are missing.

## Unable to connect to Archipelago

Verify that:

- The Archipelago room is running.
- The server address is correct.
- The port matches your room.
- The slot name matches your YAML player name.
- The room password is correct.

For password-protected remote servers, use a secure WebSocket
connection by entering a `wss://` server address when supported.

The local mod communicates with its bundled client through
`127.0.0.1:38282`.

This address is reserved for internal communication. Enter your
Archipelago room's address and port in the connection menu.

## Cities are locked

Only starting cities and cities unlocked through received items
are available while connected to Archipelago.

Reopen the city selection screen after receiving a city unlock.

## Weekly upgrade screens are missing

This is expected when you have reached the limit of your unlocked
weekly rewards.

Check whether you have received Progressive Weekly Rewards for
the city you are currently playing.

## Generation fails

Some restrictive configurations may result in an Archipelago
`FillError`.

If this happens, try:

- Enabling vanilla unlock checks.
- Increasing the starting city count.
- Increasing starting weekly rewards.
- Generating a new seed.

## Where are the logs?

MelonLoader logs can be found in:

```text
Mini Motorways/MelonLoader/Latest.log
```

Include relevant log information when reporting an issue.

Remove any sensitive information before uploading logs.

---

# Known Issues and Limitations

- This integration is currently intended for Windows and Steam.
- Only Classic / Normal mode is supported.
- Saved-run restoration is experimental.
- Restrictive generation settings may cause generation failures.
- Some city unlocks may require reopening the city selection screen.
- Very high score requirements combined with limited weekly rewards
  may be difficult to complete.
- In-game item notifications are not yet implemented.
- Dedicated in-game progression tracking is not yet implemented.



# Roadmap

- [x] Native Archipelago connection menu
- [x] Randomized city unlocks
- [x] Progressive weekly rewards
- [x] Weekly location checks
- [x] Vanilla score locations
- [x] Configurable victory conditions
- [x] Inventory synchronization
- [x] Saved-run restoration
- [ ] Improved generation reliability
- [ ] In-game item notifications
- [ ] In-game location notifications
- [ ] In-game progression tracker
- [ ] City-specific weekly reward indicators
- [ ] Expert Mode support
- [ ] City Challenge support
- [ ] Additional randomizer options

---

# Reporting Issues

Please include the following information when submitting a GitHub
issue:

- A description of the problem.
- Steps to reproduce the problem.
- Expected behavior.
- Actual behavior.
- Relevant MelonLoader logs.
- Your player YAML, if applicable.
- Screenshots or recordings, if helpful.

Never include your Archipelago server password.

---

# Credits

- [Dinosaur Polo Club](https://dinopoloclub.com/) — Mini Motorways
- [Archipelago](https://github.com/ArchipelagoMW/Archipelago) —
  Multiworld randomizer framework
- [MelonLoader](https://github.com/LavaGang/MelonLoader) —
  Unity mod loader
- [Harmony](https://github.com/pardeike/Harmony) —
  Runtime method patching
- [Mini Metro Archipelago](https://github.com/Slimm160/Mini-Metro-Archipelago) —
  Inspiration for this project

## Disclaimer

This is an unofficial, community-developed modification for
Mini Motorways.

This project is not affiliated with or endorsed by Dinosaur Polo Club
or the Archipelago development team.

A legitimate copy of Mini Motorways is required to play.