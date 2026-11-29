# Changelog

> [<- Back to README](README.md)

## [2026-11]

### Added

- Godot 4.7.2 .NET port of the [Unity game hub](https://github.com/UFeel-dev/ufeel-unity-game-hub) at 329fb35, with the UFeel library of 2019a5a: the hub, Maze, Animals, Car, Rhythm Game and Escape Room, the UFeel screens, the pause menu and settings, and the sound bakers.
- `addons/ufeel`: the UFeel host as an addon. Exports copy the native library, its dependencies and models to `ufeel/` next to the executable.
- **Project > Tools**: Bake Common Sounds, Bake Hub Sounds, Bake Maze Sounds and Add Rhythm Song.

### Changed

- The carousel is built at runtime from `Hub/CarouselLayout.tres`, which replaces the Carousel Builder and its JSON layout.
- The Car terrain is generated at runtime from its heightmap, splat and detail maps, without a terrain addon.
- Settings are split into Audio, Display, Controls and Calibration tabs (Tab or click). The microphone selector moved from the pause menu to Audio, and key bindings to Controls. Submenus, calibrations and the calibration reset have their own icons. New settings: field of view and invert mouse Y.
- Car eye driving: the car cruises toward where the player looks, the bottom of the screen brakes then reverses, and closing the eyes stops it. Gaze steering is smoothed.
- Door numbers in the room menu start at 1. The pause menu's Quit entry is now Exit.
- Emotion calibration, eye-tracking calibration and the microphone selector default to **F2**, **F3** and **F4**. The editor's run shortcuts (F5 to F10) also act on a game embedded in the editor, where F8 stops it.
- The rhythm beep, the Escape Room radio and wind and the hub door sounds are WAV files normalized on import, as Unity normalizes them.
- Rhythm Game songs start on the next audio mix, since Godot has no scheduled playback. Charts come from the MP3 decoded by Godot, so they can differ slightly from Unity.

### Removed

- Survivor and Horror Room, not ported. Their doors show "In progress".
