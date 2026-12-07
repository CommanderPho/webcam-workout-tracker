Tony-hawk video-game style workout incentiviser/tracker. It watches your webcam and uses AI/ML CV algorithms to recognize your workout actions. It then assigns points for consistancy in a manner to how scoring worked in the old Tony Hawk skateboarding videogames, racking up points for combos, sustain, duration, etc.


# Usage
```ps1
uv run python main.py
```
This will open `http://localhost:8080/index.html` (**Lumos** — Browser 3D Workout Fog Defense) in your default browser.
The standalone rep counter remains available at `http://localhost:8080/bicep-tracker.html`.

# Browser 3D Game — Lumos
Pivoted from the Unity/Meta Quest 2 prototype (`EXTERNAL/meta-quest-workout-fog-game`) into a zero-build 3D WebGL browser game powered by **Three.js** + **TensorFlow.js MoveNet**:
- **Webcam & Demo Input**: Tracks bicep curls and shakeweight-style shakes via webcam MoveNet pose detection (Exercise Mode: Curl / Shakeweight / Both, PiP skeleton overlay, configurable thresholds) or `Space` in Demo Mode. Shake reps award fewer points than curls so rapid oscillations stay balanced in the combo economy.
- **Core Loop**: Each rep builds Tony-Hawk-style combo multipliers (`x1` → `x8`), expands your golden **Lumos** light radius, and pushes back the GLSL volumetric shadow fog.
- **Shadow Wraiths**: Emerge from the fog ring and dissolve when exposed to Lumos light; contact or fog encroachment drains HP while active combos regenerate HP.
- **Procedural Audio & History**: Synthesized Web Audio SFX + adaptive bass/tension drone, with workout sessions saved to `localStorage`.


# Initial Idea/Prompt
```
- Tony-hawk video-game style workout incentiviser. It watches your webcam and uses AI/ML CV algorithms to recognize your workout actions. It then assigns points for consistancy in a manner to how scoring worked in the old Tony Hawk skateboarding videogames, racking up points for combos, sustain, duration, etc.
	- Bicep Curl x 9 - 7200pts
	- Arm Extension x 2 - 520pts
- Incentivises the user to keep going when they stop
- Keeps track of total workout in a timestampped log
- Estimates calories burned?
```

# Game Idea
A VR-style game where you do reps/accrue points to ward off a dense fog (containing enemies) which encroaches on your surroundings and you as time progresses. The more points the more "lumos" you generate which pushes the fog back.

Could be implemented for the Meta Quest 2 VR headset in Unity.