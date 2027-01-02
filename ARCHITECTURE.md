# Architecture

> [<- Back to README](README.md)

The hub is a lobby that loads nine games. The rules, menus and most screens are plain C# in `Shared`, used by both the Unity and Godot hubs. The drawing, the sounds and the scenes are on the Godot side. The camera, the microphone and the heart rate come from the UFeel addon.

```mermaid
graph TD
    Shared[Shared - rules, menus, screens] -->|interfaces| Engine[Godot side - scenes, drawing, sounds]
    Shared -->|HubServices.UFeel| API[UFeelAPI - main thread]
    Engine --> API
    API -->|latest snapshot| Session[UFeelSession - background thread]
    Session -->|C ABI| Native[ufeel native library]
    Native --> Devices[(Webcam, microphone, heart rate)]
```

## Folders

| Path | Content |
| --- | --- |
| `Hub` | The lobby scene, its doors and stairs, and the loading of the games. `Hub/CarouselLayout.tres` lists the doors |
| `Common` | The Godot side shared by the hub and the games: UI kit, input, settings, player, sounds |
| `Games/<Category>/<Game>` | One folder per game, with its scenes, scripts and assets |
| `Shared` | The code copied from the Unity hub |
| `ThirdParty` | Fonts and models of other authors, as distributed, and the license of Godot |
| `addons/gamehub_tools` | The entries of **Project > Tools**. Their code is in the `Editor` folder of each feature, behind `#if TOOLS` |
| `tools` | Export, smoke test and update of the shared code |

Everything compiles into one assembly, since Godot only finds node scripts in the main project. Each feature keeps its namespace, such as `GameHub.Hub` or `GameHub.Maze`, and games never reference each other.

## Shared code

`Shared` never names an engine type. It reaches the engine through these interfaces.

| Interface | Godot side | Provides |
| --- | --- | --- |
| `HubServices` | `GodotServices`, installed at startup | Preferences, clock, log, UFeel, sounds, keys, display, scene loading |
| `IHubUi` | `GodotHubUi`, one per canvas | Scrims, list screens, key bars, tabs, icons, cursor |
| `IUFeelViews` | `GodotUFeelViews` | Camera panel, toast and the drawing of both calibrations |
| `IUiLayer` | `GodotUiLayer` | Boxes, texts, icons, menu lists and drawn meshes in a space 1080 px high |
| `IUiCanvas` | `GodotUiMeshCanvas` | Drawing of the Survivor world |
| `IDoorMenuView`, `IDoorStage` | `DoorSelectionManager` | Room menu, carousel, doors and stairs |
| `IMenuListView` | `MenuList` | Rows under the pointer |
| `IMazeStage`, `IAnimalsStage`, `IEscapeStage`, `IHushStage` | `MazeManager`, `AnimalsManager`, `SpeechManager`, `HorrorHost` | Player and objects of the scene |
| `IRhythmHost` | `RhythmGameManager` | Song playback, metronome, lane keys, audio samples |
| `ISurvivorAudio`, `ISurvivorInput`, `ISurvivorUiBackend` | `Games/Mixed/Survivor/Scripts/Host` | Sounds and music, mouse, screen layers |

