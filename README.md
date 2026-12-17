# Fire Rescue

A retro catch-and-bounce arcade game made in Unity 7. People leap from the windows of a burning
building. Your two firefighters hold a rescue net, and you move it between three spots on the
street. Each jumper bounces from the first spot to the second, then to the third, and then into
the ambulance.

All art and sound are made in code at start-up: a 320x180 pixel framebuffer, a 5x7 bitmap font,
and square-wave beeps. The one exception is Modern mode's 3D meshes, credited in
[THIRD_PARTY.md](THIRD_PARTY.md).

**Play it in your browser: https://mindattic.github.io/Retro.FireRescue/**

![Bouncing a jumper toward the ambulance](https://mindattic.github.io/Retro.FireRescue/shots/02-play.png)

## Play

| Key | Action |
| --- | --- |
| Left / Right, A / D (or click/tap the left or right half) | Move the net |
| 1 or Enter | Game A: one window, a gentler start |
| 2 | Game B: two windows, faster |
| 3 | Arcade: the same street with real gravity and a trampoline (hold a key, or the mouse, to walk the net) |
| 4 | Modern: Arcade's game with 3D people, pets and parrots |
| P / Esc | Pause (Q from the pause screen returns to the title) |
| M | Sound on/off |

- Every bounce is a point. A jumper who lands where the net isn't is a miss, and three misses end
  the game.
- At 200 and 500 points (then every 500 after), all your misses are cleared.
- The game gets faster and sends more jumpers as the score climbs. New jumpers are only let out
  when every landing can still be reached in time, so a gap of N zones always has at least N
  ticks to cross it.
- The best score for each mode is saved.

### Arcade

Arcade is the same street with real physics. People appear at any window, wave, then leap. You can
watch them fall under gravity, flip and tumble, and sink into the trampoline before it springs them
toward the ambulance. Shadows on the street show where they will come down. The cast varies: men,
women, larger men and women (they sink deeper and bounce lower), babies (light and floaty), dogs
(they land legs-up), cats (always on their feet), and now and then a parrot who just flies off.
The net walks rather than jumps between spots: hold Left/Right, or hold the mouse or a finger where
you want it. New jumpers are only let out when every predicted landing can still be reached at the
net's speed.

### Modern

Modern plays exactly like Arcade (the same simulation runs it), but the cast are animated 3D
meshes: Quaternius' city people, a Shiba Inu, a cat and a parrot. People wave from the windows, then
become ragdolls the moment they jump: their hips ride exactly where the simulation puts them (so
every landing is as fair as in Arcade) while their heads, arms and legs flop under gravity, swing
into the trampoline and spring back, and a missed jumper goes limp on the street. The dogs and cats
gallop. Babies are small with big heads,
and larger people are broader. The frame is three layers: the pixel backdrop, a transparent 3D
layer from an orthographic camera mapped pixel for pixel onto it, and the pixel HUD on top. The crew
are two 3D firefighters in tan coats and red helmets who walk the trampoline back and forth between
their hands (backwards for one of them), and the red-and-white trampoline sinks where it is hit and
springs back, with the crew bracing under heavy landings.

## Build

```powershell
.\run.ps1             # the MindAttic menu: 1 Release (build and deploy to R:\Apps\Retro.FireRescue), 2 Run, 3 Quit
.\run.ps1 -Redeploy -RunRelease   # build, deploy and play
./build.ps1            # a quick local build -> Build/Windows/FireRescue.exe
```

`run.bat` opens the same menu on a double-click.

`./build-webgl.ps1` makes the playable web version in `Build/WebGL`, uncompressed so GitHub Pages
can serve it. The GitHub Page lives on the `gh-pages` branch: its `index.html` and `shots/`, with
the contents of `Build/WebGL` copied into `game/`.

`Build/Windows/FireRescue.exe -shots <dir>` runs a scripted self-play. It saves screenshots of the
title, play, the 200-point milestone, a miss and game over, then the same for Arcade (with a
trampoline bounce and a parrot) and for Modern, then quits. The title's attract demo takes turns
with Arcade, Classic B and Modern.

## Layout

- `Assets/Scripts/GameSim.cs` holds the rules: the track, ticks, fair spawning, catches, misses
  and milestones.
- `Assets/Scripts/ArcadeSim.cs` holds Arcade's physics, cast and fair spawning by predicted landings;
  `Assets/Scripts/ArcadeView.cs` draws its cast, crew, trampoline, shadows and trails.
- `Assets/Scripts/ModernStage.cs` is Modern's 3D layer (camera, light, render texture), with one
  `Assets/Scripts/ModernActor.cs` per body: the posed, animated mesh. `Assets/Scripts/ModernModels.cs`
  is the list of meshes and clips, kept in `Assets/Resources/ModernModels.asset`.
- `Assets/Scripts/FireRescueGame.cs` holds the states, input, drawing, the attract demo and the
  self-test.
- `Assets/Scripts/Art.cs` draws the sprites, backdrop, flames, ambulance and crew in code.
- `Assets/Scripts/PixelCanvas.cs` is the framebuffer, sprite blitter and bitmap font.
- `Assets/Scripts/Buzzer.cs` is the one-voice square-wave sound.
- `Assets/Editor/BuildScript.cs` is the batch build entry point. It also creates the scene if it
  is missing. `Assets/Editor/ModernModelsBuilder.cs` fills `ModernModels.asset` from
  `Assets/ThirdParty`, whose import settings are in `Assets/Editor/ThirdPartyModelImporter.cs`.
