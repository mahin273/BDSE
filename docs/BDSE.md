# Bus Driving Simulator Europe (BDSE)

One file for the whole project: agent setup, rules, plan and specification.

## 0. Start here

1. Create a Unity 6 project (URP template) with Android Build Support.
2. In the project root run `git init` and `git lfs install`.
3. Save this file as `docs/BDSE.md`.
4. Open the project root in Antigravity.
5. Paste Prompt A, then Prompt B.

### GitHub repository

Remote: `git@github.com:mahin273/BDSE.git`. Default branch: `main`.

First push, once, from the project root (skip `git init` if already done):

```
echo "# BDSE" >> README.md
git init
git add README.md
git commit -m "first commit"
git branch -M main
git remote add origin git@github.com:mahin273/BDSE.git
git push -u origin main
```

For pull requests from the agent, install and sign in to GitHub CLI:

```
sudo dnf install gh git-lfs
gh auth login
git lfs install
```

Keep the repository private if it holds Asset Store or other licensed assets. GitHub limits free Git LFS storage and bandwidth, so check your quota before adding large art.

### Prompt A: connect Unity MCP

```
Read docs/BDSE.md. Connect yourself to my Unity Editor through MCP.

1. Check this project: Unity version, Packages/manifest.json, and any
   MCP config already present. Check my OS and installed tools.
2. Read the current official setup docs before changing anything:
   https://developer.android.com/games/engines/unity/unity-mcp-antigravity
3. Prefer Unity's official AI Assistant package and its MCP server.
   If it cannot work with my setup or account, explain why and propose
   MCP for Unity: https://github.com/CoplayDev/unity-mcp
4. Show me each command and file change, and ask before running it.
   Ask before editing anything outside this project folder.
5. For clicks you cannot do (Unity or Antigravity settings), give me
   numbered steps and wait.
6. Verify by listing the objects in the open scene. Do not say it is
   connected until that call succeeds.
```

### Prompt B: set up the project

```
Read docs/BDSE.md.
1. Create AGENTS.md from section 1.
2. Create .agents/workflows/chunk.md from section 2.
3. Create mistakes.md, empty.
4. Create INDEX.md with small chunks for phase 1 to 3 only. Give each
   a number, goal, dependency and done-when test.
5. Check the Git remote. On a branch named chore/project-setup, add a
   Unity .gitignore and a .gitattributes with LFS rules for binary art
   and audio. Commit, push and open a PR into main.
No game code yet. Wait for my confirmation.
```

## 1. AGENTS.md

```
# BDSE project rules

Game: Bus Driving Simulator Europe. Offline Android game.
Engine: Unity 6, URP, C#. Minimum phone: Snapdragon 778G, 6 GB RAM.
Targets: 30 FPS, under 2 GB memory, 200-300 batches.
Full specification: docs/BDSE.md.

## Process
- Work on one chunk only. Read INDEX.md first.
- Do not write learning docs or tutorials. Go straight to code.
- Give a short plan in chat, then implement.
- Stop after each chunk and wait for my confirmation.
- Record bugs and wrong assumptions in mistakes.md.

## Git
- Repository: git@github.com:mahin273/BDSE.git, default branch main.
- Never commit or push directly to main. Never force push.
- Start each piece of work from an up-to-date main on its own branch:
  feat/N-short-name, fix/short-name or chore/short-name.
- After every meaningful piece of work (a working feature, fix or setup
  step): commit, push the branch and open a PR with gh pr create.
  Do not wait to be asked. Push more commits to the same PR if needed.
- The PR says what changed, how to test it, and whether it was tested
  on a phone.
- I review and merge. Do not merge PRs.
- Never commit Library/, Temp/, builds, signing keys or passwords.

## Code
- All game files live under Assets/_BDSE/.
- One class per file. Use ScriptableObjects for bus and route data.
- No allocations in Update or FixedUpdate. Pool traffic and passengers.
- Physics in FixedUpdate, input read in Update.
- Do not add packages or paid assets without asking.

## Safety
- Do not delete or move assets, scenes or .meta files without asking.
- Tell me to commit before changing a scene or prefab.
- After changes, check the Unity Console and fix errors.
- Say what you could not test on a real phone.
```