Never edit `Shared` here. Change it with its tests in the [Unity hub](https://github.com/UFeel-dev/ufeel-unity-game-hub), then run `tools/update-shared.sh <path to the Unity hub>`.

## UFeel

`addons/ufeel` is a submodule of [ufeel-godot](https://github.com/UFeel-dev/ufeel-godot). What a game can read is in its [API reference](addons/ufeel/API.md).

- The hub needs the exact ufeel version named in `UFeelVersion.Required` (`Common/Scripts/Platform/UFeelVersion.cs`). With another one, UFeel does not start and the startup check says why.
- Native calls run on the session thread only. Games read a snapshot and never wait.
- Calibrations and device changes are queued with `UFeelSession.ExecuteAsync`.
- A sensor runs only while something reads it. `CameraCapture` counts who needs the camera picture.

## From the hub to a game

1. The hub loads a game in the background as soon as its door is selected, and adds it when the player opens the door.
2. A game whose root has a child named `Root` is a room. It is placed 2 km away and seen through the doorway until the player walks in. Any other game replaces the hub at once.
3. Until the player is inside, `PlayerScene.Name` stays `GameHub`. A room waits for it to change before it starts, like Escape Room.
4. `GameFlow.ReturnToHub()` brings the lobby back and stops the speech detection.

`DoorWalk` finds the way into a room for a player who uses no keyboard, and `RoomWalk` moves the player along it. A room with a place to reach, such as the seat of the car, sets `RoomArrival.Target`.

`LobbyView` draws the lobby on the mesh that a room sets in `HubView.Screen`, like the finish door of Car.

A door shows "In progress" when it is marked so in `Hub/CarouselLayout.tres`, or when its scene does not exist.

## Add a game

1. Add the rules and the screens to the [Unity hub](https://github.com/UFeel-dev/ufeel-unity-game-hub), then copy them with `tools/update-shared.sh`.
2. Create `Games/<Category>/<Game>` with the scene and the scripts that need Godot.
3. Set the scene as the `TargetScene` of a door in `Hub/CarouselLayout.tres`.
4. Describe the game in `Documentation/<Category>/<Game>/README.md` and in the main [README](README.md).

## Time and menus

- `UiFocus` knows the open menus. Only the top one reads the input, and the ones below hide their list and key bar.
- The pause menu, the calibrations and every UFeel panel but the camera one stop the game time outside the hub.
- A game with its own menu sets `GameFlow.BackToMenu` during a round. The pause menu then offers **Menu** instead of **Lobby** and **Exit**.
- `GamePause.Hold()` keeps the pause menu closed while a game shows its own menu, as `StepsMenu` does.
- `MenuKeys.Back()` and `MenuKeys.Pause()` use up Escape for the frame. The pause menu runs last, so it opens only when nothing else used it.

`UFeelOverlay` runs the privacy screen, the startup check, the panels and the calibrations.

## Input

- Game keys go through `KeyBinds` and a `KeyAction`, never a fixed key. A binding is a position on the keyboard, and `KeyLayout` names it for the current layout.
- Menu keys (arrows, Enter, Esc) are fixed in `MenuKeys`.
- Gamepad buttons are fixed in `PadBindings`. `KeyBinds` and `MenuKeys` read them next to the keys.
- `KeyBinds.Label` and the key bars name the device used last. `KeyBinds.Version` changes when a label may have changed.
- `HandControl` and `EyeControl` drive every `MenuList`. A game that reads the hands itself calls `HandControl.Require`, then `Release`. A game that gives a fist or closed eyes another meaning calls `Reserve`.

## Settings and sound

- `GameSettings` applies the settings saved in `user://settings.cfg` by `UserPrefs`. A damaged file is kept as `settings.cfg.damaged` and the defaults come back.
- Every audio player uses the `Music` or `Effects` bus, set in the inspector or with `GameAudio.Route`. A player on another bus ignores their volumes.
- `GameSounds.Play(SoundCue)` plays the shared cues. `MenuList` plays the menu ones itself unless `PlaysSounds` is false.
- `SceneMusic` plays `Common/Audio/Music/<scene>.wav` when it exists. `FirstPersonController` plays the steps in `Common/Audio/Steps/<scene>`, or `Default`.
- The cues, music and steps are generated by the code in `Shared/Common/Synth` and saved by **Project > Tools > Bake Sounds**.

## Interface

The kit is in `Common/Scripts/UI/Kit`, and all UI is built in code.

| Class | Role |
| --- | --- |
| `UiTheme` | Text sizes, margins and colors |
| `UiKit` | Fonts, sprites, and factories for texts and images |
| `UiCanvas` | A canvas, with the order of the hub, games, pause menu and UFeel screens |
| `GodotUiLayer` | `IUiLayer`, for the shared screens |
| `MenuList`, `ListScreen`, `TabStrip` | Lists and tabs, for the keyboard, mouse, gamepad, eyes and hands |
| `KeyBar`, `KeyHint` | Clickable key hints at the bottom of the screen |
| `Scrim`, `Toast`, `TitleCard`, `Fader` | Dimmed background, short message, large title, fade |
| `GazeMarker` | Ring that shows the gaze |
| `WorldText` | Font and color of the texts in the 3D scene |

| Screen | Class |
| --- | --- |
| Room menu and hub key hints | `DoorMenu`, shown by `DoorSelectionManager` and `DoorPicker` |
| Pause menu, settings and controls | `PauseScreen`, `SettingsPanel` and `ControlsPanel`, run by `PauseMenu` |
| Privacy, startup check, F1 to F5 panels and calibrations | `UFeelOverlay`, run by `UFeelScreens` |
| Maze | `MazeLevelMenu`, `MazeHud` |
| Animals, Car, Escape Room | `AnimalsHud`, `CarHud`, `EscapeHud` |
| Fireflies, Semaphore | `FirefliesGame`, `SemaphoreGame` |
| Rhythm Game | `RhythmStage`, `RhythmHud` |
| Survivor | `SurvivorUi` |
| Hush | `HushHud`, `HushOptionsScreen`, `HushEndScreen` |
