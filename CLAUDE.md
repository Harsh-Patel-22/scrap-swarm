# Scrap Swarm: Build Spec for Claude Code

> Copy this file into the root of the Unity project and rename it `CLAUDE.md`.
> Claude Code reads it automatically at the start of every session.

---

## 0. Why this project exists (read first)

This is a **portfolio game built in ~15 hours** to get a fresher shortlisted for Unity / game developer roles at mobile game studios.
The main goal is a job, not revenue. Every choice should help a recruiter or interviewer see:

1. Clean, readable **gameplay programming**
2. Solid **architecture**: ScriptableObjects, a state machine, events, pooling
3. **Mobile awareness**: performance, touch controls, a save system, rewarded ads
4. **Polish**: the game feels finished and fun

**The developer has to explain every line in interviews.** So:

- Prefer simple, conventional code over clever code.
- Add short comments that explain **why**, not what.
- After each milestone, give a 5–10 line summary of what you built, the key design decisions, and how to test it in the Editor.
- Don't add systems or packages that this spec doesn't ask for.

---

## 1. Working rules for Claude Code

- **Build one milestone at a time, in order (section 9).** Stop at the end of each one, summarise, and wait for the developer to test it in the Editor.
- **Unity Editor wiring.** Scripts are yours. Scenes and prefabs are YAML; don't hand-write or hand-edit `.unity` / `.prefab` files.
  - Prefer an **Editor setup script** (menu `Scrap Swarm/Setup/...`) that creates prefabs and ScriptableObject assets in code.
  - If that isn't practical, give the developer a short numbered **Inspector checklist** for the manual steps.
- **Never create or edit `.meta` files.** Let Unity generate them. Never touch `Library/`, `Temp/`, `Logs/` or `UserSettings/`.
- **Put pure logic in plain C# classes** (no MonoBehaviour) so it can be unit tested. Examples: XP curve, upgrade rolling, heat, shop costs, save data. MonoBehaviours stay thin.
- **Hot paths must not allocate** (Update, FixedUpdate, spawning, firing):
  - no LINQ
  - no `GetComponent` in Update; cache references
  - no string building per frame
  - no `Instantiate` / `Destroy` for bullets, enemies, pickups or VFX; use pools
- **Run the EditMode tests** after any change to logic classes (command in section 11).
- **Use git:** one commit per milestone, with a message like `M3: XP pickups and level-up cards`. Commit only when the developer says the milestone works in the Editor. Never push; the developer pushes.
- **Keep `PROGRESS.md` up to date** in the project root. At the end of each milestone, add: what was built, the files that matter, the manual Editor steps done, known issues, and the next milestone. A new Claude Code session reads it to pick up where the last one stopped.
- **When the developer pastes Unity Console errors**, fix the first error first. Later errors are often caused by the first one.
- **No paid assets or packages.** Third-party code is allowed only where this spec says so.
- If something in this spec is ambiguous, pick the simplest reasonable option and say which one you picked.

---

## 2. Tech stack

| Item | Choice |
|---|---|
| Engine | **Unity 6000.6.12f1**, created from the **Universal 2D** (URP) template. Use the APIs of this version; Cinemachine is 3.x (`Unity.Cinemachine` namespace, `CinemachineCamera`), and the WebGL platform is called **"Web"** in Build Profiles |
| Language | C# |
| Input | **Input System** package only (the legacy Input Manager is disabled). Use the `On-Screen Stick` component for the mobile joystick |
| UI | uGUI with TextMeshPro, Canvas Scaler set to *Scale With Screen Size*, reference resolution 1920×1080, match 0.5 |
| Camera | Cinemachine (follow camera with a small dead zone, plus an impulse source for screen shake) |
| Tests | Unity Test Framework (EditMode) |
| Pooling | `UnityEngine.Pool.ObjectPool<T>` (built in) |
| Save | `JsonUtility` written to `Application.persistentDataPath/save.json` |
| Ads | Behind an `IAdService` interface. `MockAdService` by default; the real SDK only in milestone M8 |
| Targets | **WebGL** (itch.io) and **Android** (landscape) |

---

## 3. Folder structure