## 2. .agents/workflows/chunk.md

```
---
description: Build one BDSE chunk with a confirmation gate
---
1. Read AGENTS.md, INDEX.md and mistakes.md.
2. Update main, then create branch feat/N-short-name. If the previous
   PR is not merged yet, tell me and wait.
3. Give a short plan in chat: files to change and editor steps.
4. Implement only that chunk.
5. Check the Unity Console for errors.
6. Update INDEX.md, commit, push and open a PR into main.
7. Give the PR link and the steps to test it on the phone. Wait for my
   OK. Push any fixes to the same branch.
```

## 3. Daily prompts

Build: `/chunk 1`

Bug:

```
The bus [what happens]. Expected: [what should happen].
Read the Console, explain the cause, then propose the smallest fix.
```

Performance:

```
Here is a Profiler capture from the phone. Name the top 3 costs
against our targets and fix only the first.
```

## 4. Build phases

Finish each phase on a real phone before the next.

1. **Setup:** Unity, Git LFS, Android build. Done when an empty scene runs on the phone.
2. **Driving:** cube bus, 4 wheels, touch controls, camera. Done when it turns and brakes like a heavy vehicle.
3. **Bus gameplay:** stops, doors, passengers, timer, score, save. Done when one trip completes and saves.
4. **Bus art:** licensed, unbranded model. Done when it still holds 30 FPS.
5. **First route:** Berlin to Dresden, about 10 km in game. Done when the drive works end to end.
6. **Streaming:** chunks and floating origin. Done when there is no stutter or jitter.
7. **Traffic:** lanes, lights, pooled vehicles. Done when 10-15 vehicles hold the targets.
8. **Polish:** sound, menus, settings, presets. Done when a 30-minute drive runs cleanly.
9. **Release:** signed APK, developer registration, testers. Done when another person installs and plays it.
10. **Expansion:** one region pack at a time.

## 5. Product overview

Offline Android bus simulator in a compressed map of Europe (about 1:19). The player runs passenger routes, earns money and unlocks buses and regions. Finished size: 10-12 GB.

| Item | Specification |
| --- | --- |
| Platform | Android, shared as an APK (not on the Play Store) |
| Minimum phone | 6 GB RAM, Snapdragon 778G |
| Recommended free storage | 20 GB |
| Connectivity | Offline after content packs are installed |
| Engine | Unity 6, URP, C# |

## 6. Game design

**Core loop:** choose a route, board passengers, drive on time and safely, earn, upgrade.

- Modes: career (city, intercity, cross-border) and free drive.
- World: day and night, rain, fog, snow, traffic lights, speed limits.
- Controls: on-screen wheel or tilt, pedals, gears, indicators, doors; cockpit and outside cameras.

### Driving model

- Four or six wheel colliders; mass and centre of gravity per bus.
- Automatic gearbox by default, manual optional.
- Service brake, parking brake, retarder; longer stopping when wet or snowy.
- Less steering sensitivity at speed; body roll in corners.
- Damage affects handling and repair cost.

### A trip

1. Pick route and bus; check fuel and condition.
2. Start the engine and open the front door.
3. Board passengers and collect fares.
4. Close doors, indicate, pull out.
5. Follow GPS line, signs, lights and limits.
6. Stop in the bay; let passengers off and on.
7. Finish at the terminal; review the trip report.

### Passengers

They queue, board, sit or stand and leave at their destination. Comfort falls with harsh braking, sharp turns, lateness and collisions. Comfort decides tips and reputation.

### Scoring (starting values)

| Event | Points |
| --- | --- |
| On-time stop | +50 |
| Smooth trip section | +20 |
| Indicator used at a stop | +5 |
| Late by more than 2 minutes | -30 |
| Red light | -100 |
| Speeding, each warning | -20 |
| Collision | -50 to -200 |
| Leaving with doors open | -100 |

### Progression

