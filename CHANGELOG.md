# Changelog

> [<- Back to README](README.md)

## [2026-12]

### Fixed

- Car: the car no longer falls through the terrain or drives off the edge of the map. A car that still ends up under the terrain is put back on the surface.
- Hub: a game that finishes loading after another door was picked no longer replaces the hub.
- Hub: the Car and Escape Room no longer act inside the hub while their door is open. They load away from the hub, and the Escape Room starts its radio, hints and speech detection once the player walks in.
- Hub: pressing Interact while standing in a doorway enters the room instead of letting the player walk out of the hub.

### Changed

- Hub: a game starts loading when its door is selected, so entering the door no longer waits for it (about 3 s for the Rhythm Game). Godot's Vulkan renderer waits one frame per mesh when loading in the background.
- README: running the game or the editor with OpenGL when Vulkan fails.

## [2026-11]

### Added

- Car: **R** puts an overturned car back on its wheels.
- Godot 4.7.2 .NET port of the [Unity game hub](https://github.com/UFeel-dev/ufeel-unity-game-hub) 2.0.0, with the UFeel library of 2019a5a: the hub, Maze, Animals, Car, Rhythm Game and Escape Room, the UFeel screens, the pause menu and settings, and the sound bakers.
- `addons/ufeel`: the UFeel host as an addon. Exports copy the native library, its dependencies and models to `ufeel/` next to the executable.
- **Project > Tools**: Bake Common Sounds, Bake Hub Sounds, Bake Maze Sounds and Add Rhythm Song.
- `tools/export-linux.sh` exports the Linux build. Pushing to `release` publishes the version in `VERSION` as a GitHub release ([Versioning](VERSIONING.md)).
- Pull requests build the C# solution, export the game and run every scene headless (`tools/smoke-test.sh`).
- `UFeelAPI.SpeechToText.SetVocabulary`, `ClearVocabulary` and `SetClearDelay`.
- The camera panel outlines the detected face and shows the dominant emotion's probability.

### Changed

- Escape Room commands need full sentences again (an action and an object, e.g. "allume la lumière" or "active la lampe"). One table defines each command's alternatives, and the recognition, the speech vocabulary and the hints come from it.
- Car eye driving: the car pushes with full force at the gaze cruise speed, so it no longer stays stuck where friction held the reduced force back.
- Car eye driving: the car only turns when the player looks far left or far right, and goes straight around the middle of the screen.
- The carousel is built at runtime from `Hub/CarouselLayout.tres`, which replaces the Carousel Builder and its JSON layout.
- The Car terrain is generated at runtime from its heightmap, splat and detail maps, without a terrain addon.
- The rhythm beep and the Escape Room radio and wind are WAV files, so Godot normalizes them on import like Unity.
- Rhythm Game songs start on the next audio mix, since Godot has no scheduled playback. Charts come from the MP3 decoded by Godot, so they can differ slightly from Unity.
- The game pauses when its window loses focus.
- UFeel library update: camera frames are processed without copying them through C#, and an exception in a `SnapshotPublished` handler no longer stops the UFeel thread.
- UFeel 2.0: the Escape Room only recognizes its commands, which makes it more accurate. The addon ships only the French speech model and a library without debug info (116 MB instead of 417 MB).
