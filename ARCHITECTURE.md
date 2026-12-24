# Architecture

> [<- Back to README](README.md)

The UFeel Godot Game Hub is a Godot 4.7.2 .NET project demonstrating the **UFeel** native library (emotions, eye tracking, hand tracking, body tracking, speech to text, heart rate).

```mermaid
graph TD
    Game[Game scripts] -->|facades, rules| API[UFeelAPI autoload - main thread]
    API -->|Latest snapshot| Session
    Screens[UFeelScreens - F1, F2, F3, F4] -->|calibrations, microphones, camera frames| API
    subgraph Core["Runtime/Core - UFeel.Core (engine-agnostic C# adapter)"]
        Session[UFeelSession - background thread] --> Processor[UFeelProcessor]
    end
    Processor -->|C ABI| Native[libufeel_wrapper.so + dependencies/]
    Native --> Devices[(Webcam, microphone, heart-rate source)]
```

## Addon (`addons/ufeel`)

Git submodule of the [ufeel-godot](https://github.com/UFeel-dev/ufeel-godot) repository. Change the addon there. The hub requires the ufeel version in `UFeelVersion.Required` (`Common/Scripts/Platform/UFeelVersion.cs`, an autoload listed before `UFeelAPI`): UFeel does not start with an addon pinned to another version, and the startup check shows why.

| Path | Role |
| --- | --- |
| `Runtime/Core/` | C# adapter synced from the ufeel package (`tools/update-ufeel.sh` in the addon). Do not edit here, change it in the ufeel repo. |
| `Runtime/UFeelAPI.cs` | Autoload. Starts the session, loads the eye-tracking and emotion calibration profiles, evaluates rules in `_Process`, disposes on exit. |
| `Runtime/UFeelPackagePaths.cs` | Native folder: `native/linux-x86_64` or `native/windows-x86_64` in the editor, `ufeel/` next to the executable in exports. |
| `Runtime/Facades/` | `UFeelAPI.Emotion`, `.EyeTracking`, `.SpeechToText`, `.HeartRate` and `.CameraFeed` read the per-frame snapshot and keep the read features running. |
| `Runtime/CameraFeed/` | Copies the webcam frames into an `ImageTexture` for `UFeelAPI.CameraFeed` while capturing. |
| `native/linux-x86_64/`, `native/windows-x86_64/` | Native library (with `dependencies/` found through RUNPATH on Linux, the DLLs it loads next to it on Windows), `models/` and the licenses, hidden from the editor by `.gdignore`. |
| `UFeelPlugin.cs`, `UFeelExportPlugin.cs` | Editor plugin. Registers the autoload, checks that `UFEEL_VERSION` matches the C# adapter, and copies the native folder next to Linux and Windows exports. |

## Threading

- Native calls run only on the session thread.
- Game code reads immutable snapshots and never blocks.
- Commands (calibrations, speech toggle, microphone selection) are queued through `UFeelSession.ExecuteAsync`.

## Project layout

| Path | Role |
| --- | --- |
| `Hub/` | `GameHub` scene, the first-person lobby with the door carousel, room menu (mouse, keys, door number or eyes) and loading of the games. `Hub/CarouselLayout.tres` lists the doors. |
| `Common/` | Code shared by the hub and the games: UI kit, pause menu, settings, UFeel screens, keyboard-layout-aware input, gaze direction, first-person player (`Common/Player/Player.tscn`), return to the hub, heart rate tempo, groups and scene names. `Common/Audio` holds the cues, music and footsteps. |
| `Games/<Category>/<Game>/` | One folder per game (`Scenes`, `Scripts`, and the game's own `Prefabs`, `Materials`, `Audio`, `Shaders`, `Levels` or `Songs`). |
| `Shared/` | Engine-free code copied from the [Unity game hub](https://github.com/UFeel-dev/ufeel-unity-game-hub) by `tools/update-shared.sh` (see [Shared code](#shared-code)): the pause menu, settings, key bindings and UFeel screens logic, `GameSettings`, scene flow, the hub door menu, carousel and stairs, menu keys, menu lists, gaze menus, UI layer widgets, painted icons, sound synths, speech matching, session recordings and the rules of every game. The engine side of each game only draws, plays sounds and reads the scene. Do not edit it here, change it and its tests in the Unity hub. |
| `ThirdParty/` | Imported packs and models as distributed, with one `.tscn` per original prefab. |
| `addons/gamehub_tools/` | **Project > Tools** menu entries. Their code lives in each feature's `Editor/` folder, behind `#if TOOLS`. |

## Code

Everything compiles into one assembly, since Godot loads node scripts from the main project only. Each feature keeps its namespace: `GameHub.Common`, `GameHub.Hub` and `GameHub.<Game>`. Games never reference each other.

## Shared code

`Shared/` has no engine reference. It reaches the engine through these seams:

| Seam | Godot side | Provides |
| --- | --- | --- |
| `HubServices` | `GodotServices`, installed at startup | Preferences, clock and time scale, log, `UFeelAPI` (`IUFeel`), sounds and volumes, keys and bindings, display, scene flow |
| `IHubUi` | `GodotHubUi`, one per canvas | Scrims, list screens, key bars, tabs, icons, bold text, cursor |
| `IUFeelViews` | `GodotUFeelViews` | Camera panel, toast and the drawing of both calibrations |
| `IUiLayer` | `GodotUiLayer` | Boxes, texts, icons, menu lists and gaze markers placed in a 1080 px high space. `UiTable`, `UiButton` and `UiChipGrid` are built on them in `Shared/Common/UI/Layer` |
| `IDoorMenuView`, `IDoorStage` | `DoorSelectionManager` | Room menu drawing, carousel, doors and stairs |
| `IMenuListView` | `MenuList` | Rows under the pointer |
| `IMazeStage`, `IAnimalsStage`, `IEscapeStage` | `MazeManager`, `AnimalsManager`, `SpeechManager` | Player and objects of the scene, HUD |
| `IRhythmHost` | `RhythmGameManager` | Song playback, previews, metronome, lane keys, audio samples, backdrop |
| `ISurvivorCanvas`, `ISurvivorAudio`, `ISurvivorInput`, `ISurvivorUiBackend` | `Games/Mixed/Survivor/Scripts/Host` | Survivor drawing, sounds and music stems, mouse and screen conversions, screen layers |

The engine keeps the components that host the shared screens (`UFeelScreens` runs `UFeelOverlay`, `PauseMenu` runs `PauseScreen`, `SurvivorHost` runs `SurvivorWorld`), the UI kit, the drawing, the audio sources and the scenes. New engine-free logic goes in the Unity hub's `Shared/`, with its tests.

## Scene flow

The hub starts loading a game in the background when its door is selected, and adds it when the player enters the door. A game whose root has a child named `Root` is loaded 2 km from the hub and shown through the doorway until the player walks in. Until then `PlayerScene.Name` is `GameHub`, so the game should wait for it to change before starting, like the Escape Room. Otherwise the hub player and environment are hidden. The game's `WorldEnvironment` replaces the hub one. Games return to the hub with `GameFlow.ReturnToHub()`, which reloads the `GameHub` scene and stops speech detection. `GameFlow` and `PlayerScene` are in `Shared/Common/Flow` and load scenes through `HubServices.Flow`. A door shows "In progress" when flagged so in `Hub/CarouselLayout.tres` or when its scene does not exist.

## Settings and audio

`UserPrefs` saves the settings, key bindings and progress in `user://settings.cfg`. `GameSettings` applies them at startup. The audio buses are `Master`, `Music` and `Effects`. Every player must use the Music or Effects bus, set in the inspector or with `GameAudio.Route`.

`GameSounds.Play(SoundCue)` plays shared cues from `Common/Audio/Cues`. `SceneMusic` loops `Common/Audio/Music/<active scene>.wav` when it exists, crossfades on scene changes, and keeps the hub track while a room is only previewed through a door (`PlayerScene`). `FirstPersonController` plays footsteps from `Common/Audio/Steps/<scene>`, or `Default`. `MenuList` plays the menu cues itself unless `PlaysSounds` is false. **Project > Tools > Bake Sounds** bakes the cues, music, footsteps and the hub, Maze and Escape Room sounds listed in `SynthCatalog`. The synths are in `Shared/Common/Synth`.

## Input

Gameplay keys go through `KeyBinds` (`KeyAction`), never hardcoded keys. Bindings are physical keys. `KeyLayout` names them for the current layout. Menu keys (arrows, Enter, Esc) are fixed in `MenuKeys`. `MenuKeys.Back()` and `MenuKeys.Pause()` consume Escape for the frame. Menus handle it first, and `PauseMenu` runs last and opens only if Escape is unused and no UI holds focus. Gamepads go through `PadInput` (polled by `FrameInput`) with the fixed layout of `PadBindings`, which `KeyBinds` and `MenuKeys` read next to the keys. B goes back in menus but does not pause, since it jumps in the hub. **+** pauses and goes back, like Esc. Key bars take `HintKey`s, labelled for the device used last (`PadInput.IsActive`) and rebuilt when it changes. On a gamepad, `HintCap` draws arrow keys as a stick, lanes as a D-pad, and L/R/ZL/ZR as shoulder and trigger caps. `KeyBinds.Label` follows it too, and `KeyBinds.Version` changes with it. A `MenuList` whose `AllowBack` is false lets Escape through.

`HandControl` (`Shared/Common/Input`) points and pinches in every `MenuList` while hand control is on. It takes over from the mouse when a hand wakes it, and the mouse takes over again when it moves. A game that reads the hands itself calls `HandControl.Require` to keep the pointer active with the setting off, and `HandControl.Release` when it ends.

`EyeControl` (`Shared/Common/Input`) does the same with the gaze. A menu calls `Listen`, a room that can pause calls `MenuKeys.PauseGesture`, which reads only a held fist or closed eyes. A game that gives these another meaning calls `Reserve` on `HandControl` or `EyeControl`.

`DoorWalk` (`Shared/Hub`) decides the way from anywhere in the hub into a room, and `RoomWalk` applies it to the player. A room with a place to reach sets `RoomArrival.Target`.

## UI

All UI is built in code from the kit in `Common/Scripts/UI/Kit`.

| Component | Role |
| --- | --- |
| `UiTheme` | Text sizes, margins and colours |
| `GodotUiLayer` | `IUiLayer` over the kit, for the screens and widgets in `Shared` |
| `UiKit` | `UiKit.Shared` with generated sprites, Barlow fonts, factories for rects, images, texts (`Label`, or `RichTextLabel` with BBCode) and edge shades |
| `UiCanvas` | `CanvasLayer` with the sort orders of the hub, games, pause menu and UFeel screens. It hides with its 3D owner. |
| `UiLayout` | Anchoring helpers, in a y-up layout space |
| `UiFocus`, `MenuCover` | The open menu that receives the input. Menus below it ignore the keys and hide their list and key bar, the player locks the cursor only while no menu is open, and canvases below the pause menu fade out |
| `MenuList`, `ListScreen` | Animated list with keyboard, mouse and wheel input, and a titled list screen with an optional header |
| `TabStrip` | Tabs switched with Tab, Shift+Tab or a click, used by the settings |
| `KeyBar`, `KeyHint` | Key hints at the bottom of the screen, clickable |
| `GazeDwell`, `DoubleBlink`, `GazeMenuInput`, `GazeMarker` | Gaze held to one side for a moment as a step, eye control of a menu that ignores drift (a glance to a side and back steps, a double blink selects, eyes closed for 1.5 s go back) and the ring showing the gaze, filled with the progress (all but `GazeMarker` are in `Shared/Common/Input`) |
| `SliderView`, `MeterView`, `StatView`, `LineGraph` | Slider, read-only bar, value with a caption, line chart |
| `Scrim`, `Toast`, `TitleCard`, `Fader` | Dimmed background, short message, large centred title, fade |
| `WorldText` | Applies the font and a theme colour to `Label3D` texts |

| Screen | Owner |
| --- | --- |
| Room menu (categories, then rooms) and hub key hints | `DoorSelectionManager`, `DoorPicker` (`Hub`) |
| Pause menu (Esc) and its settings, with controls, both calibrations and the emotion calibration reset | `PauseMenu` running `PauseScreen`, `SettingsPanel`, `ControlsPanel` |
| Privacy screen (first launch), startup check (after it, F5), camera feedback and readings (F1), emotion calibration (F2), eye-tracking calibration (F3), microphone (F4) | `UFeelScreens` autoload, running `UFeelOverlay`. Calibration screens pause the game time while shown. |
| Game HUDs | `AnimalsHud`, `MazeHud`, `CarHud`, `SpeechManager`, `RhythmStage` (`Shared/RhythmGame/Presentation`) |
| Maze level select | `MazeLevelMenu` |
| Hand pointer and camera view of the hands | `HandControlView` |
| Fireflies menus and HUD | `FirefliesMenu`, `FirefliesGame` (`Shared/Fireflies`) |
| Semaphore menus and HUD | `SemaphoreMenu`, `SemaphoreGame` (`Shared/Semaphore`) |
| Survivor menus, HUD and screens | `SurvivorUi` (`Shared/Survivor/UI`) |

**See also:** [API Reference](addons/ufeel/API.md)