| Level | Unlocks | Income | Costs |
| --- | --- | --- | --- |
| 1 Trainee | City routes, 1 bus | Fares | Fuel |
| 2 City driver | More city buses | Fares, tips | Fuel, repairs |
| 3 Intercity driver | Intercity routes and buses | Tickets, bonuses | Fuel, tolls, repairs |
| 4 Coach captain | Cross-border routes, coaches | Long-trip bonuses | Fuel, tolls, parking |
| 5 Owner | Small fleet, liveries | Route contracts | Maintenance |

### Tutorial

Steering and pedals; doors and boarding; bay parking; junctions and lights; a first full route.

## 7. Map

| Pack | Region | Cities |
| --- | --- | --- |
| 1 | Central | Berlin, Dresden, Prague |
| 2 | Danube | Vienna, Bratislava, Budapest |
| 3 | West | Amsterdam, Brussels, Cologne |
| 4 | France | Paris, Lyon, Marseille |
| 5 | Alps and Italy | Munich, Innsbruck, Milan |
| 6 | East | Warsaw, Kraków, Brno |

Real distances are approximate.

| Pack | Route | Real | In game |
| --- | --- | --- | --- |
| 1 | Berlin - Dresden | 190 km | 10 km |
| 1 | Dresden - Prague | 150 km | 8 km |
| 2 | Vienna - Bratislava | 80 km | 4 km |
| 2 | Bratislava - Budapest | 200 km | 11 km |
| 3 | Amsterdam - Brussels | 210 km | 11 km |
| 3 | Brussels - Cologne | 210 km | 11 km |
| 4 | Paris - Lyon | 465 km | 24 km |
| 4 | Lyon - Marseille | 315 km | 17 km |
| 5 | Munich - Innsbruck | 165 km | 9 km |
| 5 | Innsbruck - Milan | 400 km | 21 km |
| 6 | Warsaw - Kraków | 295 km | 16 km |
| 6 | Kraków - Brno | 335 km | 18 km |

About 160 km of intercity road, before city streets. Links between packs (Prague - Brno, Prague - Vienna) come once both packs exist.

Each city has a terminal (garage in major cities), 3-8 stops on one or two loops, 2-4 landmarks checked for usage rights, fuel, parking, lights and local-language signs. Three detail levels: full by the road, simple blocks behind, flat skyline far away. Road layouts come from OpenStreetMap, simplified by hand.

## 8. Buses

Fictional and unbranded, each with cockpit, doors, mirrors and lights.

| Code | Type | Seats | Character |
| --- | --- | --- | --- |
| C1 | Midi city | 30 | Easy, tight turning |
| C2 | 12 m city | 40 | Standard starter |
| C3 | Articulated city | 55 | Long, hard in corners |
| C4 | Electric city | 38 | Quiet, limited range |
| I1 | Short intercity | 35 | Cheap to run |
| I2 | 12 m intercity | 50 | All-rounder |
| I3 | Low-entry intercity | 45 | Fast boarding |
| I4 | Long intercity | 60 | High income, heavy |
| T1 | Standard coach | 50 | First long-distance bus |
| T2 | Three-axle coach | 57 | Stable at speed |
| T3 | Double-decker | 75 | Tall, wind sensitive |
| T4 | Luxury coach | 40 | Highest comfort bonus |

## 9. Screens, audio, art, traffic

| Screen | Contents |
| --- | --- |
| Main menu | Continue, career, free drive, garage, settings |
| Route map | Routes, pay, distance, difficulty |
| Garage | Buy, repair, refuel, upgrade, paint |
| Driving view | Speed, fuel, next stop, timetable, mirrors, GPS |
| Trip report | Score, income, costs, comfort |
| Settings | Controls, graphics, audio, units, language |
| Content manager | Packs, import, delete, free space |

- Audio: engine loops per class, doors, indicators, horn, tyres, rain, city ambience, announcements. Licensed or self-recorded.
- Art: realistic but light; shared materials, atlases, baked lighting, three levels of detail.
- Traffic: lane splines, keep distance, obey lights; pooled and spawned out of view; density varies by time and city.
- Pedestrians only near stops and crossings.

## 10. Technical design

