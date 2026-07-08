# Project Overview
- Game Title: Tank Arena
- High-Level Concept: A fast-paced, local and online multiplayer tank arena battle game. Players host or join lobbies via Unity Services, select colors, and fight in a stylized, hazard-filled battleground with dynamic camera work and custom visual FX.
- Players: Single-player (VS AI or practice) or online multiplayer (host + clients)
- Inspiration / Reference Games: Tanknarok, Retro arcade tank games
- Tone / Art Direction: Bright, colorful, stylized low-poly art with custom shaders, neon lasers, and dynamic particle effects.
- Target Platform: Android (with mobile touch joysticks/buttons)
- Screen Orientation / Resolution: Landscape (1920x1080)
- Render Pipeline: Built-in Render Pipeline (using custom shaders)

# Game Mechanics
## Core Gameplay Loop
Players open the game, sign in anonymously using Unity Authentication, and can either create a game session (becoming the host) or join one using a short room code (client). While in the lobby, players can see room details. Once the host starts the match, players spawn at designated locations on a stylized map. Tanks move around the arena to dodge obstacles and fire projectiles at each other. Getting hit reduces health, and the last surviving player is declared the winner.

## Controls and Input Methods
Dual control systems:
1. **On-Screen Mobile HUD Controls:** Left virtual joystick for movement, right virtual joystick for tank aim, and virtual button to fire bullets.
2. **Keyboard & Mouse Controls (New Input System):** WASD or arrow keys for tank movement, mouse pointer/cursor for tank aiming, and left-click or Spacebar to fire.

# UI
- **Connect Canvas (Screen Space - Overlay):**
  - **Connect Panel:** Input field for room code, buttons for "Create Game" (host) and "Join Game" (client), and connection status text.
  - **Lobby Panel:** Displays room join code, list of active players, an exit button to leave the lobby, and a "Start Game" button (visible only to the host).
- **Game HUD Canvas (Screen Space - Overlay):**
  - Displays remaining tank count, player color, and real-time health bar linked to the local player's tank.
  - On-screen touch joysticks and fire buttons for mobile play.
- **Game Over Canvas (Screen Space - Overlay):**
  - Displays round results (WIN/LOSE overlay) and provides host options to restart or return to the main menu.

# Key Asset & Context
The project contains several folders that have become cluttered and redundant (e.g., duplicate `Models` and `Prefabs` folders under both root and `Project/` folders, recovery files, and unused assets). Below is the categorization of all project files and assets that will be reorganized or cleaned up.

### Assets to Move and Organize:
1. **Scripts (Move from `Assets/Project/Scripts/...` and `Assets/Scripts/Utility/...` to `Assets/Scripts/...`):**
   - **Combat:** `Bullet.cs`, `LavaDamage.cs` -> `Assets/Scripts/Combat/`
   - **Data:** `TankPalette.cs` -> `Assets/Scripts/Data/`
   - **Game:** `CameraFollow.cs`, `GameManager.cs` -> `Assets/Scripts/Game/`
   - **Networking:** `RelayConnection.cs` -> `Assets/Scripts/Networking/`
   - **Player:** `LocalPlayerSetup.cs`, `TankAiming.cs`, `TankColor.cs`, `TankDamageEffects.cs`, `TankDust.cs`, `TankHealth.cs`, `TankInput.cs`, `TankMovement.cs`, `TankShooter.cs` -> `Assets/Scripts/Player/`
   - **UI:** `ConnectUI.cs`, `GameHUD.cs`, `GameOverUI.cs`, `VirtualButton.cs`, `VirtualJoystick.cs` -> `Assets/Scripts/UI/`
   - **Utility:** `ColorChanger.cs`, `RotateForever.cs` -> `Assets/Scripts/Utility/`

2. **Prefabs (Move from `Assets/Project/Prefabs/...` and `Assets/Project/FX/...` to `Assets/Prefabs/...`):**
   - **Player & Core Combat:** `Bullet.prefab`, `PlayerTank.prefab` -> `Assets/Prefabs/Player/`
   - **Visual Effects:** `pfx_DrivingDust Normal.prefab`, `pfx_exp_Medium.prefab`, `pfx_exp_TankExplosion.prefab`, `pfx_mzf_Default.prefab` -> `Assets/Prefabs/FX/`
   - **Level Objects:** Keep `LaserTurret.prefab`, `LaserTurretBeam.prefab`, `PowerupSpawner.prefab`, `PrickleGrass.prefab`, `ThornPlant.prefab` -> `Assets/Prefabs/LevelObjects/`

3. **Models (Move from `Assets/Project/Models/...` to `Assets/Models/...`):**
   - **Player Model:** `player_tank.fbx` -> `Assets/Models/Player/`
   - **Combat Model:** `projectiles.fbx` -> `Assets/Models/Combat/`
   - **Level Models:** Move `laser_arenaplatform_combined.fbx`, `generic_rockpebbles.fbx`, `laser_blockers.fbx`, `laser_foliage.fbx`, `laserturrets.fbx` -> `Assets/Models/Level/`
   - **Utility Models:** Keep `cones.fbx`, `muzzleflash01.fbx`, `sphere.fbx` -> `Assets/Models/Util/`
   - **Weapons & Icons:** Keep `smoke.fbx`, `powerup_icons.fbx` -> `Assets/Models/Weapons/`

