# Lumos — VR Workout Fog Defense Game

A Meta Quest 2 VR fitness game where your dumbbell curl reps generate magical light ("Lumos") that pushes back an encroaching fog filled with shadow enemies.

## Game Concept

- **Exercise** dumbbell curls using body tracking to accrue points
- **Generate Lumos light** that pushes back the dark fog surrounding your arena
- **Survive** as the fog constantly encroaches — more reps = more light = more time
- **Enemies** emerge from the fog and damage you on contact
- **Endless survival** — difficulty ramps progressively with time

## Technical Stack

- **Engine:** Unity 6000.3.11f1 (Unity 6 LTS)
- **Platform:** Meta Quest 2 (Android/OpenXR)
- **SDK:** Meta XR Core SDK v201 + Interaction SDK + Movement SDK
- **Rendering:** URP 17.3.0, Vulkan
- **Input:** OVRBody (body tracking) with controller fallback

## Project Structure

```
Assets/
├── Scripts/
│   ├── Core/           # GameManager, ScoreManager, LumosManager, DifficultyManager
│   ├── Exercise/       # DumbbellCurlDetector with body tracking
│   ├── Fog/            # FogController, FogWall (cylindrical fog ring)
│   ├── Enemies/        # EnemySpawner, ShadowWraith, EnemyPool
│   ├── Player/         # PlayerHealth, LumosAura, PlayerHUD (wrist-mounted)
│   ├── VFX/            # LumosBlastVFX, ComboStreakVFX
│   ├── Audio/          # AudioManager (procedural SFX), MusicController
│   ├── UI/             # MainMenuUI, GameOverUI, PauseMenuUI
│   └── Environment/    # ArenaBuilder (procedural dark arena)
├── Shaders/            # FogVolumetric, EnemyDissolve, LumosGlow (all URP)
└── Scenes/
    ├── MainMenu.unity
    └── GameArena.unity
```

## How to Build

1. Open `PhoQuest2026` in Unity 6000.3.11f1
2. Switch platform to **Android** (File → Build Settings)
3. Open `Assets/Scenes/GameArena.unity`
4. Ensure scenes are in Build Settings (MainMenu first, GameArena second)
5. Build & Run to Quest 2

## Game Architecture

The game uses a **runtime bootstrapper** pattern — the `GameSceneBootstrapper` component
on a single GameObject procedurally creates the entire scene hierarchy at runtime.
No prefabs or imported 3D models are needed. All geometry (arena, enemies, UI) is
generated procedurally in code.

### Core Loop
```
Exercise Reps → ScoreManager → LumosManager → FogController → EnemySpawner
     ↑                                              ↓
     └──── DifficultyManager (time-based scaling) ──┘
```

### Exercise Detection
The `DumbbellCurlDetector` uses OVRBody skeleton tracking to measure the angle
between upper arm and forearm, detecting full curl-up → curl-down cycles.
Falls back to controller position tracking if body tracking is unavailable.
