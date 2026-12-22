# Spinwake

First-person time trial over a white course floating above the clouds. Hop the pads, get past the sweeper arms, ride the sliding platforms, dodge the swinging hammers, launch off the bounce pad and cross the spinning discs to the finish.

![The beam over the sweepers](Docs/beam.jpg)

It started as POV Parkour, a Wipeout-style course from my first game dev class. v2 rebuilt it with clean white geometry where color tells you what things do: red is the main line, cyan moves or launches you, black hurts, gold is a shortcut.

There are three hidden routes, each marked with a gold ring: a beam over the sweepers, a wall run next to the sliders and an outer rail past the hammers. Every checkpoint shows your split against your best run.

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![The hammers](Docs/hammers.jpg) |
| ![The wall run](Docs/wall-run.jpg) | ![The outer rail](Docs/rail.jpg) |

## Controls

- WASD or left stick: move
- Mouse or right stick: look
- Space or gamepad A: jump (hold for height, press on a wall run to kick off)
- Shift or left stick click: sprint
- R or gamepad Y: back to the last checkpoint
- Esc or Start: pause

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Spinwake/Scenes/Course.unity` and press Play.
`Spinwake > Build Scene` rebuilds the course from the models in `Assets/Spinwake/Models`, `Spinwake > Build Windows` makes a build and `Spinwake > Clear Records` wipes the saved times. The tests cover the clock, split deltas, records, medals and route counting.
