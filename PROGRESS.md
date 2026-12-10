# Scrap Swarm: Progress

The build spec is in `CLAUDE.md`. Milestones are built in order; each ends with an Editor test by the developer and one commit.

| Milestone | Status |
|---|---|
| M0 Project setup | Done (committed) |
| M1 Player, Blaster, Drones | Done (committed) |
| M2 Scrap, XP, level-up cards | Done (committed) |
| M3 Heat/Vent, Dasher, Gunner, waves | Done (committed) |
| M4 Boss, victory and defeat | Done (committed) |
| M5 Save, coins, shop, settings | Done (committed) |
| M6 Polish and audio | Done (committed) |
| M7 Rewarded ads and analytics | Done (committed) |
| M8 Android build, real test ads, Profiler | Done: test rewarded ad shows on a real phone (vivo V2059, Android 13); Profiler connected (committed) |
| M9 Web build, README | Done (committed): Web build works locally, unused assets deleted, README and cover written. Still to do by hand: itch.io upload, GIF, video, screenshots and Profiler numbers |

---

## M0: Project setup

### What was built
- The folder structure from spec section 3 under `Assets/_Project/`. Empty folders hold a `.gitkeep` so git keeps them (Unity ignores dot-files, so no `.meta` is made for it).
- Three assembly definitions:
  - `ScrapSwarm.Runtime` (`Scripts/`) references Input System, uGUI and TextMeshPro. Cinemachine is added to it in M1, once the package is installed.
  - `ScrapSwarm.Editor` (`Scripts/Editor/`) is Editor-only and references Runtime.
  - `ScrapSwarm.Tests.EditMode` (`Tests/EditMode/`) references Runtime and NUnit.