4. **Data & Config Assets:**
   - **Scriptable Objects:** Move `TankPalette.asset` -> `Assets/Data/`
   - **Network Config:** Move `DefaultNetworkPrefabs.asset` -> `Assets/Data/`
   - **Input Asset:** Move `TankControls.inputactions` -> `Assets/Input/`

5. **Scenes:**
   - Move active playable scene `Level1.unity` -> `Assets/Scenes/`

6. **Textures & Art:**
   - Move root texture `vecteezy_grunge-paintbrush-ink-stroke-brush_22070577.png` -> `Assets/Textures/`

7. **Documentation:**
   - Move `Architecture_Documentation.md`, `MOBILE_CONTROLLER_GUIDE.md`, `MULTIPLAYER_GUIDE.md` -> `Assets/Documentation/`

### Unnecessary Files & Folders to Delete:
- **Recovery scenes:** `Assets/_Recovery/` folder (contains duplicate/crash recovery scenes `0 (1).unity`, `0 (2).unity`, `0.unity`)
- **Unused/Outdated scene:** `Assets/Project/Scenes/GameLevel.unity`
- **Unused Materials (no references):**
  - `Assets/Project/New Material.mat`
  - `Assets/Materials/New Material.mat`
  - `Assets/Materials/Treads.mat`
  - `Assets/Materials/GroundMat.mat` (referenced only in outdated scene `GameLevel.unity`)
- **Unused Audio:** `Assets/Music/mixkit-small-hit-in-a-game-2072.wav` (no code or prefab references)
- **Temporary system files:** `.DS_Store` files in all subfolders, and `Assets/UserChoices.choices`
- **Legacy folders:** Empty parent folders after migration (e.g., `Assets/Project/` folder and `Assets/Music/` folder)

---

# Implementation Steps

We will use a specialized, single-run C# clean-up script in the editor to execute these moves programmatically using Unity's `AssetDatabase` API. This guarantees that **GUIDs and meta-file references remain perfectly intact**, preventing broken prefab connections, missing script errors, or broken scene dependencies!

### Step 1: Initialize New Folder Structure
- **Description:** Create the necessary destination folders if they do not exist:
  - `Assets/Scripts/Combat`, `Assets/Scripts/Data`, `Assets/Scripts/Game`, `Assets/Scripts/Networking`, `Assets/Scripts/Player`, `Assets/Scripts/UI`, `Assets/Scripts/Utility`
  - `Assets/Prefabs/Player`, `Assets/Prefabs/FX`
  - `Assets/Models/Player`, `Assets/Models/Combat`, `Assets/Models/Level`
  - `Assets/Data`, `Assets/Input`, `Assets/Scenes`, `Assets/Textures`, `Assets/Documentation`
- **Assigned role:** developer
- **Dependencies:** None
- **Parallelizable:** No

### Step 2: Migrate Files via AssetDatabase
- **Description:** Move all scripts, prefabs, models, materials, input assets, and scenes to their respective new locations using `AssetDatabase.MoveAsset`.
- **Assigned role:** developer
- **Dependencies:** Step 1
- **Parallelizable:** No

### Step 3: Delete Unnecessary Assets
- **Description:** Delete unused materials, unused sound clip, recovery scenes, and empty legacy folders using `AssetDatabase.DeleteAsset`.
- **Assigned role:** developer
- **Dependencies:** Step 2
- **Parallelizable:** No

### Step 4: Validate and Clean-up Empty Folders
- **Description:** Run a pass to delete empty directories and force an asset database refresh to update the editor.
- **Assigned role:** developer
- **Dependencies:** Step 3
- **Parallelizable:** No

---

# Verification & Testing

### Verification Checklist:
1. **Scene Verification:**
   - Open `Assets/Scenes/Level1.unity`.
   - Verify there are no red "Missing Script" warnings on any GameObjects in the scene (especially UI Canvases and managers).
2. **Prefab Reference Check:**
   - Inspect `Assets/Prefabs/Player/PlayerTank.prefab` and `Assets/Prefabs/Player/Bullet.prefab`.
   - Verify all model meshes (like `player_tank`), custom materials, visual FX particle systems, and scripts are correctly bound and not missing.
3. **Script Compilation:**
   - Clear the Unity console and trigger a recompilation.
   - Verify there are no compiler errors or script warnings resulting from namespace or path updates.
4. **Network Configuration Check:**
   - Inspect the `NetworkManager` in the scene.
   - Verify its prefabs list is still populated and correctly points to the moved `PlayerTank.prefab` and `Bullet.prefab` via the `DefaultNetworkPrefabs.asset` scriptable object.
5. **Gameplay Playtest:**
   - Hit **Play** in the Unity Editor.
   - Click "Create Game". Verify the connection waiting state works, the Lobby Panel displays correctly, and clicking "Start Game" spawns the player tank and loads the HUD without error.
