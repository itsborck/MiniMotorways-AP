# Mini Motorways Archipelago

An unofficial [Archipelago](https://archipelago.gg/) integration for
[Mini Motorways](https://store.steampowered.com/app/1127500/Mini_Motorways/).

Build road networks, unlock cities, and collect weekly upgrades while
playing alongside other Archipelago players.

> [!IMPORTANT]
> This project is currently in public testing. Bugs and compatibility
> issues may occur. Please report any issues through GitHub Issues.

## Features

- All 28 cities supported
- Randomized starting cities and city unlocks
- Progressive weekly rewards for each city
- Weekly and score-based location checks
- Configurable victory conditions
- Consumable filler items
- Configurable trap items
- Optional DeathLink support
- In-game connection menu
- Progress tracker with personal records
- Color-coded item notifications


## Compatibility

Currently, only **Classic (Normal) mode** is supported.

---

# Installation

## Requirements

- [Mini Motorways](https://store.steampowered.com/app/1127500/Mini_Motorways/)
- [MelonLoader](https://github.com/LavaGang/MelonLoader/releases) (tested working version 0.7.4)

## Setup

1. Install MelonLoader for Mini Motorways.
2. Download `MiniMotorways-Archipelago.zip` from the latest release.
3. Extract the ZIP into your Mini Motorways installation directory.
4. Merge the included folders and replace existing mod files.
5. Launch Mini Motorways through Steam.

To locate your installation directory, right-click Mini Motorways
in Steam and select **Manage → Browse local files**.

Your installation should contain:

```text
Mini Motorways/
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
> Back up your `UserData/Loader.cfg` before installation if you
> have customized your MelonLoader configuration.

---

# Connecting

1. Select **Archipelago** from the main menu.
2. Enter your server address, port, slot name, and optional password.
3. Select **Connect**.
4. Close the connection panel and select an unlocked city.
5. Start a Classic mode run.

The bundled Archipelago client starts automatically.

Reopen the Archipelago menu to view your progression tracker.

---

# How to Play

## Goal

Reach the configured number of trips in the required number of
different cities.

For example, a goal of 1,000 trips across 10 cities requires you
to reach 1,000 trips in each of 10 different cities.

Scores must be achieved within a single run. Completed cities are
saved between sessions.

Victory is automatically reported to Archipelago once the goal
is reached.

## Locations

| Location | Requirement |
| --- | --- |
| Weekly Checks | Complete a week in a city |
| Vanilla Unlock Checks | Reach an original city unlock score |

Weekly checks are sent regardless of whether the corresponding
weekly upgrade is unlocked.

Each location can only be completed once per seed.

## Items

### City Unlocks

Unlock additional cities for the current Archipelago seed.

### Progressive Weekly Rewards

Unlock additional weekly upgrade selections for a specific city.

For example, receiving two progressive weekly rewards for London,
with no starting rewards, allows you to select upgrades after
Weeks 1 and 2.

Locked upgrades are skipped automatically. The map continues
expanding and location checks remain available.

### Filler Items

Consumable resources are added directly to your inventory.

| Item | Quantity |
| --- | ---: |
| Road Tiles | 5 or 10 |
| Traffic Light | 1 |
| Roundabout | 1 |
| Bridge | 1 |
| Tunnel | 1 |
| Motorway | 1 |

Items received outside gameplay are queued until your next run.
Queued resources are delivered as you complete trips.

Consumed filler items are not restored when restarting a city.

### Traps

Optional traps introduce additional challenges throughout
your multiworld.

| Trap | Effect |
| --- | --- |
| Road Shortage | Removes up to 5 unused road tiles |
| Budget Cuts | Removes one random unused upgrade |

Traps replace eligible filler items and do not replace
progression items.

- Traps are disabled by default.
- Trap frequency and individual weights are configurable.
- Traps received outside gameplay are queued.
- Traps only target unused inventory.
- Trap notifications appear in red.

If no eligible resources are available, the trap has no effect.

### DeathLink

DeathLink is an optional feature that connects your deaths
with other participating Archipelago players.

- Losing an incomplete city sends a DeathLink.
- Receiving a DeathLink during active gameplay ends your run.
- Losing a city after reaching its goal score does not send a DeathLink.
- Replaying an already completed city does not send a DeathLink.
- Incoming DeathLinks can still affect completed cities.

DeathLink is disabled by default.

## Progress Tracker

The in-game Archipelago menu displays:

- Overall victory progress
- Unlocked cities
- Completed location checks
- Required trip score
- Individual city completion status
- Personal best scores and highest completed weeks
- Weekly rewards and completed weekly checks
- Upcoming score checks

Personal records are stored separately for each seed and slot.

## Item Notifications

Temporary in-game notifications appear when you receive city
unlocks, progressive weekly rewards, or filler items.

---

# Generating a Multiworld

The person generating the multiworld must install the custom APWorld.

1. Install [Archipelago](https://archipelago.gg/).
2. Download `mini_motorways.apworld` from the latest release.
3. Install it using Archipelago Launcher.
4. Download and customize `MiniMotorways.yaml`.
5. Place all player YAML files into the `Players` folder.
6. Select **Generate** in Archipelago Launcher.

To host online, upload the generated multiworld ZIP from the
`output` folder to [Archipelago.gg](https://archipelago.gg/uploads).

---

# Configuration

Example `MiniMotorways.yaml`:

```yaml
name: Player
game: Mini Motorways

Mini Motorways:
  progression_balancing: 50
  accessibility: items

  city_count: 28
  starting_city: any
  starting_city_count: 1

  weekly_checks: 8
  starting_weekly_rewards: 1
  vanilla_unlock_checks: true

  required_maps: 10
  normal_goal_score: 1000

  death_link: false

  traps: false
  trap_percentage: 15

  trap_weights:
    road_shortage: 60
    budget_cuts: 40
```

### Available Options

| Option | Description |
| --- | --- |
| `city_count` | Number of cities included in the seed |
| `starting_city` | Specific or randomized starting city |
| `starting_city_count` | Number of initially unlocked cities |
| `weekly_checks` | Weekly locations per city |
| `starting_weekly_rewards` | Initially unlocked weekly rewards |
| `vanilla_unlock_checks` | Enable original score-based checks |
| `required_maps` | Cities required for victory. Set to 0 for all |
| `normal_goal_score` | Required trips per city |
| `death_link` | Enable DeathLink |
| `traps` | Enable trap items |
| `trap_percentage` | Percentage of eligible filler items replaced by traps |
| `trap_weights` | Relative likelihood of each trap |

Trap weights do not need to total 100. Set an individual weight
to 0 to disable that trap.

The number of available filler and trap items depends on your
generation settings.

---

# Troubleshooting

### Archipelago button is missing

Verify that MelonLoader is installed and both DLL files are
present in the `Mods` folder.

### Game fails to launch

Verify that the included `UserData/Loader.cfg` is installed and
contains the following setting:

```toml
[unityengine]
mono_search_path_override = "MelonLoader/Dependencies/MonoBleedingEdgePatches"
```

### Unable to connect

Verify your server address, port, slot name, and password.
Ensure the room is active and the bundled client is installed.

### Missing items or upgrades

Verify that you are connected and playing Classic mode.
Complete another trip to process queued resources.

### Generation fails

Ensure the latest APWorld is installed and your YAML options
are valid.

### Debug Logging

Detailed debug logging is disabled by default.

To generate a diagnostic report:

1. Open the Archipelago menu.
2. Select **Enable Debug**.
3. Reproduce the issue.
4. Return to the Archipelago menu.
5. Select **Export Logs**.

A timestamped diagnostic log will be saved to your Desktop.
Debug logging automatically disables after a successful export.

If the game fails to launch or closes unexpectedly, retrieve
the standard MelonLoader log before launching the game again.

```text
Mini Motorways/MelonLoader/Latest.log
```

---

# Roadmap

- [x] City randomization
- [x] Progressive weekly rewards
- [x] Consumable filler items
- [x] Progress tracker
- [x] Item notifications
- [x] DeathLink support
- [x] Inventory traps
- [x] Debug log exporting
- [ ] Additional timed traps
- [ ] Configurable filler distribution
- [ ] Received item history
- [ ] In-game progress tracker shortcut
- [ ] Additional victory conditions
- [ ] Expert mode support

---

# Reporting Issues

When submitting an issue, please include:

- A description of the issue
- Steps to reproduce it
- Your operating system
- Your YAML configuration
- Relevant MelonLoader logs
- Screenshots, if applicable

Remove passwords and other sensitive information before sharing logs.

---

# AI Disclosure

This project was developed with assistance from OpenAI's ChatGPT
for code generation, debugging, refactoring, interface development,
Archipelago integration, and documentation.

Project direction, gameplay design, feature decisions, and in-game
testing were performed by the developer.

Community feedback, bug reports, and contributions are welcome.

---

# Credits

- [Dinosaur Polo Club](https://dinopoloclub.com/) — Mini Motorways
- [Archipelago](https://archipelago.gg/) — Multiworld randomizer framework
- [MelonLoader](https://github.com/LavaGang/MelonLoader) — Unity mod loader
- [Harmony](https://github.com/pardeike/Harmony) — Runtime patching
- [Mini Metro Archipelago](https://github.com/Slimm160/Mini-Metro-Archipelago) — Inspiration

## Disclaimer

This is an unofficial, fan-made project and is not affiliated with
or endorsed by Dinosaur Polo Club or the Archipelago development team.

All trademarks and game assets belong to their respective owners.