```
Assets/
  _Project/
    Art/            (imported Kenney packs, sprite atlases)
    Audio/
    Data/           (ScriptableObject assets)
      Weapons/  Upgrades/  Enemies/  Shop/  Waves/
    Prefabs/
      Player/  Enemies/  Projectiles/  Pickups/  VFX/  UI/
    Scenes/         (Boot.unity, MainMenu.unity, Game.unity)
    Scripts/
      Core/         (GameStateMachine, GameEvents, Bootstrap, Services)
      Gameplay/     (Player, Weapons, Enemies, Pickups, Heat, WaveDirector)
      Progression/  (XP, Upgrades, Shop)
      Data/         (ScriptableObject class definitions)
      Save/
      Ads/
      Audio/
      UI/
      Editor/       (setup menu items)
    Tests/
      EditMode/     (asmdef referencing the game asmdef)
```

- Create assembly definitions: `ScrapSwarm.Runtime`, `ScrapSwarm.Editor` and `ScrapSwarm.Tests.EditMode`.
- Use the namespace `ScrapSwarm.*`.

---

## 4. Game design

### 4.1 Core loop (one run is about 5 minutes)

1. The player steers a salvage ship around a **bounded arena of 40×40 units**. The camera follows the ship.
2. The weapons **fire automatically** at the nearest enemy in range.
3. Enemies spawn off-screen in waves that get harder over time.
4. Killed enemies drop **scrap**, which works as XP. Scrap within the magnet radius flies towards the player.
5. On **level-up**, the game pauses and shows **3 random upgrade cards**. The player picks one.
6. At **5:00** the **boss** spawns. Killing the boss means **Victory**. Reaching 0 HP means **Defeat**, with a one-time revive offer.
7. At the end of a run, scrap converts into **coins** for the permanent shop.

### 4.2 Signature mechanic: Overheat and Vent

This mechanic must be in the game. It's the original idea.

| Rule | Value |
|---|---|
| Heat range | 0–100 |
| Heat added per shot | Set per weapon (`WeaponData.heatPerShot`) |
| Passive cooling | 20 heat/s, always on |
| At 100 heat | **Overheated**: all weapons stop firing for 2.5 s, then heat resets to 0 |
| **Vent** button (or Space / gamepad South) | Usable when heat ≥ 40 and the vent cooldown (3 s) is ready |
| Vent effect | A shockwave around the player. Radius = 2 + heat × 0.04 units. Damage = heat × 0.6. Strong knockback. Heat goes to 0 |

**Why it matters:** venting early gives a smaller shockwave but avoids the lockout. Holding the vent gives a bigger blast but risks overheating. Fire-rate upgrades raise both DPS and heat.

- Put the heat logic in a plain C# class, `HeatModel`, with unit tests.
- The HUD shows a heat bar that changes colour (normal → warning at 75 → flashing at 90).

### 4.3 Player

| Stat | Base |
|---|---|
| Move speed | 5 u/s (use acceleration smoothing; no instant stops) |
| Max HP | 100 |
| I-frames after being hit | 0.5 s, with the sprite flashing |
| Magnet radius | 2 u |
| Contact damage taken | From `EnemyData` |

- Controls: WASD or arrow keys, gamepad left stick, or the on-screen stick (shown only on touch devices).
- Physics: Rigidbody2D (Kinematic or Dynamic with gravityScale 0, your choice; explain which).

### 4.4 Weapons (ScriptableObject `WeaponData`, levels 1–5)

| Weapon | Behaviour | Base stats |
|---|---|---|
| **Blaster** (starting weapon) | Single shot at the nearest enemy | 10 dmg, 2 shots/s, range 8, heat 4/shot |
| **Scatter** | 3–7 pellets in a cone (more pellets per level) | 6 dmg each, 1 shot/s, heat 8/shot |
| **Orbit Drones** | 1–4 drones circling the player that damage on contact | 8 dmg per hit, no heat |
| **Arc Mine** | Drops a mine behind the player that explodes after 1 s | 30 dmg AoE r=1.5, every 2.5 s, heat 6 |

- Each level raises numbers using a per-level table stored in the ScriptableObject (an array). Don't hard-code level values.
- Nearest-enemy search: enemies register in `EnemyRegistry` (a List). A linear scan per shot is fine at this scale; say so in a comment.

### 4.5 Passive upgrades (ScriptableObject `UpgradeData`, max level 5)

| Upgrade | Effect per level |
|---|---|
| Reinforced Hull | +15 max HP (and heals 15) |
| Thrusters | +8 % move speed |
| Magnet Coil | +0.6 magnet radius |
| Heat Sink | −10 % heat per shot |
| Coolant Pump | +15 % passive cooling |
| Overcharge | +10 % damage |
| Rapid Cycler | +10 % fire rate |
| Nano Repair | Regenerate 0.5 HP/s |

