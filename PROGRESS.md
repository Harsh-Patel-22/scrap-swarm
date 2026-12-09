# Scrap Swarm: Progress

The build spec is in `CLAUDE.md`. Milestones are built in order; each ends with an Editor test by the developer and one commit.

| Milestone | Status |
|---|---|
| M0 Project setup | Done (committed) |
| M1 Player, Blaster, Drones | Done (committed) |
| M2 Scrap, XP, level-up cards | Not started |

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

### Next: M2
Scrap drops and magnet, `XpModel`, level-up pause screen, `UpgradeRoller`, 4 passives and the Scatter weapon, plus tests for `XpModel` and `UpgradeRoller`.
