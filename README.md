# Scrap Swarm

**A 5-minute top-down survivor shooter where your guns overheat, and venting the heat is your best weapon.**

**[▶ Play in browser on itch.io](https://cobra-harsh.itch.io/scrap-swarm)**

![Scrap Swarm gameplay](Docs/gameplay.gif)
<!-- PLACEHOLDER: record a short GIF and save it as Docs/gameplay.gif, or change the path above. -->

**[🎬 Watch the 60-second gameplay video](VIDEO_LINK_HERE)**

Built in Unity 6 (6000.6) with C#, in about 15 hours, as a portfolio project for mobile game developer roles.
Targets: **Web** (itch.io) and **Android** (landscape).

---

## Features

- **Overheat and Vent**, the signature mechanic: every shot builds heat, and venting turns it into a shockwave (details below).
- **Auto-firing weapons**, each with 5 levels:
  - Blaster: single shots at the nearest enemy.
  - Scatter: a cone of 3 to 7 pellets.
  - Orbit Drones: 1 to 4 drones circling the ship.
  - Arc Mine: a mine dropped behind the ship.
- **8 passive upgrades**, offered as 3 random level-up cards weighted by rarity (Common, Rare, Epic), with rerolls.
- **3 enemy types:**
  - Drones chase the ship.
  - Dashers flash a warning before they charge.
  - Gunners keep their distance and shoot.
- **The Scrap Titan boss** at 5:00, with a warning, an HP bar and three phases:
  - radial bullet bursts
  - drone summons
  - a telegraphed charge
- **Scrap pickups** that arc out of wrecks and get pulled in by a magnet. Scrap is your XP.
- **A permanent shop:** coins earned in runs buy 5 upgrades. Coins, shop levels, settings and stats are saved between sessions.
- **Rewarded ads**, opt-in only: Revive once per run, and Double Coins on the end screen. They use a mock in the Editor and on Web, and Google's test ads on Android.
- **Polish:**
  - screen shake and hit-stop
  - white hit flash and floating damage numbers
  - particles and a slow-motion death beat
  - sound with pitch variation, plus music
  - haptics on Android
- **Controls:** keyboard, gamepad, or an on-screen stick and Vent button on touch screens.

## Architecture

```mermaid
flowchart TD
    Boot["Boot scene: Bootstrap"] --> Services["Services, a static locator on a DontDestroyOnLoad root"]
    Services --> Save["SaveService: SaveSystem, JSON"]
    Services --> Audio["AudioService: pooled voices"]
    Services --> Ads["IAdService: Mock or AdMob"]
    Services --> Analytics["IAnalyticsService: debug log"]
    Flow["GameFlow: owns GameStateMachine and Time.timeScale"] -->|"raises"| Events(["GameEvents: static C# events"])
    Gameplay["Player, weapons, enemies, heat, scrap"] -->|"raises"| Events
    Events -->|"subscribed in OnEnable"| UI["HUD and screens"]
    Events --> AudioFx["Game audio and feedback"]
    Events --> Reporter["AnalyticsReporter"]
    Data[("ScriptableObject data: weapons, upgrades, enemies, waves, shop")] --> Gameplay
```

- **Services.** The Boot scene creates save, audio, ads and analytics once, on a persistent `[Services]` object. Ads and analytics sit behind interfaces (`IAdService`, `IAnalyticsService`), so swapping the mock for the real SDK is one line in `Services`.
- **The state machine.** `GameStateMachine` has explicit `Enter` and `Exit` for each state:
  - Countdown → Playing ⇄ Paused
  - Playing → LevelUp → Playing
  - Playing → BossIntro → Playing
  - Playing → Dead → (Revive → Playing) or GameOver
  - Playing → Victory

  Each state sets its own `Time.timeScale`, so a pause, a level-up or a hit-stop can never leave the game frozen.
- **Events.** A static `GameEvents` class with C# `event Action<...>` fields. Gameplay doesn't know about the UI, audio or analytics; they subscribe in `OnEnable` and unsubscribe in `OnDisable`.
- **Data.** All balance numbers live in ScriptableObjects:
  - weapon level tables, upgrades with rarity, and enemy stats
  - a `WaveProfile` with a spawn-rate `AnimationCurve` and an enemy mix over time
  - shop items

  Nothing is hard-coded per level.
- **Pure logic in plain C# classes.** These have no MonoBehaviour, so they're unit tested; the MonoBehaviours around them stay thin:
  - `HeatModel`, `XpModel` and `UpgradeRoller` (which takes a seeded `System.Random`)
  - `ShopModel`, `SaveSystem` and `BossPhaseTracker`
  - `Health` and `RunRewards`
- **Pools.** `PrefabPool<T>` wraps Unity's `ObjectPool<T>` with prewarming. It covers enemies, player and enemy bullets, scrap, mines and damage numbers. Explosions and sparks use one shared particle system per effect, so no GameObject is created per effect.
- **Nearest-enemy search.** Enemies register in `EnemyRegistry` (a `List`). A linear scan per shot is fast enough at a few hundred enemies and allocates nothing.
- **Physics.** The player and enemies use Dynamic `Rigidbody2D`s with gravity 0, so they get real contacts and pushing. Enemy-to-enemy collisions are off in the Layer Collision Matrix. Each enemy aims at a small random offset around the player, so a crowd spreads out instead of forming a line.

## The Heat/Vent mechanic

Shooting builds heat (0 to 100). Heat cools at 20 per second. At 100 the weapons lock for 2.5 s.
From 40 heat you can **Vent**: a shockwave whose radius and damage grow with the heat you were holding (radius 2 + heat × 0.04, damage heat × 0.6), with strong knockback.
Every moment becomes a choice. Vent early for a small, safe blast, or hold your nerve for a huge one and risk the lockout in the middle of a swarm.
Fire-rate upgrades raise both your damage and your heat, so even the level-up cards carry the trade-off.
The heat bar changes colour at 75 and flashes at 90, so you can read the risk at a glance.

## Performance

| | |
|---|---|
| Test device | vivo V2059, Android 13 |
| Enemies on screen | 300+ (debug stress test: F4, or a three-finger tap, in a development build) |
| Frame rate | PLACEHOLDER: fps measured in the Profiler |
| GC allocations per frame during play | PLACEHOLDER: result from the Profiler's GC Alloc column |

![Profiler capture with 300+ enemies](Docs/profiler.png)
<!-- PLACEHOLDER: save the Profiler screenshot as Docs/profiler.png, or change the path above. -->

How it gets there:
- **No allocations in hot paths:** no LINQ, cached components, no per-frame string building, and pools for everything that spawns.
- **No `Instantiate` or `Destroy` during play.** Pools are prewarmed when the scene loads.
- **Enemy-to-enemy collisions are turned off.** Active enemies are capped at 350.
- **`Application.targetFrameRate = 60` on mobile.** The Web build leaves frame pacing to the browser.
- **The Android build** uses IL2CPP and ARM64.

## Tests

**About 120 EditMode tests** (Unity Test Framework) cover the game logic:

| Area | Covered |
|---|---|
| `HeatModel` | heat per shot, cooling, overheat lockout timing, vent threshold and cooldown, vent radius and damage, the free vent on revive |
| `XpModel` | level thresholds, several level-ups from one large pickup |
| `UpgradeRoller` | 3 distinct options, max-level options excluded, the 4-weapon cap, fallback cards, same seed gives the same cards |
| `ShopModel` | cost curve `round(50 × 1.6^n)`, no buying at max level or without enough coins |
| `SaveSystem` | save and load round trip, corrupt file falls back to defaults, migration from version 0, the temp-file swap |
| Others | game state machine, boss phases, health and revive, run rewards and stats, player stats, wave profile, arena bounds |

**Run them** from **Window → General → Test Runner → EditMode → Run All**, or from the command line with the Editor closed:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml -logFile -
```

## Monetisation

**Rewarded ads only, and the player always chooses to watch.**
- **Revive** (once per run, on death): 50 % HP back, plus a free vent shockwave to clear space.
- **Double Coins** (on the end screen): doubles the coins earned that run.

**Why these two:**
- Both come at a natural pause, never in the middle of play.
- Both give something the player clearly wants.
- Neither is needed to finish the game.

No interstitials and no banners, which keeps the game fair and the screen clean.

**How it's built:**
- Ads sit behind `IAdService`. `MockAdService` shows a 3-second "AD (test)" screen in the Editor and on Web.
- On Android, the `ADS_REAL` define switches to the Google Mobile Ads SDK, using **Google's official test ad units only**.
- If no ad is loaded, the button is hidden rather than shown in an error state.

Analytics events (`run_start`, `level_up`, `vent_used`, `overheat`, `run_end`, `ad_rewarded`) go through `IAnalyticsService`. For now they're logged to the Console.

## What I'd do next

- **More content:** more weapons and enemy types, and weapon evolutions when two upgrades combine.
- **A Sprite Atlas** for gameplay sprites, to cut draw calls further.
- **Addressables,** to load art and audio on demand and keep the first download small.
- **Remote config for balancing:** tune spawn curves, heat numbers and shop prices without a new build.
- **Cloud save,** so progress follows the player across devices.
- **A consent flow (UMP)** before using real ad units in the EEA, plus a real analytics backend.

## Credits

- Art, sounds, music jingles and fonts: **[Kenney](https://kenney.nl)** (CC0). Thank you, Kenney!
- Made with Unity 6, the Input System, Cinemachine and TextMeshPro.
- Ads: the Google Mobile Ads Unity plugin (test mode only).