**Rolling the level-up cards** happens in the plain C# class `UpgradeRoller`, which takes a seeded `System.Random` so it can be tested:

- Show 3 distinct options.
- Exclude options already at max level.
- Weight by rarity (Common 60, Rare 30, Epic 10).
- Weapons the player doesn't own yet can appear as "New weapon" cards, but only while the player owns fewer than 4 weapons.
- If fewer than 3 options are valid, fill the remaining slots with "+25 coins" or "Heal 30 %".

### 4.6 XP

- XP to the next level = `5 + 3 × currentLevel`. Implement it in `XpModel` with tests.
- Scrap values: small 1, medium 5, large 20.
- A level-up sets `Time.timeScale = 0`. The UI must use unscaled time.

### 4.7 Enemies (ScriptableObject `EnemyData`)

| Enemy | Behaviour | HP | Speed | Contact dmg | Drop |
|---|---|---|---|---|---|
| **Drone** | Moves straight towards the player | 20 | 2.5 | 10 | small |
| **Dasher** | Approaches, then **telegraphs** for 0.6 s (flashes red, short line indicator), then dashes at 3× speed | 35 | 2.0 | 15 | small/medium |
| **Gunner** | Keeps about 6 u away and fires a slow bullet every 2 s | 30 | 1.8 | 10 | medium |
| **Boss: Scrap Titan** | Spawns at 5:00. Phases change at 66 % and 33 % HP. Attacks: radial bullet burst, summon 8 drones, telegraphed charge | 2500 | 1.2 | 25 | Victory |

- **Hit feedback:** a white flash for 0.08 s, small knockback and a floating damage number (pooled).
- **Death:** pooled explosion VFX, a sound with random pitch (0.9–1.1), and the scrap drop.
- **Enemy–enemy collisions are turned off** in the Layer Collision Matrix (for performance). Add a small random offset to each enemy's target position so they don't stack into a line.
- **Boss:** show its HP bar at the top of the screen and give a short warning ("⚠ TITAN APPROACHING") 3 seconds before it spawns.

### 4.8 Wave director

The `WaveDirector` reads a ScriptableObject `WaveProfile` that contains:

- a **spawn-rate curve**: an `AnimationCurve` of enemies per second over time 0–300 s, roughly 0.5/s at the start rising to about 6/s
- a **mix over time**: Drones only until 0:45, Dashers from 0:45, Gunners from 1:45, plus a "swarm burst" event at 2:30 and 4:00 (a ring of 30 drones)
- **cap active enemies at 350**, and skip spawning when the cap is reached
- spawn positions on a ring just outside the camera view, clamped to the arena

### 4.9 Meta progression and shop (permanent between runs)

- Coins earned per run = `scrapCollected / 2 + (victory ? 100 : 0)`. A rewarded ad can double this.
- Shop items are ScriptableObject `ShopItemData`, 5 levels each. The cost at level n is `round(50 × 1.6^n)`. Implement it in `ShopModel` with tests.

| Shop item | Effect per level |
|---|---|
| Hull Plating | +5 % starting max HP |
| Weapon Calibration | +4 % damage |
| Salvage Magnet | +0.3 starting magnet radius |
| Cryo Core | +5 % passive cooling |
| Reroll Chip | +1 level-up reroll per run (max 3) |

### 4.10 Save system

`SaveData` fields:

- `version` (int)
- `coins`
- `shopLevels` (a list of id/level pairs)
- `settings` (music volume, sfx volume, vibration, showFps)
- `stats` (runs, wins, bestTime, totalKills)

Requirements:

- Save on run end, on each shop purchase, when settings change, and in `OnApplicationPause(true)`.
- **Write to `save.tmp` first, then replace `save.json`**, so a crash mid-write can't corrupt the save.
- If the file is missing or corrupt, start with defaults and log a warning. **Never crash.**
- `version` field plus a `Migrate()` step, even if it does nothing yet. Show that versioning was thought about.
- Tests: save → load round trip, corrupt file falls back to defaults, migration from version 0.

### 4.11 Rewarded ads (monetisation showcase)

`IAdService` exposes `bool IsRewardedReady` and `void ShowRewarded(Action<bool> onComplete)`.