| Need | Choice |
| --- | --- |
| Roads | Unity Splines |
| Map loading | Addressables with local packs |
| Large world | Floating origin |
| Chunks | About 500 m; load current and neighbours |
| Art tool | Asset packs; Blender only for small fixes |
| Version control | Git with LFS |

| Performance item | Target on minimum phone |
| --- | --- |
| Frame rate | 30 FPS |
| App memory | Under 2 GB |
| Draw batches | 200-300 |
| Visible triangles | 300k-500k |
| View distance | 500-800 m with fog |
| Nearby traffic | 10-15 vehicles |

Graphics presets: Low and Medium; High for stronger phones.

### Modules

| Module | Responsibility |
| --- | --- |
| Vehicle | Physics, gearbox, doors, lights, damage |
| Input | Touch, tilt, controller |
| Route | Stops, timetable, GPS line |
| Passenger | Spawning, boarding, comfort |
| Traffic | Lanes, lights, vehicle pool |
| Streaming | Chunks, floating origin |
| Economy | Money, unlocks, repairs |
| Save | Versioned save, backup, migration |
| Content | Pack import, checksum, catalogue |
| UI | Menus, driving display |

### Folders

```
Assets/_BDSE/
  Scripts/{Vehicle,Input,Route,Passenger,Traffic,Streaming,Economy,Save,Content,UI}
  Data/{Buses,Routes,Economy}
  Art/{Shared,Buses,Regions}
  Audio/
  Scenes/{Boot,Menu,World}
docs/BDSE.md
AGENTS.md
INDEX.md
mistakes.md
```

### Data

Route:

```
{ "id": "p1_berlin_dresden", "pack": 1, "lengthKm": 10,
  "stops": ["berlin_zob", "dresden_hbf"],
  "minLevel": 3, "basePay": 900 }
```

Save (versioned, with backup and manual export):

```
{ "version": 1, "money": 5000, "level": 1, "reputation": 0,
  "ownedBuses": ["C2"], "unlockedRoutes": [],
  "installedPacks": ["p1"] }
```

### Content packs

A small APK plus Addressables packs under 2 GB each, installed by one-time download or file import.

1. Download or pick a file.
2. Check free space.
3. Verify checksum and game version.
4. Unpack to a temporary folder.
5. On success, move into place and update the catalogue.
6. On failure, remove temporary files and keep the old pack.

## 11. Size budget

Budgets to check against real builds, not measurements.

| Content | Budget |
| --- | --- |
| Engine, code, interface | 0.3 GB |
| Shared road, building, nature kits | 1.5 GB |
| Six map packs | 6.0 GB |
| Twelve buses | 1.8 GB |
| Traffic and passengers | 0.6 GB |
| Audio | 0.8 GB |
| **Total** | **11.0 GB** |

## 12. Releases

1. Prototype: one bus, touch controls, test road.
2. First release (under 1.5 GB): Berlin - Dresden, two buses, career basics.
3. Version 1: Central pack, traffic, weather, four buses.
4. Expansion: one region at a time with more buses.
5. Full product: six regions, twelve buses, 10-12 GB.

## 13. Testing

| Test | Pass condition |
| --- | --- |
| 30-minute drive | No crash; near 30 FPS |
| Chunk boundaries | No stutter or falling through road |
| Save and reload | Money, position, unlocks match |
| Call or screen off | Resumes paused |
| Import with low storage | Clear message, nothing corrupted |
| Damaged pack | Rejected by checksum |
| Upgrade | Old save loads |
| Airplane mode | Fully playable |

## 14. Legal and risks

- Credit OpenStreetMap and follow its licence.
- No real bus brands, operator logos or other games' assets.
- Keep a licence record for every asset and sound.
- Register for Android developer verification before public release, and back up the signing key.
- Check the name is free before branding it.

| Risk | Response |
| --- | --- |
| Scope too large for one person | Region by region; recruit 3D, art and sound help after version 1 |
| Phone heat and memory | Test every pack on the minimum phone |
| Unity trouble on Fedora | Test editor and Android build before buying assets |
| Large downloads fail | Resume and file import |
| AI mistakes | Small chunks, commit often, test on phone |