- `KenneySpriteImporter`, an `AssetPostprocessor` that applies the sprite import settings to everything in `Art/Kenney/`: Sprite, 100 PPU, Bilinear, Normal compression, no mipmaps, Full Rect for `Backgrounds/` (tiled) and Tight for the rest.
- `ProjectSetupMenu` adds the menu **Scrap Swarm → Setup**:
  - **1. Install Packages** adds Cinemachine (resolved to `com.unity.cinemachine` 6.6.0, which follows the Editor's version number but is the 3.x API: `Unity.Cinemachine`, `CinemachineCamera`) and removes the template's tutorial framework (`com.unity.learn.iet-framework`), which only served the deleted Welcome folder.
  - **2. Create Scenes** creates `Boot`, `MainMenu` and `Game` in `Assets/_Project/Scenes/` (orthographic camera each; Boot also has a `Bootstrap` object) and sets the build list to Boot, MainMenu, Game. Existing scenes are never overwritten.
- `Bootstrap` (Boot scene) marks itself `DontDestroyOnLoad`, sets 60 fps on mobile and loads MainMenu. The services it will own come in later milestones.
- `SceneNames` keeps the scene names as constants.
- `ProjectSetupTests` (2 EditMode tests) check that the build list is Boot, MainMenu, Game in that order and that the files exist.
- Removed the template's `Assets/Welcome/` and `Assets/Scenes/SampleScene.unity`.

### Files that matter
- `Assets/_Project/Scripts/ScrapSwarm.Runtime.asmdef`
- `Assets/_Project/Scripts/Core/Bootstrap.cs`, `Assets/_Project/Scripts/Core/SceneNames.cs`
- `Assets/_Project/Scripts/Editor/ProjectSetupMenu.cs`, `Assets/_Project/Scripts/Editor/KenneySpriteImporter.cs`
- `Assets/_Project/Tests/EditMode/ProjectSetupTests.cs`

### Manual Editor steps (M0)
1. Let Unity recompile. The Console should have no errors.
2. **Scrap Swarm → Setup → 1. Install Packages**. Wait for `[Setup] Packages updated` and the recompile.
3. **Scrap Swarm → Setup → 2. Create Scenes**.
4. In the Project window, right-click `Assets/_Project/Art/Kenney` → **Reimport**, so the import settings apply to art that was imported before the postprocessor existed.
5. **Window → General → Test Runner → EditMode → Run All**. Both tests pass.
6. Open `Game.unity` and press Play: a dark empty scene with no errors. Then open `Boot.unity` and press Play: it switches to MainMenu.

### Decisions
- Packages are installed from a menu item that calls the Package Manager API, not by hand-editing `Packages/manifest.json`, so Unity resolves versions and dependencies itself.
- The Input System is already the only input backend (Player Settings → Active Input Handling = Input System Package).
- `Assets/Settings/` (URP assets and the template's `InputSystem_Actions`) is kept. M1 decides whether to use those actions or create our own.

### Known issues
- When **2. Create Scenes** asks to save the open scene, choose **Don't Save** if it's the deleted SampleScene; saving brings it back. (It happened once in M0, and the stray scene was deleted before the commit.)
- Pressing Play directly in `Game` skips Boot. That's fine for now; once services exist (M5 and later), they need a fallback when Boot didn't run.
- The template's Visual Scripting and Version Control packages are still installed. They're unused but harmless; they could be removed later.


---

## M1: Player, Blaster, Drones

### What was built
- **Player** (`Gameplay/Player/`):
  - `ShipControls` defines the Move action in code: WASD, arrow keys and the gamepad left stick. The on-screen stick feeds the same left stick.
  - `PlayerController` steers with acceleration and deceleration, turns the sprite to face the heading, and clamps to the arena.
  - `PlayerHealth` handles contact damage, 0.5 s of blinking i-frames, and death.
- **Physics:** player and enemies use Dynamic Rigidbody2D with gravity 0. They get real contacts and pushing, and the code sets their velocity. Bolts use Kinematic bodies with trigger colliders.
- **Weapons** (`Gameplay/Weapons/`):
  - `Weapon` is the base class: data, level and fire-rate timer.
  - `BlasterWeapon` fires at the nearest enemy in range.
  - `Projectile` is pooled. It hits once, adds knockback, and expires after its range.
- **Enemies** (`Gameplay/Enemies/`):
  - `Enemy` is pooled and chases with a random target offset. Knockback fades out, and a hit gives a small scale punch (the real white flash comes in M6).
  - `EnemyRegistry` is a static list with O(1) swap-remove and a linear nearest-enemy scan.
  - `EnemySpawner` spawns at a fixed 1.5/s on a ring outside the camera view, clamped to the arena, with a cap of 350.
- **Core:**
  - `GameEvents` is a static event hub (player health changed, damaged, died; enemy killed).
  - `PrefabPool<T>` wraps `ObjectPool<T>` with prewarming.
  - `Health` (plain C#) and `Arena` (static bounds).
- **Data:** `WeaponData` (with a 5-level stats table) and `EnemyData` ScriptableObjects.
- **UI:**
  - `HealthBarView` listens to GameEvents.
  - `TouchControlsVisibility` hides the stick when there's no touchscreen. Tick *Show In Editor* to test the stick with the mouse.
- **Temporary run flow:** `RestartOnPlayerDeath` reloads the scene 2 s after death. M4 replaces it with the state machine.
- **Setup:** `Editor/M1Setup.cs`, menu **Scrap Swarm → Setup → 3. Build M1**, creates:
  - Data: `Data/Weapons/Blaster.asset` and `Data/Enemies/Drone.asset`
  - Prefabs: `Prefabs/Player/Player`, `Prefabs/Projectiles/PlayerBolt`, `Prefabs/Enemies/Drone` and `Prefabs/UI/HUD`
  - The Game scene wiring: arena background and border, Global Light 2D, player, CinemachineBrain plus a Follow Camera (Position Composer with a 0.1 dead zone and ortho size 7), Enemy Spawner, HUD, EventSystem (Input System UI module) and Run Flow
  - It keeps whatever already exists. Delete an item to regenerate it.
- **Tests:** `HealthTests` (6) and `ArenaTests` (3).

### Manual Editor steps (M1)
1. **Project Settings → Tags and Layers → Layers.** Set User Layer 6 `Player`, 7 `Enemy`, 8 `PlayerProjectile` and 9 `EnemyProjectile` (the last is for M3 Gunner bullets).
2. **Project Settings → Physics 2D → Layer Collision Matrix.** Leave only these three pairs ticked among those four layers:
   - Player ↔ Enemy
   - Enemy ↔ PlayerProjectile
   - Player ↔ EnemyProjectile

   Untick every other box in their rows, including each layer with itself (Enemy ↔ Enemy is required off) and each with Default, TransparentFX, Ignore Raycast, Water and UI.
3. Let scripts compile, with no Console errors.
4. **Scrap Swarm → Setup → 3. Build M1 (data, prefabs, Game scene).**
5. Test Runner → EditMode → Run All: 11 tests pass.
6. Play the Game scene (see the test list in the M1 summary).

### Decisions
- **Input actions defined in code,** not in an `.inputactions` asset: every binding is visible in one file. The template's `Assets/Settings/InputSystem_Actions` is left alone; the EventSystem uses the Input System's default UI actions.
- **Arena bounds are a clamp in code, not wall colliders.** It's cheaper and simpler, and the camera doesn't need a confiner yet.
- **Contact damage is checked on the player,** because the i-frames belong to the player.
- **EnemySpawner owns the "how/where"; M3's WaveDirector will own the "when/what".**

### Known issues
- The hit feedback is a scale punch, not the spec's white flash (that's the M6 shader). There are no damage numbers or VFX yet (M6).
- Blaster heat per shot is in the data but unused until M3.
- Near an arena edge, a spawn can be clamped on-screen.

---

## M2: Scrap, XP, level-up cards

### What was built
- **Pure logic, tested** (`Progression/`):
  - `XpModel`: needs `5 + 3 × level` XP per level; one pickup can give several levels.
  - `UpgradeRoller` (seeded `System.Random`): picks 3 distinct cards, skips maxed options, weights by rarity (60/30/10), offers new weapons only below 4 owned, and fills empty slots with Coins then Heal.
  - `PlayerStats`: final = (base + flat) × (1 + sum of percents).
  - `Health.IncreaseMax`.
- **Scrap** (`Gameplay/Pickups/`):
  - `ScrapSystem` drops scrap from `EnemyData.RollDrop()` (Drone: small, with a 5 % chance of medium). Pickups pop out, get pulled in once inside the magnet radius, and are collected.
  - It moves every pickup in one loop, with no colliders and no per-pickup Update.
  - `ScrapPickup` is a pooled data holder.
- **Loadout:** `PlayerLoadout` (on the Player) holds passive levels and weapons, and applies picks:
  - Max HP goes to `PlayerHealth.IncreaseMax`.
  - Move speed goes to `PlayerController.SpeedMultiplier`.
  - Damage and fire-rate bonuses are read by `Weapon`.
  - Magnet radius is read by `ScrapSystem`.
- **Weapons:**
  - `Weapon` now binds to `PlayerStats`, can level up, and doesn't fire while paused.
  - `ScatterWeapon` fires an even cone of pellets.
  - `WeaponData` gained `rarity`, `weaponPrefab`, `projectileCount` and `spreadAngle`.
- **Run flow:** `RunProgression` turns scrap into XP, raises `OnXpChanged` and `OnLevelUp`, sets `timeScale` to 0, rolls cards, applies the pick, and opens one screen per level gained. It has a reroll count (0 until M5) and an optional fixed seed for testing.
- **UI:**
  - `LevelUpScreen` shows 3 cards and a Reroll button (hidden at 0). It uses unscaled time, has a 0.35 s input delay, and selects the first card for gamepad and keyboard.
  - `LevelUpCardView` / `CardContent` show the icon, name, "Lv 2 > 3" (the Kenney fonts have no arrow glyph) or "New", the description and the rarity colour.
  - `XpBarView` shows the XP bar and "Lv N".
- **Data** (made by the setup script):
  - `Data/Weapons/Scatter.asset` (Rare): 3→7 pellets, 6 damage, 1 shot/s, heat 8, range 6, 40° cone.
  - `Data/Upgrades/`: Reinforced Hull (+15 max HP, flat, Common), Thrusters (+8 % speed, Common), Magnet Coil (+0.6 radius, flat, Common) and Overcharge (+10 % damage, Rare).
  - `Data/UpgradeCatalog.asset` lists the 4 passives, Blaster and Scatter, plus the fallback card icons.
  - TMP font assets `Kenney Future SDF` and `Kenney Future Narrow SDF` in `Art/Kenney/Fonts/`.
- **Setup:** `Editor/M2Setup.cs`, menu **Scrap Swarm → Setup → 4. Build M2**:
  - creates the data above, the pellet, weapon and scrap prefabs, and `Prefabs/UI/LevelUpScreen`
  - adds `PlayerLoadout` to Player.prefab and the XP bar and level text to HUD.prefab
  - adds Scrap System, LevelUpScreen and Run Progression to the Game scene
  - Shared helpers moved to `Editor/SetupUtils.cs`.
- **Tests:** `XpModelTests` (12), `UpgradeRollerTests` (10), `PlayerStatsTests` (4) and one new Health test. 38 EditMode tests in total.

### Manual Editor steps (M2)
1. **Window → TextMeshPro → Import TMP Essential Resources**, then click Import. This adds `Assets/TextMesh Pro/`.
2. Let scripts compile, with no Console errors.
3. **Scrap Swarm → Setup → 4. Build M2 (upgrades, scrap, level-up screen).**
4. Test Runner → EditMode → Run All: 38 tests pass.
5. Play the Game scene.

### Decisions
- **The 4 M2 passives** are the ones that work without heat: Hull, Thrusters, Magnet Coil and Overcharge. Heat Sink, Coolant Pump, Rapid Cycler and Nano Repair come in M3.
- **Rarities aren't in the spec**, so I chose them: Overcharge and Scatter are Rare, the rest Common.
- **Fallback fill** alternates Coins and Heal, so 0 valid options gives Coins, Heal, Coins.
- **"+25 coins" cards** add to `RunProgression.BonusCoins`. They're paid out at run end in M5.
- **Scrap uses squared-distance checks in one loop,** not physics triggers, so hundreds of pickups cost almost nothing.
- **Upgrade cards are matched to data by `id`,** which keeps `UpgradeRoller` free of Unity types.

### Known issues
- TMP Essentials ship `LiberationSans.ttf.meta` in an old importer format. It was upgraded once by changing Font Size to 17 and clicking Apply in its Inspector (that setting only affects legacy Text).
- Scrap pops straight out; the arc and sparkle come in the M6 polish pass.
- If the Kenney font lacks "→", TMP draws it with its default fallback font.
- Uncollected scrap never despawns. Fine at this scale; revisit if the pools grow too large.

---

## M3: Heat and Vent, Dasher, Gunner, waves, Orbit Drones, Arc Mine

### What was built
- **Heat** (`Gameplay/Heat/`):
  - `HeatModel` (plain C#, tested) holds the spec 4.2 rules: heat per shot, 20/s cooling × multiplier, overheat lockout at 100 for 2.5 s with heat then reset to 0, and vent at ≥ 40 heat with a 3 s cooldown. Vent radius is `2 + heat × 0.04` and damage is `heat × 0.6`.
  - `PlayerHeat` (on the Player) ticks the model, reads the Vent input and does the shockwave: `EnemyRegistry.DamageInRadius` plus a `ShockwaveRing` visual. It raises `OnHeatChanged`, `OnOverheated` and `OnVented`.
  - Vent input: Space, gamepad South, or the touch Vent button. The button is an `OnScreenButton` acting as gamepad South, the same trick as the stick.
- **Weapons:**
  - `Weapon` is now just data, level and bonuses. The new `AutoFireWeapon` holds the fire timer and the heat rules: no firing while overheated, and heat per shot × Heat Sink.
  - Blaster, Scatter and Arc Mine extend `AutoFireWeapon`. Orbit Drones extends `Weapon` directly: it never fires, so it has no heat and keeps working through an overheat.
  - `OrbitDronesWeapon` / `OrbitDrone`: 1–4 kinematic trigger drones (4 built into the prefab, enabled by level). They hit an enemy once per pass. Rapid Cycler spins them faster.
  - `ArcMineWeapon` / `ArcMine`: drops a pooled mine behind the ship's heading. It blinks faster as its 1 s fuse runs down, then blasts by distance check (no physics).
- **Enemies:**
  - `Enemy` gained hooks (`OnSpawned`, `GetMoveVelocity`, `Tick`, `FacingDirection`). The base class is still the Drone.
  - `DasherEnemy`: approach, then a 0.6 s telegraph (red flash and a line as long as the dash), then a 3× speed dash and a short recovery. The direction locks when the telegraph starts, so the dash can be dodged.
  - `GunnerEnemy`: holds about 6 u away (strafes inside a ±0.75 band) and fires a slow pooled `EnemyBullet` every 2 s when within 9 u.
  - `EnemyContext` gives each enemy its target and the bullet pool at spawn, so nothing looks them up.
- **Waves:**
  - `WaveProfile` (ScriptableObject): a spawn-rate curve, a timed enemy mix with weights, swarm bursts and the 350 cap. `PickEnemy(time, roll)` is tested.
  - `WaveDirector` runs the clock, the curve, the mix and the bursts. It has a **Start Time** field to jump ahead for testing.
  - `EnemySpawner` now only owns the pools (one per enemy prefab, prewarmed by the director) and the spawn ring.
- **Passives:** Heat Sink (−10 % heat per shot), Coolant Pump (+15 % cooling), Rapid Cycler (+10 % fire rate) and Nano Repair (+0.5 HP/s, via `PlayerHealth.RegenPerSecond`).
- **HUD:**
  - Heat bar at bottom centre with a tick at 40 %. Its colour goes normal → warning at 75 % → flashing at 90 % and during the lockout. The label reads HEAT, VENT READY [SPACE] or OVERHEATED.
  - `m:ss` run timer at top centre. It writes into a reused char buffer, so it never allocates.
  - Vent button bottom right inside TouchControls, dimmed while a vent isn't possible.
- **Setup:** `Editor/M3Setup.cs`, menu **Scrap Swarm → Setup → 5. Build M3**:
  - creates the Dasher, Gunner, EnemyBullet, ArcMine and the two weapon prefabs
  - creates the Dasher/Gunner/OrbitDrones/ArcMine data, `Data/Waves/MainRun.asset` and the 4 upgrades, and adds them to the catalog
  - adds `PlayerHeat` and a VentRing to Player.prefab, and the heat bar, timer and Vent button to HUD.prefab
  - sets the enemy bullet on the Enemy Spawner and adds a Wave Director to the Game scene
  - `CreateText` moved into `SetupUtils`. M1Setup no longer sets the spawner's removed `enemy` field.
- **Tests:** `HeatModelTests` (18) and `WaveProfileTests` (5).

### Manual Editor steps (M3)
1. Let scripts compile, with no Console errors.
2. **Scrap Swarm → Setup → 5. Build M3 (heat, vent, enemies, waves, weapons).**
3. Test Runner → EditMode → Run All.
4. Play the Game scene. To test later waves, set **Start Time** on *Wave Director* (for example 100 for Gunners, 145 for the first swarm burst).

### Decisions
- **No venting while overheated.** Otherwise the lockout would become a free maximum-size blast.
- **Heat per shot raised above the spec after play-testing:** Blaster 4 → 12, Scatter 8 → 12, Arc Mine 6 → 10. At 4, the Blaster made 8 heat/s against 20/s cooling, so heat never built up. Now the Blaster alone (24/s) reaches the 40 % vent threshold in about 10 s of steady fire, and Blaster + Scatter (36/s) overheats in about 6 s unless you vent.
- **Heat stays at 100 during the lockout,** then drops to 0. The full, flashing bar reads as "locked".
- **Heat per shot isn't changed by fire rate.** More shots per second already means more heat per second, which is the trade-off the spec describes.
- **Behaviour timings live on enemy prefabs; shared stats live in `EnemyData`.** The prefab is the behaviour, so its tuning stays with it.
- **Arc Mine only drops when an enemy is within 8 u,** so it doesn't waste mines or heat on an empty screen.
- **Bursts spawn evenly on the off-screen ring.** Near an arena edge the clamp bunches some on the edge.
- **Rarities:** Orbit Drones and Arc Mine are Rare, Rapid Cycler is Rare, and Nano Repair is Epic, the first Epic card.

### Known issues
- Fixed during M3: the first Setup 5 run left Player.prefab without `PlayerHeat`. `PlayerLoadout` requires `PlayerHeat`, so `LoadPrefabContents` adds one in memory ("Creating missing PlayerHeat component…"), and the setup's "already there?" check then skipped the save. The step now keys on the VentRing child. `PlayerHeat` logs a clear error if its ring is ever missing.
- No screen shake or hit-stop on vent yet; those come in the M6 polish pass. The ring and knockback carry the feedback for now.
- Dashers can overshoot the arena edge mid-dash; they walk back in.
- Fixed in M4: regular spawning now stops when the boss warning starts at 4:57.

### Next: M4
Scrap Titan boss (3 attacks, phases at 66 % and 33 %), the warning 3 s before it arrives and its HP bar, and the `GameStateMachine` with Victory and Defeat flows. This replaces `RestartOnPlayerDeath` and the pausing in `RunProgression`.


## M4: Scrap Titan, game states, Victory and Defeat

### What was built
- **`GameStateMachine`** (`Core/`, plain C#, tested): one current `IGameState`; every change runs the old state's `Exit` and then the new state's `Enter`. Changing to the current state does nothing, and changing state from inside `Enter`/`Exit` throws (states move on from `Tick`).
- **`GameFlow`** (`Core/GameFlow.cs`, in the Game scene) owns the machine and the eight states in `Core/GameStates.cs`:
  - Countdown (3-2-1 frozen, then "GO!") → Playing ⇄ Paused (Escape, gamepad Start or the top-right button)
  - Playing → LevelUp → Playing. Playing polls `RunProgression.HasPendingLevelUp`; LevelUp pauses and calls `BeginChoosing`, which calls back when the cards are picked. `RunProgression` no longer touches `Time.timeScale`.
  - Playing → BossIntro at 4:57: waves stop, `OnBossIncoming` shows the warning, and at 5:00 the boss spawns and play returns to Playing.
  - Playing/BossIntro → Dead (1.5 s beat) → GameOver; boss killed → Victory (1.2 s slow motion, then freeze).
  - The states are the only code that sets `Time.timeScale` during a run.
- **Scrap Titan** (`TitanBoss : Enemy`):
  - Enters fast from above the screen, then chases slowly and attacks in a **fixed rotation** per phase:
    - **Radial burst:** 0.5 s orange wind-up, then rings of pooled enemy bullets. Every other ring is offset by half a gap.
    - **Summon:** cyan wind-up, then 8 drones in a ring around it.
    - **Charge:** 0.9 s red flash and a wide lane showing the path, then a 10 u/s charge that stops at the arena wall, then a 0.8 s recovery.
  - Phases, via `BossPhaseTracker` (plain C#, tested), at 66 % and 33 % HP:

    | Phase | Attack gap | Bullets per ring | Rings | Rotation |
    |---|---|---|---|---|
    | 1 | 2.6 s | 14 | 1 | burst, charge |
    | 2 | 2.2 s | 18 | 2 | burst, summon, charge |
    | 3 | 1.6 s | 22 | 3 | burst, charge, summon, charge |

    Move speed also rises to 1.15× in phase 2 and 1.3× in phase 3.
  - The hull tint reddens each phase, and the next attack comes quickly after a phase change.
  - `Enemy` gained `OnDamaged`/`OnDied` hooks, `knockbackTaken` (the Titan takes 5 %) and `hitPunchScale`. `EnemyContext` now carries the spawner, for summons.
- **Waves:** `WaveProfile` has `boss`, `bossTime` (300) and `bossWarningTime` (3). `WaveDirector` gained `StopWaves`, `SpawnBoss` (just above the view) and `JumpTo` (skips past bursts).
- **Events:** `OnBossIncoming`, `OnBossSpawned`, `OnBossHealthChanged`, `OnBossPhaseChanged`, `OnBossDefeated`, `OnRunEnded(RunSummary)`.
- **UI:**
  - HUD: boss bar under the timer (name, phase, ticks at 66/33 %) and the pulsing "TITAN APPROACHING" banner. No bundled font has ⚠, so the sign is a yellow UI diamond with "!".
  - `FlowScreens.prefab`: countdown, pause button and panel (Resume, Quit to menu), and the end panel (VICTORY/DEFEAT, time, level, kills, coins earned, Retry, Menu).
  - Minimal main menu (Play, Quit; Quit hidden on Web) so "Menu" leads somewhere. M5 adds Shop, Settings and Stats.
- **Coins:** `RunRewards.CoinsEarned` (plain C#, tested) = scrap / 2 + 100 on a win + "+25 coins" cards. They're shown on the end screen; M5 saves them.
- **Editor-only debug keys** (inside `#if UNITY_EDITOR`, so not in builds): **F1** jumps the clock to 4:50 (10 s before the boss); **F2** takes 10 % off the boss's HP.
- **Removed:** `RestartOnPlayerDeath` (and M1Setup's "Run Flow"). The shared button builder moved from M2Setup to `SetupUtils.CreateButton`.
- **Setup:** `Editor/M4Setup.cs`, menu **Scrap Swarm → Setup → 6. Build M4**: Titan prefab and data, boss on MainRun.asset, HUD boss bar and warning, FlowScreens prefab, the main menu in MainMenu.unity (with an EventSystem), and in Game.unity it removes "Run Flow", adds FlowScreens and a wired "Game Flow".
- **Tests:** `GameStateMachineTests` (9), `BossPhaseTrackerTests` (13 cases), `RunRewardsTests` (8 cases). 91 EditMode cases in total.

### Manual Editor steps (M4)
1. Let scripts compile, with no Console errors. A missing-script warning on "Run Flow" is expected until step 2 removes it.
2. **Scrap Swarm → Setup → 6. Build M4 (boss, game states, end screens, main menu).**
3. Test Runner → EditMode → Run All.
4. Play the Game scene: countdown, then F1 to jump to 4:50, the warning at 4:57, the boss at 5:00. Use F2 to step through the phases to Victory. Let enemies kill you for the Defeat path. Check Escape pauses and both end-screen buttons work.

### Decisions
- **Pause only from Playing.** The countdown, level-up and end screens are already frozen, and BossIntro is 3 s long.
- **Regular waves stop for the boss fight;** the Titan's summons supply the adds. Kept spawning at 6/s plus bullet rings would be unreadable.
- **The Dead state is a 1.5 s beat for now.** M7 puts the revive offer there; M6 adds the slow-motion death beat.
- **Fixed attack rotation, not random,** so the fight can be learned. Phase 1 has no summon, so each phase adds something.
- **The boss uses the normal enemy pool and registry,** so weapons, vent and Arc Mine hit it with no special cases.

### Known issues
- No screen shake, hit-stop or boss explosion yet (M6).
- Coins aren't saved yet (M5).
- The pause panel has no Settings button yet (M5).

### Next: M5
Save system (with tests), coins, `ShopModel` (with tests), the Shop, Settings and Stats screens, and the main menu flow.


## M5: Save system, coins, shop, settings, stats

### What was built
- **Save** (`Save/`):
  - `SaveData`: version, coins, shop levels (id/level pairs, because JsonUtility can't write dictionaries), settings (music, SFX, vibration, show FPS) and stats (runs, wins, best time, total kills).
  - `SaveSystem` (plain C#, tested):
    - Writes `save.tmp`, then swaps it in for `save.json` (`File.Replace`, or delete + move where Replace isn't supported).
    - `Load` never throws. A missing file gives defaults; a corrupt one gives defaults and a warning. If `save.json` is bad but a complete `save.tmp` exists (a crash between writing and swapping), it recovers from that.
    - Files are read onto a `version = 0` object, so a file without a version field is version 0. `Migrate` steps it up to the current version (1) and cleans impossible values (negative coins, volumes outside 0–1, null blocks).
  - `SaveService` holds the one in-memory copy; `Services` (Core) creates it once, plus a persistent `[Services]` object (`ServiceRoot`).
- **When it saves** (spec 4.10):
  - run end: `ServiceRoot` hears `OnRunEnded`, `RunRecord.Apply` banks the coins and stats, then it saves
  - each shop purchase
  - when the Settings panel closes (not on every slider step)
  - `OnApplicationPause(true)` and on quit
- **Services:** `Bootstrap` (Boot scene) calls `Services.Initialize()`. If Play is pressed in another scene, the first use of `Services.Save` creates them, so every scene still works on its own.
- **Shop:**
  - `ShopModel` (plain C#, tested): going from level n to n + 1 costs round(50 × 1.6ⁿ) = 50, 80, 128, 205, 328. You can't buy at max level or without enough coins, and the max level is set per item.
  - `ShopItemData` and `ShopCatalog` (ScriptableObjects in `Data/Shop/`), with the 5 spec items: Hull Plating, Weapon Calibration, Salvage Magnet, Cryo Core, and Reroll Chip (max 3).
  - **At run start**, `ShopUpgradesApplier` (in the Game scene, in `Start`) applies each bought level:
    - stat bonuses through `PlayerLoadout.ApplyPermanentBonus`; Hull Plating is a percentage of the starting max HP
    - Reroll Chips through `RunProgression.AddRerolls`
    - It logs one `[Shop] … applied` line per item.
- **Screens:**
  - Main menu: Play, Shop, Settings, Stats, Quit (hidden on Web), and the coin balance.
  - Shop: rows with level pips, price (or MAX) and a Buy button that's disabled when you can't afford it.
  - Settings: music and SFX sliders, vibration toggle (Android and Editor only), Show FPS. It's one prefab (`SettingsPanel.prefab`), nested in the main menu and in the pause menu (which now has Resume, Settings and Quit to menu). In the pause menu, Escape closes Settings first.
  - Stats: runs, wins, best time and total kills.
- **HUD:** a coin counter (coins this run would bank, via `OnRunCoinsChanged`) and an optional FPS counter. Both write numbers through `NumberText`'s reused char buffer, so they don't allocate.
- **Events:** `OnRunCoinsChanged`, `OnSettingsChanged`.
- **Editor menu:** Scrap Swarm → Save → Open save folder / Add 1000 coins / Delete save. The last two are disabled in Play mode.
- **Setup:** `Editor/M5Setup.cs`, menu **Scrap Swarm → Setup → 7. Build M5**:
  - creates the shop items, the catalog and SettingsPanel.prefab
  - adds the HUD counters, and the Settings button and panel to FlowScreens
  - replaces the M4 placeholder main menu
  - adds "Shop Upgrades" to the Game scene
- **Tests:** `SaveSystemTests` (13), `ShopModelTests` (11 cases), `RunRecordTests` (3). 118 EditMode cases in total.

### Manual Editor steps (M5)
1. Let scripts compile, with no Console errors.
2. **Scrap Swarm → Setup → 7. Build M5 (save, shop, settings, stats, main menu).**
3. Test Runner → EditMode → Run All.
4. Check that coins persist and shop upgrades apply:
   1. Play the Game scene, finish a run (F1/F2 make a win quick), and note the coins earned.
   2. Stop, then play the MainMenu scene: the balance includes those coins. Or use Save → Add 1000 coins (outside Play mode).
   3. Open the Shop and buy Hull Plating and Reroll Chip.
   4. Press Play in the menu. The Console shows `[Shop] … applied`, max HP is 105 (with Hull Plating at level 1), and the level-up screen shows a Reroll button.
   5. Stop and play again: the levels and coins are still there. Save → Open save folder shows `save.json`.
5. Settings: turn on Show FPS, then check the in-game counter and that the setting survives a restart. Check that Escape in the pause menu closes Settings first.

### Decisions
- **Cost uses the current level as n,** so the first level costs 50 (about one run of coins) and all five cost 791.
- **Settings are written when the panel closes,** not on each slider step, to avoid dozens of file writes per drag. Pause and quit also save.
- **A static `Services` locator,** not a DI package: the spec allows no extra packages, and there are only a few services.
- **Hull Plating's +5 % is of the starting max HP,** following the spec's wording; Reinforced Hull's +15 flat isn't multiplied.
- **The shop applies its bonuses in `Start`,** after every `Awake`, and before the first level-up can happen.

### Known issues
- The volume sliders are saved but have no audio to control until M6. Vibration is also stored for M6's haptics.
- On the Web build, persistence of `persistentDataPath` (IndexedDB) still needs checking in M9.

### Next: M6
The polish pass (section 7) and all audio: screen shake, hit-stop, hit flash, damage numbers, particles, sounds and music (using the saved volumes), and haptics (using the vibration setting).


## M6: Polish and audio (built in 4 batches, each checked for feel)

### Batch 1: screen shake, hit-stop, death slow motion, haptics
- **Screen shake:** `Gameplay/Feedback/ImpactFeedback.cs` sits on an "Impact Feedback" object with a `CinemachineImpulseSource` (Explosion shape, 0.3 s, Uniform). The follow camera has a `CinemachineImpulseListener`, so the shake is added on top of the follow movement.
  - It listens to events only: player hit, vent (stronger with more heat), Arc Mine blasts, each boss attack, boss phase change and boss death.
  - Strengths are serialized fields on ImpactFeedback, in world units (the view is 14 units tall), so they can be tuned in the Inspector.
  - Shakes run on real time (`CinemachineImpulseManager.IgnoreTimeScale`), so the boss-death shake doesn't freeze half-way when the Victory screen stops the game.
- **New events:** `OnBossAttack(TitanAttack)` (each burst ring, the summon, the charge launch) and `OnMineExploded(Vector2)`. The audio batch will use them too.
- **Hit-stop (0.04 s)** on vent and boss phase change, in `GameFlow`, because GameFlow owns `Time.timeScale`.
  - It only happens in Playing or BossIntro.
  - Any state change cancels it, and every state's `Enter` sets its own time scale (BossIntro now sets 1), so a hit-stop can never leave the game frozen.
- **Death slow motion:** Dead now runs at time scale 0.3 for 0.5 s of real time, then Game Over. The M4 field `deathBeat` (1.5 s) was renamed `deathSlowMoTime`, so scenes take the new default.
- **Haptics:** `Core/Haptics.cs` does a 40 ms pulse on Android when the player is hit, if Settings → Vibration is on. It uses Android's Vibrator service (cached), falling back to `Handheld.Vibrate`; that call is also what makes Unity add the VIBRATE permission.
- `ScrapSwarm.Runtime.asmdef` now references `Unity.Cinemachine`.
- **Setup:** `Editor/M6Setup.cs`, menu **Scrap Swarm → Setup → 8. Build M6 (polish and audio)**. Each batch adds its steps; finished steps are skipped, so run it again after each batch.

### Manual Editor steps (batch 1)
1. Let scripts compile, with no Console errors.
2. **Scrap Swarm → Setup → 8. Build M6 (polish and audio).**
3. Play the Game scene. Get hit, vent at low and high heat, let an Arc Mine go off, then F1 and F2 for the boss's attacks, phase changes and death. Die once to see the slow motion.

Batch 1 feel check: approved.

### Batch 2: white hit flash and damage numbers
- **White hit flash (0.08 s):** the shader `Art/Shaders/SpriteFlash.shader` ("ScrapSwarm/Sprite Flash") draws a sprite as a solid white silhouette. It's based on URP's Sprite-Unlit-Default, so flipping and instancing still work.
  - `Enemy.TakeDamage` swaps the SpriteRenderer to `Art/Materials/HitFlash.mat`. When the hit timer ends, or the enemy respawns from the pool, it swaps back to its normal material.
  - It swaps the material rather than using a MaterialPropertyBlock, so sprites keep batching: flashing enemies share one material, the rest share another.
  - The existing scale punch uses the same 0.08 s timer.
- **Damage numbers:** `Gameplay/Feedback/DamageNumber.cs` (one pooled world-space TextMeshPro) and `DamageNumberSpawner.cs`, which listens to the new `GameEvents.OnEnemyHit(position, damage)`.
  - Normal hits are white. Hits of 25 or more (vent, Arc Mine) are gold and larger.
  - Each number pops in, rises 0.8 units with an ease-out, then shrinks away over 0.6 s.
  - It only moves its transform. Writing the text happens once per hit, through `NumberText`; changing colour or alpha each frame would make TMP rebuild every number's mesh every frame.
  - The pool is prewarmed with 40 and capped at 80 active numbers; past the cap, a hit just shows no number.
- **Setup:** the same menu item (8) now also creates HitFlash.mat, sets it on the 4 enemy prefabs, creates `Prefabs/VFX/DamageNumber.prefab` and adds "Damage Numbers" to the Game scene.

### Manual Editor steps (batch 2)
1. Let scripts compile, with no Console errors.
2. **Scrap Swarm → Setup → 8. Build M6 (polish and audio)** again.
3. Play the Game scene. Shoot drones (white flash, white numbers), vent into a crowd (gold numbers), and hit the boss.
4. Tune on the "Damage Numbers" object (`normalSize`, `bigHitSize`, `heightAbove`), or on the DamageNumber prefab (`lifetime`, `riseHeight`, `popScale`).

Batch 2 feel check: approved.

### Batch 3: particles (and the scrap hop)
- **One shared ParticleSystem per kind of particle,** under "Particle Effects" in the Game scene: Fire, Sparks, Glow and Stars.
  - They never emit on their own; `Gameplay/Feedback/ParticleEffects.cs` calls `Emit()` with a position, velocity, size and colour.
  - The particle system's own buffer acts as the pool: no GameObject is created or enabled per effect, nothing allocates, and each kind is one draw call however many effects play at once.
- **Effects:**
  - **Explosions:** enemy death, Arc Mine and player death. The size comes from the new `EnemyData.explosionSize` (Drone 1, Dasher and Gunner 1.2, Titan 4).
  - **Muzzle flash:** a glow and two sparks per shot, or per Scatter volley. It uses the new `GameEvents.OnWeaponFired(weapon, muzzle, direction)`, which `AutoFireWeapon.AnnounceShot` raises. Arc Mine drops raise it with a zero direction: no flash, but the audio batch will use it.
  - **Hit sparks:** 2 per enemy hit.
  - **Scrap sparkle:** gold stars at the ship when scrap is collected.
  - **Vent ring:** 40 sparks that travel exactly to the blast radius, plus a cyan flash the size of the blast.
  - **Thruster trail:** a normal particle system on the Player prefab (Visual/Thruster). It emits by distance, so there's a trail while moving and nothing while still.
- **Shader:** `Art/Shaders/ParticleAdditive.shader` ("ScrapSwarm/Particle Additive"), a few lines of HLSL. Materials in `Art/Materials`: Particle_Fire (fire_01), Particle_Dot (circle_05), Particle_Star (star_06).
- **Scrap pops out in an arc:** `ScrapSystem` adds a parabola hop (0.35 units over 0.3 s) to the sprite only, via `ScrapPickup.SetPosition(position, lift)`; gameplay still uses the floor position.
- **Setup:** menu item 8 again. It creates the 3 materials, sets the explosion sizes (only where still 1), adds the thruster to Player.prefab and adds "Particle Effects" to the Game scene.

### Manual Editor steps (batch 3)
1. Let scripts compile, with no Console errors.
2. **Scrap Swarm → Setup → 8. Build M6 (polish and audio)** again.
3. Play: move around (thruster), shoot (muzzle flash, hit sparks), kill (explosions, scrap hop), collect scrap (sparkle) and vent (ring). F1/F2 for the Titan's big explosion. Die once.
4. Tune on "Particle Effects" (counts, sizes, speeds, colours) or on each child system (lifetimes, fade).

Batch 3 feel check: approved.

### Batch 4: audio
- **`Audio/AudioService.cs`** lives on the persistent `[Services]` object (created by `Services.Initialize`, reached through `Services.Audio`).
  - **Sound effects:** a fixed pool of 24 AudioSources (voices), so playing a sound creates nothing. When none is free, the voice closest to finishing is reused.
  - **Music:** two more sources, a loop (`PlayMusic`) and stings (`PlaySting`). Both use the music volume.
  - **Volumes:** the SFX and music volumes come from the save and follow `OnSettingsChanged` live.
- **`Audio/SoundEffect.cs`:** a ScriptableObject per sound, holding several clips (one picked at random), volume, a random pitch range (0.9–1.1 for most), `maxVoices` and `minInterval`. The 15 assets are in `Data/Audio/`.
  - The voice and interval limits keep dense moments readable: a vent that kills 40 drones plays at most 5 explosions.
- **`Audio/GameAudio.cs`** (Game scene) only listens to events:
  - weapon shots (each weapon's `WeaponData.fireSound`), enemy hits, explosions (the big one for the Titan and the player's death), player hit, scrap pickup
  - vent (deeper and louder at high heat), the overheat alarm
  - each boss attack, boss phase change
  - stings for level-up, the boss warning, victory and defeat
- **Music:** the imported Kenney packs have no music loops (every jingle is under 2 s), so the game uses spec 7's fallback: jingles as stings. `Audio/MusicCue.cs` plays a scene's optional loop and optional start sting; the loop fields are empty, and dropping in a CC0 loop is all it takes to add one.
- **Buttons:** `UI/ButtonFeedback.cs` adds a click sound and a 0.15 s scale punch (real time) on `onClick`, so it works with mouse, touch, keyboard and gamepad. Setup adds it to every button in the UI prefabs and the main menu, except the Vent button.
- **Sound choices** (all Kenney, CC0):

| Sound | Clips |
|---|---|
| Blaster | laserSmall |
| Scatter | laserRetro |
| Mine drop | SciFi impactMetal |
| Enemy hit | impactMetal_light |
| Explosion | explosionCrunch |
| Big explosion | lowFrequency_explosion |
| Player hit | impactPlate_heavy |
| Scrap | pluck |
| Vent | forceField 1–2 |
| Overheat | sfx_twoTone |
| Boss burst | laserLarge (low pitch) |
| Boss summon | forceField 3–4 (low pitch) |
| Boss charge | sfx_zap (low pitch) |
| Boss phase | impactBell_heavy |
| UI click | click_002 |

- **Setup:** menu item 8 again. It creates the sound assets, sets the 3 weapon fire sounds, adds ButtonFeedback to all buttons, and adds "Game Audio" (GameAudio + MusicCue) to the Game scene and "Menu Audio" to the MainMenu scene.

### Manual Editor steps (batch 4)
1. Let scripts compile, with no Console errors.
2. **Scrap Swarm → Setup → 8. Build M6 (polish and audio)** again.
3. Play from the MainMenu scene. Listen to the menu sting and clicks, then a run: shots, hits, explosions, scrap, level-up, overheat, vent, then F1/F2 for the boss. Move the volume sliders in Settings (main menu and pause) and check they apply immediately.

#### Batch 4 revision: a softer, thinner mix (after the first listen)
Feedback: the 8-bit jingles felt off, and the mix felt saturated. Both were checked with measurements (Python, soundfile) before changing anything.
- **Stings are now Steel jingles,** copied from the full Kenney Music Jingles pack into `Audio/Kenney/MusicJingles/Steel jingles/` (the 8-Bit and Hit folders are now unused; delete them in M9).
  - The 8-bit jingles measured about 5 kHz in brightness (square waves); the steel ones about 1 kHz.
  - Picks by length and measured melody direction:

| Moment | Jingle | Why |
|---|---|---|
| Level-up | STEEL10 | short, rising |
| Boss warning | STEEL05 | low, falling |
| Victory | STEEL02 | long, rising |
| Defeat | STEEL01 | long, falling |
| Main menu | STEEL12 | |

- **Fewer, quieter stings:** no sting at run start any more, and stings play at half the music volume (`stingVolume` 0.5 on GameAudio and MusicCue; `AudioService.PlaySting(clip, volumeScale)`).
- **A thinner effects mix:**
  - Each clip's loudest 100 ms was measured, and the volumes set so each sound lands near a target level: weapons and hits −27 to −30 dB, explosions −22 dB, big moments −12 to −18 dB.
  - Scatter's clips are about 10 dB louder than the Blaster's, so its volume went from 0.4 to 0.1.
  - The busiest sounds are limited harder: enemy hits and scrap at 2 voices and 0.08 s gaps (about 12 a second at most), explosions at 3 voices and 0.08 s gaps (the clips are 1.4 s long).
- **The audio mix is now re-applied by setup:** the SoundEffect volumes and limits and the stings are defined in `M6Setup` and written on every run of menu item 8. This is the one exception to "setup keeps what exists", so the mix lives in one readable place.

### Known issues
- No music loops: the Kenney packs have none, so jingles stand in (spec 7's fallback). `MusicCue.loop` is ready for a CC0 loop.
- Haptics are untested on a phone until M8.
- Unused audio (the 8-Bit and Hit jingle folders, unused SFX) and art are deleted in M9.

### Next: M7
`IAdService` and `MockAdService` (full-screen "AD (test)" panel, 3 s countdown), the Revive placement on the Dead screen (50 % HP plus a free vent shockwave, once per run) and Double Coins on the end screen, and `DebugAnalyticsService` logging the spec 4.12 events.


## M7: Rewarded ads (mock) and analytics

### What was built
- **`Ads/IAdService`** (`IsRewardedReady`, `ShowRewarded(Action<bool>)`), as spec 4.11 describes. Gameplay only sees this interface.
- **`Ads/MockAdService`**, the default everywhere until M8:
  - A full-screen "AD (test)" panel with a 3-second countdown, then success.
  - It lives on the persistent `[Services]` object and builds its own panel in code (canvas sort order 1000, blocks clicks). The services are created in code and must work from any scene, so the panel couldn't be a scene object; a placeholder doesn't need a prefab.
  - It runs on unscaled time (ads play on frozen screens), pauses all audio like a real ad, and clears the UI selection so Enter or gamepad South can't click a button underneath.
  - `Available` pretends no ad is loaded. Editor key **F3** in the Game scene toggles it, to test that the ad buttons hide.
- **`Ads/RewardedAd`**: the two placement ids (`revive`, `double_coins`) and the one `Show` method every placement uses, which logs `ad_rewarded {placement}` on success.
- **`Analytics/`** (a new folder next to `Ads/`):
  - `IAnalyticsService.LogEvent(name, params AnalyticsParam[])`, the event-plus-parameters shape most SDKs use.
  - `DebugAnalyticsService` writes `[Analytics] level_up {level: 3, pickedUpgradeId: thrusters}` to the Console.
  - `AnalyticsReporter` (on `[Services]`) turns GameEvents into analytics events, so gameplay code never calls analytics:

| Event | Comes from |
|---|---|
| `run_start` | new `GameEvents.OnRunStarted`, raised when the countdown ends |
| `level_up {level, pickedUpgradeId}` | new `GameEvents.OnUpgradePicked`, raised per card picked (`coins` / `heal` for the fallback cards) |
| `vent_used {heat}` | `OnVented` (includes the revive's free vent) |
| `overheat` | `OnOverheated` |
| `run_end {result, time, level, kills}` | `OnRunEnded` |
| `ad_rewarded {placement}` | `RewardedAd.Show` |

- **`Services`** now has `Ads` (IAdService) and `Analytics` (IAnalyticsService).
- **Revive** (once per run, on death):
  - `DeadState`: after the 0.5 s slow-motion beat, if the revive is unused and an ad is ready, the game freezes on the new **Dead screen** (`UI/DeadScreen`: "Revive? (watch ad)" or "Give up"). Otherwise it goes straight to Game Over: with no ad, there's nothing to offer.
  - On a watched ad, `GameFlow.Revive()`:
    - `PlayerHealth.Revive`: 50 % HP (`Health.Revive`), the ship back on, 2 s of invulnerability.
    - Goes back to the state the player died in. Dying during the boss warning returns to BossIntro, which now skips its setup on re-entry, so the boss still spawns.
    - `PlayerHeat.FreeVent()` → `HeatModel.ForceVent()`: a full-heat-size blast (radius 6, damage 60) whatever the heat. It ends an overheat and starts no cooldown.
  - If an ad fails, the Dead screen comes back if another ad is ready, otherwise Game Over.
- **Double Coins** (end screen):
  - "Double coins (ad)" shows when the run earned coins and an ad is ready.
  - A watched ad banks the run's coins a second time (`RunRecord.ApplyDoubleCoins`) and saves. The coin line then reads "+X (doubled)", and the button is gone.
  - The button hides on click so it can't start two ads.
- **Tests:**
  - `Health.Revive`: brings back the dead at a fraction of max; does nothing while alive.
  - `HeatModel.ForceVent`: full-size blast at low heat; ends an overheat with no cooldown.
  - `RunRecord.ApplyDoubleCoins`: coins banked again, no extra run counted.

### Files that matter
- **Ads:** `Scripts/Ads/` (IAdService, MockAdService, RewardedAd).
- **Analytics:** `Scripts/Analytics/` (IAnalyticsService, DebugAnalyticsService, AnalyticsReporter).
- **Flow:** `Core/GameFlow.cs` (revive, give up, double coins), `Core/GameStates.cs` (Dead offer, BossIntro re-entry), `Core/Services.cs`, `Core/GameEvents.cs`.
- **UI:** `UI/DeadScreen.cs`, `UI/RunEndScreen.cs`.
- **Setup:** `Editor/M7Setup.cs`.

### Manual Editor steps
1. Let Unity compile.
2. Run **Scrap Swarm → Setup → 9. Build M7 (rewarded ads and analytics)**. It:
   - adds the Dead panel and the Double coins button to `FlowScreens.prefab` (Retry and Menu move down a little);
   - wires `deadScreen` and `player` on Game Flow;
   - sets TMP's default font to Kenney Future, so the code-built ad panel uses the game font;
   - replaces "→" with ">" in the level-up card placeholders (the Kenney fonts have no arrow; TMP warned about it).

### Known issues
- `vent_used` also counts the revive's free vent; those runs also log `ad_rewarded {placement: revive}`.
- The mock always succeeds; a failed or skipped ad is handled in code but can only be tried with a real SDK (M8).

### Next: M8
Android build (IL2CPP, ARM64, landscape) with a real rewarded-ad SDK in test mode behind `ADS_REAL`, and a Profiler pass.


## M8: Android build, real test ads, Profiler pass

### What was built
- **`Editor/M8Setup.cs`**, menu **Scrap Swarm → Setup → 10. Build M8 (Android player settings, real ads)**:

| Setting | Value | Why |
|---|---|---|
| Scripting backend | IL2CPP | native code; Google Play requires 64-bit |
| Architecture | ARM64 only | spec; covers current phones |
| Target API | 36 (Android 16) | Google Play's requirement for new apps and updates from 31 Aug 2026 |
| Min API | kept at 26 (raised to 24 only if lower) | the ads plugin needs 24+ |
| Orientation | auto-rotate, landscape left and right only | spec |
| Output | APK, not App Bundle | to install on a test phone |
| Application ID | `com.scrapswarm.game`, only if it was Unity's `DefaultCompany` placeholder | change it to your own before publishing |
| `ADS_REAL` | added for Android only, if the Google Mobile Ads plugin is installed | the Web build never gets it |

  - `productName` is left alone on purpose: changing it moves `Application.persistentDataPath` on desktop, so the Editor would lose its save.
  - **Scrap Swarm → Ads → Use real ads / Use mock ads on Android** toggle `ADS_REAL` without re-running the setup.
- **`Ads/AdMobAdService.cs`** (compiled only with `ADS_REAL`):
  - Keeps one rewarded ad loaded: load after `MobileAds.Initialize`, show on request, destroy and load the next after it closes, retry a failed load after 15 s.
  - Uses Google's sample rewarded unit `ca-app-pub-3940256099942544/5224354917`, which only ever serves test ads. No real IDs anywhere.
  - The plugin raises callbacks on a background thread, so each one is queued and run in `Update` on the main thread (a lock around a reused list; no allocation when the queue is empty).
  - `IsRewardedReady` asks `CanShowAd()`, because a loaded ad can expire.
- **`Services`** picks `AdMobAdService` only with `ADS_REAL && UNITY_ANDROID && !UNITY_EDITOR`; the mock everywhere else, including Android builds without the define.
- **Profiler stress test** (Editor **F4**, or a **three-finger tap** in a development build; `Debug.isDebugBuild` turns it off in release builds, because Unity 6.6 deprecates the `DEVELOPMENT_BUILD` define):
  - `WaveDirector.StressTestEnemies` keeps 300 drones alive, spawning at most 25 a frame.
  - `PlayerHealth.Invulnerable` keeps the ship alive while measuring.

### Files that matter
`Scripts/Ads/AdMobAdService.cs`, `Scripts/Core/Services.cs`, `Scripts/Editor/M8Setup.cs`, `Scripts/Gameplay/Enemies/WaveDirector.cs` (stress test), `Scripts/Core/GameFlow.cs` (stress toggle).

### Manual Editor steps (in this order)
1. **Android modules:** Unity Hub → Installs → 6000.6.12f1 → ⚙ → Add modules → tick **Android Build Support** with **OpenJDK** and **Android SDK & NDK Tools** → Install.
2. **Google Mobile Ads plugin 11.7.0, from OpenUPM** (nothing to download by hand; the version is pinned in `Packages/manifest.json`):
   1. Edit → Project Settings → Package Manager → Scoped Registries → **+**. Name `OpenUPM`, URL `https://package.openupm.com`, Scope(s) `com.google` → **Save**.
   2. Window → Package Manager → **My Registries** → **Google Mobile Ads for Unity** → **Install**. It also installs Unity's **External Dependency Manager** package.
3. **Switch to Android:** File → Build Profiles → Android → **Switch Platform**.
4. **App ID:** Assets → Google Mobile Ads → Settings → **Android App ID** = `ca-app-pub-3940256099942544~3347511713` (Google's sample app ID). Without it the app closes at launch.
5. **Gradle templates** (the resolver writes the ad libraries into these): Edit → Project Settings → Player → Android tab → Publishing Settings → Build → tick **Custom Main Gradle Template** and **Custom Gradle Properties Template**.
6. **Run Scrap Swarm → Setup → 10. Build M8.** It sets `ADS_REAL`, which recompiles scripts.
7. **Resolve dependencies:** Assets → External Dependency Manager → Android Resolver → **Resolve**; if it fails, **Force Resolve**. Accept the prompts to enable auto-resolution and Jetifier. Check: `Assets/Plugins/Android/mainTemplate.gradle` now lists `com.google.android.gms:play-services-ads` between the `// Android Resolver Dependencies` lines.
8. **Build:** phone in Developer options with USB debugging on, plugged in. File → Build Profiles → Android → tick **Development Build** and **Autoconnect Profiler** → **Build And Run**.

### How to test on the phone
- **Ads:** die once. "Revive? (watch ad)" opens a real Google test ad (marked "Test Ad"); closing it revives you. Finish a run and use Double coins.
- **Profiler:** Window → Analysis → Profiler (it connects to the phone). In the game: Settings → Show FPS, start a run, three-finger tap for 300 drones. Check about 16.7 ms CPU per frame (60 fps) and 0 B in the GC Alloc column (Hierarchy view). Save a screenshot for the README.

### Known issues
- `AdMobAdService` compiles only once the plugin is installed and `ADS_REAL` is set. The first compile failed: the game's own `ScrapSwarm.Ads.RewardedAd` helper hid the plugin's `RewardedAd` class inside that namespace (CS0723). The service now uses an alias, `GoogleRewardedAd`.
- No consent (UMP/GDPR) form: Google's test ads don't need it; a published game in the EEA would.
- **First phone test (vivo V2059, Android 13), read with `adb logcat`:**
  - **No ads: the phone had no internet.** The SDK logged repeated `TimeoutException`s and then "Unable to obtain a JavascriptEngine" (error 0); `dumpsys connectivity` showed no active network (only the IMS calling link), and even 8.8.8.8 was unreachable. The game code was fine: with no ad loaded, the Dead screen is skipped by design. The phone's WebView (157) is current. It also uses Private DNS `adult-filter-dns.cleanbrowsing.org`; if ads still fail once online, test with Private DNS off.
  - **NullReferenceException in `PlayerHealth.TryTakeContactDamage`**, every ~0.3 s in a crowd. The release-style trace gave no line, and no stray or unspawned enemy exists in the scene, so the exact null wasn't pinned down. Most likely a contact reported for an enemy killed and pooled earlier in the same physics step. Fix: the method skips missing colliders, non-live enemies and enemies without data, and returns early while `Invulnerable`, so the stress test no longer runs 300 component lookups per physics step.
  - Setup 10 now sets IL2CPP stack traces to include file and line numbers, so the next phone exception shows exactly where it is.
  - `AdMobAdService` was compiled against the installed plugin with the Android defines: it builds cleanly. It now logs each step (`[Ads] ...`) and survives a failing callback.
- **Second phone test, online:** the Google test rewarded ad loads and shows; Revive works with it. The Profiler attached to the phone.
- Profiler numbers (fps with 300+ enemies, GC Alloc per frame) and a screenshot still go into the README in M9. Retake the screenshot on a build with the contact-damage fix, since the old one included the wasted lookups.
- `.utmp/` (Android native build cache, created by Build And Run) is now in `.gitignore`.

### Next: M9
WebGL build for itch.io (Gzip with Decompression Fallback, 1280x720 embed), README with Profiler results, GIF and 60-second video, and deleting unused art and audio.

---

## M9: Web build for itch.io, README

### What was built
- **`Editor/M9Setup.cs`**, two menu items:
  - **Scrap Swarm → Setup → 11. Build M9 (Web player settings).** It sets:
    - Gzip compression with **Decompression Fallback** on. itch.io doesn't send the `Content-Encoding` header Unity's loader expects; the fallback unzips in JavaScript instead.
    - A 1280×720 default canvas, Unity's Default page template (it has a fullscreen button) and data caching.
    - Exceptions: explicitly thrown only.

    It doesn't switch the platform; that's done in the Build Profiles window.
  - **Scrap Swarm → Setup → 12. Delete unused Kenney art and audio.**
    - Finds every file under `Art/Kenney` and `Audio/Kenney` that no enabled build scene or `Resources` asset depends on.
    - Lists them in the Console and asks before deleting.
    - Keeps the `License` files and removes folders left empty.
    - Setups 1–10 load some assets by path, so they may not re-run cleanly afterwards.
- **`Assets/Plugins/WebGL/AutoSyncSaves.jspre`** sets `Module.autoSyncPersistentDataPath = true`.
  - Unity 6.6's Web player keeps `persistentDataPath` in memory, backed by IndexedDB. Writing it through to IndexedDB on every write is opt-in; Unity's own `IdbFs.js` reads this flag in `preRun`.
  - Without it, `save.json` may not survive a page reload.
  - A `.jspre` works with the Default template, so there's no custom template to maintain.
- **`SaveSystem`**: the Delete-then-move fallback for `File.Replace` now also catches `IOException`, in case the browser file system reports the missing feature that way.
- **`README.md`** covers spec section 12. These are placeholders to fill in:
  - `ITCH_IO_LINK_HERE`
  - `Docs/gameplay.gif`
  - `VIDEO_LINK_HERE`
  - `Docs/profiler.png`
  - the fps and GC Alloc rows in the Performance table

### Files that matter
`Scripts/Editor/M9Setup.cs`, `Assets/Plugins/WebGL/AutoSyncSaves.jspre`, `Scripts/Save/SaveSystem.cs`, `README.md`.

### Manual Editor steps
1. Run **Window → General → Test Runner → EditMode → Run All** (SaveSystem changed).
2. Run **Setup 11**.
3. **File → Build Profiles → Platforms → Web → Switch Platform.** It reimports textures; this takes a while.
4. Turn **Development Build off**, so the stress test and debug keys are gone. Then click **Build** into `Builds/Web` (gitignored).
5. Test locally with **Build And Run**. Check that a save survives a page reload: buy something in the shop, reload, and the coins should still be spent.
6. **Upload to itch.io:**
   - Zip the *contents* of `Builds/Web`, so that `index.html` is at the top of the zip.
   - New project, Kind of project: **HTML**. Upload the zip and tick **This file will be played in the browser**.
   - Embed options: viewport **1280 × 720**, tick **Fullscreen button**, and tick **Mobile friendly** with landscape orientation.
7. **Delete unused assets:** run Setup 12, then play a full run in the Editor to check nothing is missing.
8. Fill in the README placeholders.

### Known issues
- **The Web build works locally.** The itch.io page is a filled-in **Draft**, not saved yet: title, tagline, HTML kind, 1280×720 embed, mobile landscape, fullscreen button, description, genre Shooter, 8 tags, Comments, no payments and the cover. Still to do there:
  - the AI disclosure (much of the code was written with an AI assistant)
  - the build zip and screenshots
  - the video link
- **Unused assets deleted.** Setup 12 removed 1,310 unused Kenney files (2,620 with their `.meta` files). 103 files remain.
  - Bug: it also deleted `SpaceShooterRemastered/license.txt`, because the check was case-sensitive and that pack names it in lowercase. The file was restored from git, and the check now ignores case.
- **itch.io check after publishing:**
  - The description was lost on the first save. It had been set in the editor's HTML view, which never synced to the saved field. It was restored through the editor's own commands, saved, and confirmed after a fresh reload.
  - Unity's Default template adds a footer bar (logo, title, fullscreen button), which made the page about 760 px tall in a 720 px frame, so the bar was cut in half.
- **Custom page template, `Assets/WebGLTemplates/ScrapSwarm/index.html`:**
  - It has no footer, the canvas fills the frame, and a small loading bar shows during the download.
  - Setup 11 now selects it (`PROJECT:ScrapSwarm`).
  - The canvas filling the frame also gives itch.io's own fullscreen button and phone browsers a full-size game.
  - Minimal wasn't used because its canvas stays a fixed size in fullscreen and it shows nothing while the 17 MB downloads.
- **The `Web` build profile asset overrides player settings.** It copied them when it was created, and its copy wins over the project settings, so Setup 11 alone doesn't change a build made from that profile. Fix it in the Build Profiles window: remove the profile's player settings override, or set its WebGL Template to ScrapSwarm. Unity 6.6 has no public API for this, so Setup 11 can't do it.
- **Cover image:** `Docs/itch-cover.png` (630×500) and `Docs/itch-cover@2x.png` (1260×1000), drawn with a Python/Pillow script from the game's own sprites. The script isn't in the repo.
- **Saves reset with each itch.io upload.** itch.io serves each upload from a new URL, and the browser keys IndexedDB by URL, so each new upload starts with a fresh save. Within one upload, saves persist.
- **No Sprite Atlas yet** (spec section 8). It's listed in the README under "What I'd do next".
- **Unity reports a known bug** where `autoSyncPersistentDataPath` throws "Cannot read properties of undefined (reading 'length')" at startup in some versions. If the Web build won't start, check the browser console and delete `AutoSyncSaves.jspre` to confirm.
