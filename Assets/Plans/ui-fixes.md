# Project Overview
- Game Title: Tank Remake
- High-Level Concept: High-octane local/internet multiplayer tank battle game built with Unity 6, Netcode for GameObjects, and Unity Cloud Services.
- Players: Single player, local multiplayer, networking multiplayer, VS AI.
- Inspiration / Reference Games: Tanknarok, Combat, Wii Play Tanks.
- Tone / Art Direction: Stylized arcade action.
- Target Platform: Standalone (macOS, Windows).
- Screen Orientation / Resolution: Landscape.
- Render Pipeline: Built-in Render Pipeline.

# Game Mechanics
## Core Gameplay Loop
- Players join a lobby, share a room code, and wait for the host to start the game.
- Once the game starts, players spawn as distinct colored tanks.
- Players drive, aim, shoot projectiles, and eliminate opponent tanks in an arena.
- The last tank standing wins the round, followed by a countdown that returns players to the lobby.

## Controls and Input Methods
- Keyboard (WASD) and Mouse (Aim & Shoot) using the modern Unity Input System.
- Gamepad support for movement and twin-stick aiming/shooting.

# UI
## Menus and Panels
- **Connect Canvas**: Contains starting panels.
  - **ConnectPanel**: Contains buttons to "Create Game", input field for lobby code, "Join Game", and status text. (No longer contains the exit/leave button).
  - **LobbyPanel**: Appears after creating or joining a session, shows the room code, a "Start Match" button (visible only to host), and an "Exit Lobby" button.
- **Game HUD**: Heads-up display showing active player health and alive count. Includes a small corner **Leave Button** to disconnect and return to the main menu.
- **Game Over UI**: Displays "YOU WIN" or "YOU LOSE" with an automatic countdown to return to the starting menu.

# Key Asset & Context
- **Assets/Remake/Scenes/Level1.unity**: The main level scene containing the game managers, canvas elements, and gameplay arena.
- **Assets/Remake/Scripts/UI/ConnectUI.cs**: Manages start screen and lobby panel transitions.
- **Assets/Remake/Scripts/UI/GameHUD.cs**: Manages the in-match HUD and the corner leave button.
- **Assets/Remake/Scripts/Player/LocalPlayerSetup.cs**: Binds player health to HUD and deactivates ConnectUI on tank spawn.

# Implementation Steps

## Step 1: Remove pre-placed PlayerTank from scene
- **Description**: The `PlayerTank` GameObject currently pre-placed in `Level1.unity` is a duplicate/placeholder. When NGO starts (host or client), this pre-placed NetworkObject is automatically spawned immediately. This invokes `LocalPlayerSetup.OnNetworkSpawn()`, which instantly disables the `ConnectUI` canvas before the player can see the lobby room code. The player tank must ONLY be spawned dynamically by `GameManager` once the host clicks "Start Match".
- **Assigned role**: developer
- **Dependencies**: None
- **Parallelizable**: Yes

## Step 2: Move and Style the Leave Button
- **Description**: Remove the static `ExitButton` from `ConnectUI/ConnectPanel` (first canvas). Create/move a small `LeaveButton` into the corner of the `GameHUD` canvas.
- **Assigned role**: developer
- **Dependencies**: None
- **Parallelizable**: Yes

## Step 3: Update GameHUD Script to Control Content Visibility
- **Description**: Modify `Assets/Remake/Scripts/UI/GameHUD.cs` to group all of its in-game visual elements under a parent `hudContainer` GameObject. 
  - Add a serialized field `[SerializeField] private GameObject hudContainer;` to `GameHUD`.
  - In `Start()`, if `_boundHealth` is null, deactivate `hudContainer` so no HUD elements or corner leave buttons are visible in the lobby/starting screens.
  - In `Bind(TankHealth health)`, activate `hudContainer` so the HUD and corner leave button show up immediately as soon as the match starts and the player tank spawns.
  - Assign the new corner `LeaveButton` to `leaveButton` field in `GameHUD` in the inspector.
- **Assigned role**: developer
- **Dependencies**: Step 2
- **Parallelizable**: No

## Step 4: Wire Canvas Elements and Scene Configuration
- **Description**:
  - In `Level1.unity`, group the children of `GameHUD` (`HealthBarBg`, `AliveText`, and the new corner `LeaveButton`) under an empty child GameObject named `HUDContent` (or use `HUDContent` as the container).
  - Assign this container to the `hudContainer` field on `GameHUD` in the Inspector.
  - Drag the corner `LeaveButton` into the `leaveButton` slot on `GameHUD`.
  - Remove/Delete the redundant `ExitButton` from `ConnectPanel`.
- **Assigned role**: developer
- **Dependencies**: Step 1, Step 3
- **Parallelizable**: No

# Verification & Testing
1. **Lobby Transition Test**:
   - Run the game in the Unity Editor.
   - Click "Create Game".
   - Verify that the game does **NOT** spawn a tank or instantly start.
   - Verify that the `ConnectPanel` successfully hides and `LobbyPanel` shows up, displaying the room code (e.g. "Room code: ABCDE") and the "Start Match" / "Exit Lobby" buttons.
   - Verify that no in-game HUD or leave buttons are visible during the lobby phase.
2. **Gameplay Transition Test**:
   - In the lobby, click "Start Match" as host.
   - Verify that the player tank spawns.
   - Verify that `ConnectUI` is deactivated.
   - Verify that `GameHUD` elements (health bar, player count) and the small corner exit/leave button appear cleanly.
3. **Corner Leave Button Test**:
   - Click the small corner exit/leave button during a match.
   - Verify that the network session shuts down and the scene is reloaded, returning you to the main starting screen with `ConnectUI` fully active and clean.