- **`MockAdService`** (the default, used in the Editor and WebGL): shows a full-screen "AD (test)" panel with a 3-second countdown, then reports success.
- **Placements:**
  - **Revive**, once per run on death: restores 50 % HP and triggers a free vent shockwave.
  - **Double coins**, on the end screen.
- In **M8 only**, add a real Android SDK (Google AdMob **or** Unity LevelPlay, whichever is quicker to set up) behind the scripting define `ADS_REAL`, **using the SDK's official test ad unit IDs only**. Never commit real ad unit IDs or keys.
- If no ad is ready, hide the button. Don't show it in an error state.

### 4.12 Analytics (simple)

An `IAnalyticsService` with a `DebugAnalyticsService` that logs events to the Console:

- `run_start`
- `level_up {level, pickedUpgradeId}`
- `vent_used {heat}`
- `overheat`
- `run_end {result, time, level, kills}`
- `ad_rewarded {placement}`

This shows awareness of how to instrument a game; no backend is needed.

---

## 5. Game states and scenes

**Scenes:**

- `Boot`: creates the services (save, audio, ads, analytics) and a `DontDestroyOnLoad` service root, then loads MainMenu.
- `MainMenu`: Play, Shop, Settings, Stats, and Quit (Quit hidden on WebGL).
- `Game`: the gameplay scene.

**In-game state machine** (`GameStateMachine`, with explicit `Enter` and `Exit` per state):

`Countdown (3-2-1) → Playing ⇄ Paused`
`Playing → LevelUp → Playing`
`Playing → BossIntro → Playing`
`Playing → Dead → (Revive → Playing) | GameOver`
`Playing → Victory`

**Events:** use a static `GameEvents` class with C# `event Action<...>` fields, for example:

- `OnPlayerDamaged`
- `OnEnemyKilled`
- `OnLevelUp`
- `OnHeatChanged`
- `OnRunEnded`

UI and audio subscribe in `OnEnable` and unsubscribe in `OnDisable`.

---

## 6. UI screens

