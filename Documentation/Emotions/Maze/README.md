# Maze

> [<- Scene Reference](../../GameHub/Scenes.md)

![Maze](../../Assets/maze.png)

## Role

Emotion-driven labyrinth experience.

## Gameplay

- The Maze opens on a level select. Only Level 1 is unlocked at first. Clearing a level unlocks and starts the next one. Clearing the last level unlocks **Unlimited**, an endless series of growing mazes.
- Each maze is randomly generated.
- Each door asks for an emotion. The closest door is outlined. Hold its emotion for about two seconds and the fog clears so you can walk through.
- Some doors close behind you or only open from one side.
- Special rooms: **Hint** (shows the way out), **Bonus** (reveals the map around), **Trap** (back to the start).
- The minimap (top left) fills in as you explore.
- Sound: an ambient pad (Music volume), footsteps, door and special room sounds (Effects volume).

| Key | Action |
| --- | --- |
| L (twice) | Back to the level select |
| Esc | Pause |

## Objective

Reach the exit of each level.

## Levels

Levels are resources in `Games/Emotions/Maze/Levels`:

- `MazeCatalog`: the levels in play order, the available emotions with their door colour (Happy, Surprised, Sad, Angry, Fearful, Disgusted by default) and the Unlimited settings. It is assigned to `MazeManager` in the Maze scene.
- `MazeLevelDefinition` (**New Resource > MazeLevelDefinition**): grid size, door emotions (among the catalog's), loop / closing / one-way door ratios, number of hint, trap and bonus rooms, and room shape weights.

Progress is stored in `user://settings.cfg`. It can be reset from the level select or with the **Reset saved progress** button of `MazeCatalog`.

The sounds are procedural and baked into `Games/Emotions/Maze/Audio`, referenced by the `MazeSounds` resource. After changing `MazeSynth`, regenerate them with **Project > Tools > Bake Maze Sounds**. The shared music, footsteps and charge sound come from `GameSynth` (**Project > Tools > Bake Common Sounds**).

## Main Script

`MazeManager`
