# BDSE Chunk Index (Phases 1–3)

Status values: `todo`, `in-progress`, `pr-open`, `done`.

## Phase 1: Setup

| # | Chunk | Goal | Depends on | Done when | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Project folders & scenes | Create `Assets/_BDSE/` layout (`Scripts`, `Data`, `Art`, `Audio`, `Scenes/{Boot,Menu,World}`) and add an empty Boot scene. | Unity 6 URP project & Android Build Support | Unity Console has zero errors; folder layout matches `docs/BDSE.md`. | todo |
| 2 | Empty Android build | Configure Android Player Settings (min SDK, IL2CPP, ARM64, package ID, URP mobile defaults) and build APK. | 1 | Empty scene installs and launches on the minimum phone with no crashes. | todo |
| 3 | Frame counter & target cap | Lock `targetFrameRate = 30` and show a lightweight FPS/memory overlay in Boot scene (no per-frame allocations). | 2 | Phone shows ~30 FPS and RAM readout cleanly in landscape. | todo |

## Phase 2: Driving

| # | Chunk | Goal | Depends on | Done when | Status |
| --- | --- | --- | --- | --- | --- |
| 4 | Test road & ground | Create a flat test track with curbs, ramps, and braking markers in a test scene. | 3 | Track loads at 30 FPS on the phone with clean colliders. | todo |
| 5 | Bus data ScriptableObject | Define `BusConfig` ScriptableObject (mass, CoG offset, torque, brake force, steer curve, wheelbase) with a `C2` starter asset. | 1 | `C2` asset is editable in Inspector and passes validation. | todo |
| 6 | Cube bus physics | Build a placeholder cube bus with 4 `WheelCollider`s, mass/CoG from `BusConfig`, speed-sensitive steering, and body roll. | 4, 5 | Bus drives, turns, and stops steadily with keyboard in Editor; no flipping or jitter. | todo |
| 7 | Gearbox & brakes | Add automatic gearbox (R/N/D), service brake, parking brake, and retarder. | 6 | Bus shifts cleanly, holds on a slope with parking brake, and stops slower without retarder. | todo |
| 8 | Touch controls & input | Add Input module supporting on-screen steering wheel/buttons, throttle/brake pedals, gear toggle, and indicators (read in `Update`, applied in `FixedUpdate`). | 7 | Driveable comfortably on the phone with both thumbs; responsive at 30 FPS. | todo |
| 9 | Cameras & basic HUD | Add follow and cockpit placeholder cameras with switch button, plus speed, gear, and indicator HUD. | 8 | Both cameras work without clipping; bus feels like a heavy vehicle on the phone. | todo |

## Phase 3: Bus gameplay

| # | Chunk | Goal | Depends on | Done when | Status |
| --- | --- | --- | --- | --- | --- |
| 10 | Route & stop data | Define `RouteConfig` and `StopConfig` ScriptableObjects and create a 3-stop test loop on the test track. | 4, 5 | Route data validates with stop order, bay bounds, and timetable targets. | todo |
| 11 | Doors & bay stop detection | Add front/rear door state, bay entry/alignment check, and leaving-with-doors-open detection. | 7, 10 | Door open/close toggles cleanly; stopping in the bay triggers stop state. | todo |
| 12 | Passengers & pooling | Create pooled placeholder passengers that queue at stops, board through doors, and leave at destinations. | 11 | Zero runtime allocations in `Update`/`FixedUpdate`; passenger counts update at each stop. | todo |
| 13 | Timetable, comfort & score | Track schedule lateness, harsh braking, sharp turns, collisions, indicator use, and doors-open departures per `docs/BDSE.md` scoring table. | 11, 12 | Events fire once per trigger and produce accurate trip score and comfort values. | todo |
| 14 | Trip loop & report | Wire start → stops → terminal → trip report screen (score, fares, tips, fuel cost, comfort). | 12, 13 | One full 3-stop trip completes end to end and displays the trip report. | todo |
| 15 | Versioned save system | Save/load versioned JSON (money, level, reputation, owned buses, unlocked routes, installed packs) with backup file. | 14 | Completing a trip updates money/reputation; killing and relaunching the app on the phone restores exact state. | todo |