| Screen | Contents |
|---|---|
| HUD | HP bar, XP bar with level, **heat bar**, run timer, coin counter, **Vent button** (bottom right on mobile), pause button, optional FPS counter |
| Level-up | 3 cards (icon, name, level "Lv 2 → 3", short description, rarity colour), Reroll button if the player has rerolls |
| Pause | Resume, Settings, Quit to menu |
| Dead | "Revive? (watch ad)" or "Give up" |
| Game Over / Victory | Time survived, level, kills, coins earned, "Double coins (ad)", Retry, Menu |
| Shop | A list of shop items with level pips, cost and a Buy button (disabled if the player can't afford it), plus the coin balance |
| Settings | Music slider, SFX slider, vibration toggle (Android), show-FPS toggle |

- Buttons get a click sound and a small scale punch when pressed.
- All screens must work at 16:9 and 20:9 (phones), with the safe area respected on mobile.

---

## 7. Feel and polish checklist

Polish is what gets the game shortlisted. Don't skip it.

- [ ] Screen shake on player hit, vent, boss attacks and big explosions (Cinemachine Impulse, small amplitudes)
- [ ] Hit-stop of 0.04 s on vent and boss phase change
- [ ] White hit-flash on enemies (a material property or a SpriteRenderer colour swap)
- [ ] Pooled floating damage numbers
- [ ] Particles: muzzle flash, explosions, scrap sparkle, vent ring, thruster trail
- [ ] Scrap pickups pop out with a small arc, then get pulled in by the magnet
- [ ] Sounds for shooting (random pitch, limited voices), hits, explosions, level-up, overheat alarm, vent, and UI
- [ ] Music: a menu loop and a game loop, or stings from Music Jingles if no loop is available
- [ ] Slow-motion death beat (timeScale 0.3 for 0.5 s) before the Dead screen
- [ ] Haptic pulse on Android when the player is hit (respect the setting)

---

## 8. Performance targets (state them in the README)

- **60 fps with 300+ enemies** on a mid-range Android phone (capture a Profiler screenshot).
- Zero GC allocations per frame during normal play (check the Profiler's GC Alloc column).
- Pools for: bullets, enemies, scrap, VFX and damage numbers. Pre-warm them at scene load.
- Use one **Sprite Atlas** for gameplay sprites, to cut draw calls.
- `Application.targetFrameRate = 60` on mobile.

---

## 9. Milestones (build in this order; stop after each)

| # | Milestone | Done when |
|---|---|---|
| **M0** (~1h) | Project setup: folders, assembly definitions, Input System, Cinemachine, Test Framework, `.gitignore` (standard Unity), Boot/MainMenu/Game scenes, sprite import settings | The empty game scene runs, the tests run, there's a first commit |
| **M1** (~3h) | Player movement (keyboard, gamepad, on-screen stick), arena bounds, camera follow, Blaster auto-fire with pooled bullets, Drone enemy with pooled spawning, health and damage on both sides, `EnemyRegistry` | Playable: drones chase you, you kill them, they kill you |
| **M2** (~2h) | Scrap drops and magnet, `XpModel`, level-up pause screen, `UpgradeRoller`, 4 passives and the Scatter weapon. **Tests** for `XpModel` and `UpgradeRoller` | Level-ups work and the choices change your stats |
| **M3** (~2h) | `HeatModel` (with tests), heat bar, overheat lockout, Vent button and shockwave. Dasher and Gunner enemies. `WaveDirector` with `WaveProfile`. Orbit Drones and Arc Mine weapons | A 5-minute run gets clearly harder, and venting feels good |
| **M4** (~1.5h) | Scrap Titan boss with 3 attacks and phases, boss warning and HP bar, Victory and Defeat flows through the `GameStateMachine` | A full run can be won or lost |
| **M5** (~2h) | Save system (with tests), coins, `ShopModel` (with tests), Shop screen, Settings screen, Stats, main menu flow | Coins persist across restarts and shop upgrades apply in runs |
| **M6** (~2h) | The full polish checklist (section 7) and all audio | The game feels juicy; a stranger enjoys a run |
| **M7** (~0.5h) | `IAdService` and `MockAdService`, Revive and Double Coins placements, `DebugAnalyticsService` | Both ad placements work with the mock |
| **M8** (~1h) | Android build (IL2CPP, ARM64, landscape, target API level as currently required by Google Play) with the real ad SDK in **test mode** behind `ADS_REAL`; Profiler pass | The APK runs on a real phone at 60 fps; a test ad shows |
| **M9** (~1h) | WebGL build for itch.io (Gzip compression with **Decompression Fallback** on, 1280×720 embed), README, a GIF and a 60-second gameplay video | Live on itch.io; the README is done |

**If time runs short, cut in this order:**

1. Real ad SDK in M8 (keep the mock)
2. Arc Mine
3. Gunner enemy
4. Boss phases (keep one attack)

**Never cut:** save system, Heat/Vent, the polish pass, tests, README.

---

## 10. Assets (all CC0 from kenney.nl; no credit required, but credit Kenney in the README anyway)

| Pack | Use | Link |
|---|---|---|
| Space Shooter Remastered | Player ship, enemy ships, lasers, meteors, background tiles | https://kenney.nl/assets/space-shooter-remastered |
| Space Shooter Extension | Boss parts, stations, extra pieces | https://kenney.nl/assets/space-shooter-extension |
| Planets | Background decoration (parallax) | https://kenney.nl/assets/planets |
| Particle Pack | Explosions, vent ring, sparkles | https://kenney.nl/assets/particle-pack |
| UI Pack – Sci-Fi | Buttons, panels, bars, cards | https://kenney.nl/assets/ui-pack-sci-fi |
| Kenney Fonts | UI font (create TMP font assets) | https://kenney.nl/assets/kenney-fonts |
| Sci-fi Sounds | Shots, thrusters, vent, overheat | https://kenney.nl/assets/sci-fi-sounds |
| Impact Sounds | Hits, explosions | https://kenney.nl/assets/impact-sounds |
| Interface Sounds | UI clicks, card select | https://kenney.nl/assets/interface-sounds |
| Music Jingles | Level-up, victory, defeat stings | https://kenney.nl/assets/music-jingles |

**Already imported** (done during setup; don't download again). Each folder includes the pack's `License.txt`:

| Folder | Contents |
|---|---|
| `Assets/_Project/Art/Kenney/SpaceShooterRemastered/` | Player ships, UFOs, and subfolders `Enemies`, `Lasers`, `Meteors`, `Effects`, `Damage`, `Parts`, `Power-ups`, `UI`, `Backgrounds` (tileable backgrounds) |
| `Assets/_Project/Art/Kenney/SpaceShooterExtension/` | 1× sprites: `Ships`, `Station`, `Parts`, `Missiles`, `Effects`, `Meteors`, `Rockets`, `Rocket parts`, `Building`, `Astronauts` (use for the boss) |
| `Assets/_Project/Art/Kenney/Planets/` | `planet00–09.png` (background parallax) |
| `Assets/_Project/Art/Kenney/ParticlePack/` | Transparent particle textures (circles, sparks, smoke, flares) plus a `Rotated` subfolder |
| `Assets/_Project/Art/Kenney/UIPackSciFi/` | Default-resolution UI sprites in `Blue`, `Green`, `Grey`, `Red`, `Yellow`, `Extra` |
| `Assets/_Project/Art/Kenney/Fonts/` | All Kenney fonts (`Kenney Future`, `Kenney Future Narrow`, `Kenney Pixel`, …) plus `kenvector_future*.ttf`. Make TMP font assets from `Kenney Future` and `Kenney Future Narrow` |
| `Assets/_Project/Audio/Kenney/SciFiSounds/` | Lasers, engines, thrusters, explosions, force fields |
| `Assets/_Project/Audio/Kenney/ImpactSounds/` | Impact sounds (footsteps removed) |
| `Assets/_Project/Audio/Kenney/InterfaceSounds/` | UI clicks, confirm, back, error, select |
| `Assets/_Project/Audio/Kenney/MusicJingles/` | `8-Bit jingles` and `Hit jingles` (level-up, victory, defeat stings) |
| `Assets/_Project/Audio/Kenney/SpaceShooterRemastered/` | `sfx_laser1/2`, `sfx_lose`, `sfx_shieldUp/Down`, `sfx_twoTone`, `sfx_zap` |

The full unzipped packs, including the 2× sprites, spritesheets and other jingle styles, are in `D:\Game Dev\Latest Projects\KenneyDownloads\` outside the project. Copy from there only if something is missing.

- Sprite import settings: Pixels Per Unit 100, Filter Bilinear, Compression Normal, Mesh Type Full Rect for anything tiled. Write an `AssetPostprocessor` under `Scripts/Editor` that applies these to `Art/Kenney/**`, so the settings are in code rather than set by hand.
- Before the final commit (M9), delete the art and audio files the game doesn't use.

---

## 11. Running tests from the command line

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml -logFile -
```

Close the Unity Editor first (batch mode can't open a project that's already open), or run the tests from **Window → General → Test Runner** instead.

**Required EditMode tests:**

- `XpModel`: thresholds and multiple level-ups from one large pickup
- `UpgradeRoller`: 3 distinct options, excludes max-level options, respects the 4-weapon cap, fallback fill, deterministic with a seed
- `HeatModel`: heat added per shot, cooling, overheat lockout timing, vent threshold and cooldown, vent radius and damage formula
- `ShopModel`: cost curve, can't buy at max level or without enough coins
- `SaveSystem`: round trip, corrupt-file fallback, version migration

---

## 12. README.md (a deliverable; write it in M9)

1. Title, a one-line pitch, **a "Play in browser" link (itch.io)** and a GIF at the top
2. A 60-second gameplay video link
3. Features (bullet list)
4. **Architecture**: a short diagram or list covering services, state machine, events, ScriptableObject data, pools
5. **The Heat/Vent mechanic**: the design reasoning in 4–5 lines
6. **Performance**: device, enemy count, fps, a Profiler screenshot, and the GC allocation result
7. **Tests**: what's covered and how to run them
8. Monetisation: rewarded ad placements and why they were chosen (revive and double coins are non-intrusive and the player opts in)
9. What I'd do next (shows judgement): more weapons, Addressables, a remote config for balancing, a cloud save
10. Credits: Kenney (CC0)

---

## 13. Definition of done

- [ ] A full run (5 minutes) is completable, with both victory and defeat paths
- [ ] Heat/Vent works and is readable on the HUD
- [ ] 4 weapons, 8 passives, 3 enemy types and the boss
- [ ] Coins and shop persist across app restarts
- [ ] Revive and Double Coins work (mock everywhere, real test ads on Android if M8 was done)
- [ ] All EditMode tests pass
- [ ] 60 fps with 300+ enemies on the test phone; no per-frame GC allocations
- [ ] WebGL build live on itch.io; Android APK builds
- [ ] README, GIF and video done
- [ ] The developer can explain every system in 1–2 minutes each
