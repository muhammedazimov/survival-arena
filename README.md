# Survival Arena

A third-person survival game set in a medieval dungeon. Fight increasingly difficult waves of skeleton warriors, manage your health and try to beat your personal best.

**[Play in your browser on itch.io](https://muhammedazimov.itch.io/survival-arena)**

Version 0.1.0 | Unity 6.6 | C# | Single-player

## Screenshots

![Survival Arena gameplay](docs/screenshots/gameplay.jpg)

| Main menu | Game over |
| --- | --- |
| ![Main menu](docs/screenshots/main-menu.jpg) | ![Game over](docs/screenshots/game-over.jpg) |

## Gameplay

- Camera-relative movement, sprinting, jumping and directional melee combat.
- Skeleton enemies that navigate the arena, pursue the player and attack within range.
- Endless waves with increasing enemy health, damage and movement speed.
- Score tracking, wave completion bonuses and a locally saved high score.
- Animated characters, dungeon lighting, attack effects, damage numbers and camera feedback.
- Main menu, in-game HUD, pause, restart and game-over screens.

The first wave contains three enemies. Each subsequent wave adds two, with a limit of 30 living enemies at once. Each kill awards 100 points; completing wave n awards 250 × n points and restores up to 20 HP. Waves are separated by a five-second intermission.

## Controls

| Input | Action |
| --- | --- |
| W / A / S / D | Move, strafe and backpedal |
| Mouse | Aim and orbit the camera |
| Left Shift | Sprint |
| Space | Jump |
| Left mouse button | Melee attack toward camera heading |
| Escape | Pause / resume |

In the browser, click the game canvas to capture the pointer when prompted. A keyboard and mouse are recommended.

## Technical design

The project uses modular MonoBehaviour components grouped by responsibility. C# events connect health, damage, scoring and game-state changes without putting all gameplay logic into a single controller.

| System | Implementation |
| --- | --- |
| Player | `PlayerController`, `PlayerInputHandler`, `ThirdPersonCamera` |
| Combat | `Health`, `IDamageable`, `PlayerCombat`, `EnemyCombat` |
| Enemy AI | `EnemyController`, NavMeshAgent, baked navigation |
| Survival loop | `GameManager`, `GameState`, `WaveManager`, `EnemySpawner` |
| Progression | `ScoreManager`, PlayerPrefs |
| Presentation | Animation controllers, `CombatEffects`, `CombatDebugDisplay`, `MainMenuController` |

Melee attacks use a range and frontal angle check with line-of-sight validation, allowing multiple enemies to be hit in one swing. Movement and attack heading are independent, allowing the player to retreat while facing enemies. Combat feedback uses pooled effects and damage numbers. WebGL uses a JavaScript bridge for browser pointer capture and a screen-space impact effect to avoid excessive bloom.

## Technology

- Unity 6.6 (6000.6.12f1)
- C#
- Universal Render Pipeline (URP)
- Unity Input System
- AI Navigation / NavMesh
- Unity UI (uGUI)
- WebGL / JavaScript interop

## Project structure

```text
Assets/
  _Project/
    Animations/
    Art/
    Editor/
    Input/
    Materials/
    Prefabs/
    Scenes/
    Scripts/
      Combat/
      Core/
      Enemies/
      Player/
      Systems/
      UI/
  Plugins/WebGL/
  Settings/Build Profiles/
  ThirdParty/KayKit/
Packages/
ProjectSettings/
```

## Getting started

1. Install Unity Editor **6000.6.12f1** through Unity Hub.
2. Clone the repository:

   ```sh
   git clone https://github.com/muhammedazimov/survival-arena.git
   ```

3. Open the cloned folder in Unity Hub and allow package resolution and asset import to complete.
4. Open `Assets/_Project/Scenes/MainMenu.unity` and enter Play Mode.

The main menu, arena, prefabs and navigation data are included in the repository. The editor setup utilities under Tools > Survival Arena are intended for project setup and regeneration; they are not required to play the existing scenes.

## Building

Install the corresponding platform support modules through Unity Hub. In Unity, open **File > Build Profiles**, select the desired profile, switch platforms if needed, and build to a directory outside the repository.

| Profile | Target | Validation |
| --- | --- | --- |
| Web - Desktop - Release | Desktop browsers | Published on itch.io; manually tested |
| macOS | Apple silicon | Earlier native build played on M1; final revision not rebuilt |
| Windows | x86-64 | Build completed; native execution not verified |

The build scene order is MainMenu followed by Arena. The WebGL profile uses Brotli compression, DXT textures and disk-size optimization with LTO. Hosting must support the generated compressed files. Local Unity Cloud settings are not required for the project.

## Testing and performance

Manual testing covered movement, combat, wave progression, scoring, menu transitions, pause/resume, game over, restart and WebGL pointer capture. The published browser build passed the final itch.io acceptance checks.

Editor observations on a MacBook Air M1 (16 GB RAM) were approximately 170 FPS in the initial wave and 145 FPS in a stress run configured to spawn 30 enemies. These are point-in-time Editor measurements, not standalone or browser benchmarks. A sustained 30-enemy workload and long-session memory behavior have not been verified.

## Current limitations

- Audio and music are not implemented in version 0.1.0. An FMOD output warning was observed in the Editor and has not been resolved.
- Desktop keyboard and mouse controls only; mobile and controller support are outside the current scope.
- Windows runtime testing and final macOS build validation remain outstanding.
- Automated test coverage has not been verified.

Future improvements include audio, additional enemy types, directional movement animations and expanded combat mechanics.

## Credits and licensing

Game development: Mukhammad Azimov.

Character models, dungeon assets and animations: [Kay Lousberg (KayKit)](https://kaylousberg.itch.io/). The Adventurers, Character Animations, Skeletons and Dungeon packs used in the project are distributed under CC0. Their original license files are preserved under `Assets/ThirdParty/KayKit/`.

Built with Unity. Third-party assets and packages remain subject to their respective licenses. No separate open-source license for the project code is declared here.
