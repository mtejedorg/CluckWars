# 🐔 Cluck Wars

**Four chickens, one farm, forty-five seconds.** A fast four-player free-for-all for PC and mobile: collect food, bank it at your base, and rob everyone else blind before the clock runs out. No health bars, no grinding a rival down: every fight is about taking their food and buying time.

![Mid-match capture with the touch layout](docs/site/assets/hero.jpg)

**Play-ready alpha** on Windows and Android (Google Play internal testing) · **Site:** <https://mtejedorg.github.io/CluckWars/> · [Mechanics](https://mtejedorg.github.io/CluckWars/mechanics.html) · [Tech](https://mtejedorg.github.io/CluckWars/tech.html)

---

## Why it is worth a look

- **A match a minute.** 45-second rounds, first to bank 40 food wins. Short enough for a bus stop, dense enough that every second is a decision: farm, carry, steal or defend.
- **Combat that is about the economy, not hit points.** There is no basic attack and no health. Every interaction is a steal or a control effect (slow, stuck, stun), so a won fight turns straight into food.
- **Readable on a phone, deep on a PC.** One stick and four ability buttons. Eight specializations with fixed four-ability kits give each bird a clear identity that reads at a glance.
- **Balanced by measurement, not by feel alone.** Every class stat is solved against a Solo Clear Time target and checked by the Balance Oracle, a pure-C# match simulator that plays thousands of four-chicken matches on the real map with the shipped data.
- **Built to grow.** Networking, backend, audio, input and logging sit behind interfaces, so the jump from the current peer-hosted mode to dedicated servers, live services and progression is a planned path, not a rewrite.

---

## The game

| | |
|---|---|
| Players | 4, free-for-all, any mix of humans and CPU birds |
| Match | 45 s, or until someone banks 40 food |
| Map | 140 food in tiered piles that never respawn; radial walls with one opening each make a safe lap and a risky lap |
| Last 10 seconds | One comeback event per round: Golden Pile, Underdog Surge or Restock |
| Ties | Food, then KOs; a true tie crowns every bird at the top |

### Four classes, eight specializations

| Class | Fantasy | Specializations |
|---|---|---|
| **Fatty** | "Slow, but it all fits in the beak." One huge sweep, barely returns. | Bulwark, Hoarder |
| **Speedy** | "If you can't catch me, you can't rob me." Many small loads, roams wide. | Featherfoot, Slippery |
| **Warrior** | "The farm is a battlefield." Mid stats, leans on the kit. | Bully, Enforcer |
| **Sneaky** | "Blink and your food is gone." Never farms: robs, hunts and executes. | Spoiler, Thief |

Each specialization grants a passive and a fixed kit of four abilities in a fixed slot order (income, movement, flex, main attack). Exact numbers, read from the shipped game data, are on the [mechanics page](https://mtejedorg.github.io/CluckWars/mechanics.html).

![Gear Up screen](docs/site/assets/loadout.jpg)

---

## What is built

- **Full match loop** online and offline: lobby, character select, 3-2-1 intro, HUD, end screen, play again.
- **Online multiplayer** with Photon Fusion 2 in Shared Mode (any device can host), plus solo games against CPU birds that play every kit.
- **Eleven abilities and eight specialization passives**, all data-driven ScriptableObjects, with instant preview on hold, fire on release, touch and gamepad input.
- **Feedback layer**: floating pops, steal kernels, rival tags and status badges, each tested and documented.
- **Balance tooling**: the Balance Oracle, a match simulator, a delta format for balance proposals and a Kit Lab page to tune kits.
- **One-button builds** for Windows, Android APK and the Play Store bundle, with build numbers and release-candidate tags.
- **4,600+ automated EditMode tests** plus Python tests for the balance tools.

## Where it goes next

The demo is a base, not the full game. The planned paths are documented in the repository:

1. **Playtesting** with humans to tune the feel and the arena size ([roadmap](docs/ROADMAP.md)).
2. **Progression and onboarding**: a progression system (ramp, identity, journal, weekly goals) already exists on its own branch and returns after the alpha.
3. **Dedicated servers**: Photon Fusion Server Mode for authoritative online play ([ADR 0002](docs/adr/0002-server-mode-migration-plan.md)).
4. **Live services**: Unity Gaming Services behind `IUGSService` for accounts, economy and remote config.
5. **iOS**: the Xcode export is supported and switched off until a Mac build is set up.

---

## Tech

| Layer | Choice |
|---|---|
| Engine | Unity 6 (6000.3 LTS), C#, URP, orthographic isometric camera |
| Networking | Photon Fusion 2: Shared Mode now, Server Mode after funding |
| Architecture | MonoBehaviour, Zenject (Extenject) dependency injection, UI Toolkit menus |
| Backend | Unity Gaming Services behind `IUGSService` |
| Platforms | Windows and Android; iOS export ready |

Gameplay code never calls Fusion, UGS, Unity input or audio directly; each sits behind an interface bound in one installer. More on the [tech page](https://mtejedorg.github.io/CluckWars/tech.html).

## How it is made

Cluck Wars is designed and built solo by Maestro with AI coding agents (Claude Code). The agents plan, implement, review and test under written rules (`docs/CONVENTIONS.md`), drive the Unity Editor through a Unity MCP bridge, and keep the design, state and backlog documents current after every change. The repository is the record of that workflow: about 700 commits in under two months, with every decision traceable in `docs/`.

---

## Documentation

| If you want… | Read |
|---|---|
| The design and its reasoning | [GDD](docs/GDD.md) · [Art direction](docs/ART.md) |
| The technical design | [TDD](docs/TDD.md) · [Architecture](docs/ARCHITECTURE.md) · [ADRs](docs/adr/) |
| Where the project stands today | [State](docs/STATE.md) · [Roadmap](docs/ROADMAP.md) · [Backlog](docs/BACKLOG.md) |
| How to build and test | [Testing](docs/TESTING.md) |

## Team

**Maestro**: game designer and developer. Senior engineer with a telco background; Unity, C# and Android. Madrid.

## License

All rights reserved (license to be decided).
