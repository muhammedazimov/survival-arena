# Survival Arena

Survival Arena is a 3D survival arena game and portfolio project for the Darktheme Studios Game Developer/Producer Accelerator program. The arena, player movement, camera, enemy pursuit, and melee combat are playable. The wave and scoring systems are playable.

## Technology stack

- Unity 6.6 (6000.6.12f1) and C#
- Universal Render Pipeline (URP)
- Target platforms: macOS and WebGL

## Planned gameplay

- Third-person player movement and camera control
- Enemy AI using NavMesh
- Combat, damage, and health systems
- Enemy waves, score, and persistent high score
- Main menu, HUD, game over, and restart flow
- Low-poly 3D visuals

## Development status

Phases 2 through 4 are implemented and Play Mode tested. Phase 5 adds waves, progressive enemy difficulty, scoring, a persistent high score, and game states. The survival loop and improved combat HUD have been manually tested. The interactive pause, resume, restart and Game Over controls have passed local Play Mode tests. Main menu integration is implemented and awaits local validation. The existing Unity template assets and sample scene remain in place.

## Project setup

1. Install Unity Editor **6000.6.12f1** through Unity Hub, with macOS and WebGL build support as needed.
2. Clone the repository and open its root folder as a Unity project in Unity Hub.
3. Let Unity import assets and resolve the packages in `Packages/manifest.json`.
4. In Unity, choose **Tools > Survival Arena > Build Prototype Arena** to generate `Assets/_Project/Scenes/Arena.unity` if it does not exist yet.
5. Open `Arena.unity` and enter Play Mode to try the movement and camera prototype.
6. In Unity, choose **Tools > Survival Arena > Setup Enemy Navigation** to create a baked NavMesh, the reusable Grunt prefab, and three test enemies in the existing Arena scene. Run this in Edit Mode; the command reuses existing assets and preserves the scene's player and camera setup.
7. In Edit Mode, choose **Tools > Survival Arena > Setup Combat System** to update the player, Grunt prefab, and existing test Grunts. Save the scene, then enter Play Mode to test left-click melee attacks and enemy attacks. Escape toggles pause and resume; the click that recaptures the cursor does not attack.
8. In Edit Mode, choose **Tools > Survival Arena > Setup Wave and Score Systems**. The command adds a Systems hierarchy and eight spawn points, removes the three known temporary test Grunts after validating their references, and adds Arena to the build scene list. It preserves the baked NavMesh and reusable Grunt prefab. Open Arena and enter Play Mode to test the survival loop.

9. In Edit Mode, choose **Tools > Survival Arena > Setup Main Menu** to generate the MainMenu scene and register MainMenu and Arena in that order. Open MainMenu and enter Play Mode. The setup is safe to rerun and does not rebuild Arena.

## Enemy prototype

`EnemyController` pursues an explicitly assigned player target with a `NavMeshAgent`. The setup command configures an Arena `NavMeshSurface` from ground, walls, and obstacles, marks obstacle and wall tops nonwalkable, and saves baked navigation data.

## Combat prototype

`Health` owns current health and publishes health-change and death events. Player melee attacks can damage multiple Grunts in a frontal arc; Grunts pause navigation to attack a nearby visible player. Damage flashes and a brief filled melee wedge clarify hits and attack direction. Death handlers stop movement and attacks. The combat setup command assigns a dedicated Enemy layer while retaining Default for arena geometry and the existing player/camera layers. The final HUD and game-over flow are planned for later phases.

## Survival loop and scoring

The first wave spawns three Grunts. Each later wave adds two enemies, with at most 30 alive at once. Kills award 100 points; completing wave *n* awards an additional `250 × n` points and heals the living player by 20 HP, up to maximum health. A five-second intermission separates waves. Enemy health starts at 50 and rises by 5 per wave; damage starts at 10 and rises by 1; speed starts at 3.5 m/s and rises by 0.1 m/s per wave, capped at 6 m/s. The best score is saved locally with PlayerPrefs when a run ends. A temporary screen-space HUD shows a large player health bar, wave, enemy counts, state, countdown, and scores. The Arena now has interactive Pause and Game Over panels. Restarting from either panel saves any earned high score and starts a new run. Returning to the main menu also saves any earned high score. The main menu includes Play, How to Play, saved high score, and Quit on non-WebGL platforms. Main menu scene generation and transitions require local Play Mode validation; final HUD layout remains planned.

## Known issues

- A Unity FMOD audio output error was observed during Play Mode. Its cause, impact, and resolution have not been confirmed. Audio settings have not been changed.
