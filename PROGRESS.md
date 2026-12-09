# Scrap Swarm: Progress

The build spec is in `CLAUDE.md`. Milestones are built in order; each ends with an Editor test by the developer and one commit.

| Milestone | Status |
|---|---|
| M0 Project setup | Done (committed) |
| M1 Player, Blaster, Drones | Not started |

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

### Next: M1
Player movement (keyboard, gamepad, on-screen stick), arena bounds, Cinemachine follow camera, Blaster auto-fire with pooled bullets, pooled Drone spawning, health and damage, `EnemyRegistry`.
