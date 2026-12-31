# Spinwake

First-person parkour against the clock. Five worlds over the clouds, twenty courses, and a wall of black shards behind you at the end of each world.

[**Download for Windows**](https://github.com/cxnieto/Spinwake/releases/latest): unzip it and open the game, there is nothing to install.

![Midnight](Docs/midnight.jpg)

It started as POV Parkour, a Wipeout-style course from my first game dev class. The colors have kept the same meaning since version 2: red is the way, cyan moves you, black hurts and gold is a secret.

## What is in it

- 20 courses in 5 worlds, each with checkpoints, splits, four medals and hidden rings
- Sprint, slide, wall runs, rails, hooks, fans, boost strips and pads
- Cups against five rivals, a No Falls run through every course and a new course every day
- A course editor with six slots; a course is a line of text, so you can copy it and send it to somebody
- Ghosts of your best run, gold and the wake medal
- 30 trophies, English and Spanish, keyboard and gamepad

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![Rooftops](Docs/rooftops.jpg) |
| ![Storm](Docs/storm.jpg) | ![Orbit](Docs/orbit.jpg) |


## Controls

| | Keyboard | Gamepad |
|---|---|---|
| Move | WASD | left stick |
| Look | mouse | right stick |
| Jump (hold to go higher) | Space | A |
| Slide | Ctrl or C | B |
| Hook | E or mouse button | RB or RT |
| Back to the checkpoint | R | Y |
| Restart | T | Select |
| Pause | Esc | Start |

Every key can be changed in Options.

## How it is made

Unity 6000.3.15f1 (URP). Open `Assets/Spinwake/Scenes/Game.unity` and press Play.

The courses are in the world scenes as prefabs, so you can move a piece in the editor and the game follows. Course names, times and light are ScriptableObjects in `Data/`. The movement runs in plain C# at 120 steps per second, apart from Unity, which lets the tests run a bot through every course and check that it can be finished and that no hidden ring is out of reach.
