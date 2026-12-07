# Survival Arena

Survival Arena is a 3D survival arena game and portfolio project for the Darktheme Studios Game Developer/Producer Accelerator program. A player movement and camera prototype is in development; the remaining gameplay systems are planned.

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

Phase 2: player movement, camera, and gameplay input are implemented. Run the Editor arena builder to generate the playable graybox scene. The existing Unity template assets and sample scene remain in place.

## Project setup

1. Install Unity Editor **6000.6.12f1** through Unity Hub, with macOS and WebGL build support as needed.
2. Clone the repository and open its root folder as a Unity project in Unity Hub.
3. Let Unity import assets and resolve the packages in `Packages/manifest.json`.
4. In Unity, choose **Tools > Survival Arena > Build Prototype Arena** to generate `Assets/_Project/Scenes/Arena.unity` if it does not exist yet.
5. Open `Arena.unity` and enter Play Mode to try the movement and camera prototype.

## Known issues

- A Unity FMOD audio output error was observed during Play Mode. Its cause, impact, and resolution have not been confirmed. Audio settings have not been changed.
