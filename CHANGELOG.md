# Changelog

> [<- Back to README](README.md)

## [2026-12]

### Added

- Survivor: Mend, a defense spell that restores 1 health. Health changes show as `+1` and `-1` on the player.
- Hush (Mixed), a horror demo whose lights, music, heartbeat, scares and monster follow the heart rate, stress and face. It has a breathing prologue, fuses, a monster that hears the heartbeat, wardrobe meditation, an escape and a heart timeline at the end. In debug builds or with `--horror-debug`, **F9** shows the signals and **F8** opens the debug options, with rebindable debug keys that are off by default. It replaces the Heart Rate - Horror door.
- **Settings > Controls > Key bindings** groups the keys in tabs by game.
- The hub requires ufeel 2.3.0 (`UFeelVersion.Required`). UFeel does not start when the addon is pinned to another version or holds another native library, and the startup check shows why.
- Windows x86_64 exports: `tools/export.sh windows` (`tools/export.sh linux` replaces `tools/export-linux.sh`), into `build/<platform>/`. Pull requests and releases export both, and releases publish `GameHub-v<VERSION>-windows-x86_64.zip` next to the Linux archive.
- Gamepad support, wired Switch pads included: movement, look, game actions, menus and settings. **+** pauses. On-screen hints follow the device used last. See the controls page.
- A privacy screen at the first launch. UFeel opens no camera or microphone before the player accepts. **Settings > Sensors > Privacy** shows it again. [Privacy](PRIVACY.md) page.
- A startup check after it, and on **F5**, for the camera, face, lighting, microphone and heart rate, each with its fix, then both calibrations. It opens by itself at the first launch only, unless **Hide at startup** is unticked in it.
- Demo mode: `--ufeel-video PATH` or `UFEEL_VIDEO=PATH` plays a video instead of the camera, from an MJPEG .avi file or an image sequence (see the UFeel API page to convert a video).
- The watch is paired with the code shown in the F1 panel and the startup check. Packets without it are ignored, so the watch app needs the code. **Settings > Sensors > Watch code** draws a new one.
- The F1 panel shows the processing time of emotions and eye tracking, and why the camera is unavailable.
- UFeel messages go to the game log instead of stderr.
- The UFeel license, its third-party notices and licenses ship with the game.
- UFeel reads paired Bluetooth heart-rate straps and watches. Their heart-rate variability is shown in the F1 panel, and gives `UFeelAPI.HeartRate.Stress`.
- **Settings > Sensors > Camera** and the startup check pick the camera, and can ask it for 1280x720 in MJPG for sharper eyes. The menu shows the size the camera delivers. The choice is saved. An infrared default camera is skipped. Each camera and microphone is listed once, with the default one marked.
- Room menu eye control (**N**) shows the selected room on a large card, with the previous and next rooms on the sides of the screen. A quick glance to a side and back changes room, and keeping the eyes closed for 1 s opens it. Slow eye-tracking drift and blinks do nothing. A ring like in the Car shows the glance and fills while the eyes are closed. It needs no calibration.
- Jump in the hub with **Space**.
- Survivor: spells level up to 5, a run is won after 10 minutes, and waves bring magnet, treasure and double XP events. Best score and time are saved.
- Survivor: damage numbers, death bursts, screen shake, slow motion on multi-kills and a cast pitch per spell.
- Survivor: kill combos with milestone banners, critical hits and a Lucky strike upgrade, heart, magnet and bomb drops, a level-up nova, the spell name shouted on cast, a low-health warning and a decorated arena.
- Survivor: its own upbeat music.
- Survivor: 10 new enemies, each with one mechanic shown before it hits: spitter, bomber, slime, bat swarm, shield-bearer, shaman, blinker, necromancer, orb thief and lobber. Each enemy type is named on screen the first time it appears in a run.
- Survivor: essence earned in each run buys permanent upgrades in the start menu: vitality, might, focus, reach, wisdom, greed, second chance, shuffle (redraw level-up cards by saying "shuffle" or pressing R) and arsenal. The start menu also picks the stage, and beating a stage unlocks the next.
- Survivor: 8 evolutions. Once two paired spells reach level 5, a Legendary card unlocks their evolution, cast by saying both spell names: Armageddon, Absolute Zero, Plague Vortex, Blade Cyclone, Phantom Legion, Earthshatter, Comet Lance and Reaper's Harvest.
- Survivor: four stages with their own look, enemies and boss. Verdant Grove ends with the Grove Warden, Ember Wastes with the Ember Wyrm, Hollow Crypt with the Void Lich, and the endless Rift sends a boss every 5 minutes. A boss warns 10 s ahead, has a health bar and changes its attacks twice, and beating it wins the stage.
- Survivor: elites, an enemy with a colored ring and one modifier (swift, armored, vampiric, volatile, splitting or frenzied). An elite drops a chest that offers spell levels only.
- Survivor: each stage has its own layered song whose drums follow the number of enemies, with a boss layer. The original track plays in the menus. The music is muffled while paused or choosing an upgrade.
- Survivor: every spell has its own cast sound, and blades, fire, arcane, quake, meteor and lightning hits their own impact. Enemy hits and deaths, pickups, combos, wave starts, level-ups, a broken shield, the low-health heartbeat, victory and defeat have their own sounds. Sounds are capped and mixed so a large fight does not clip, the music dips under heavy fights, and sounds slow down with slow motion.
- Survivor: a debug menu on **F9** in debug builds, with steppers, toggles and a grid of every sound.
- Survivor: bosses have animated looks with an aura that grows fiercer at each phase.
- Table, button and chip grid UI components, and a lock icon. They are built in `Shared/Common/UI/Layer` over the `IUiLayer` primitives, so both hubs use the same ones.
- Survivor: a Voice tab in the debug menu shows each utterance with its word confidences and what it did, and tunes the voice thresholds live (`Shared/Survivor/Data/SurvivorVoiceDefaults.cs`).
- Survivor: Settings in the pause and start menus, and Exit in the start menu.
- Survivor: a results screen at the end of a run with the score, time, kills, level, essence, each spell's damage, kills and casts, and the kills of each enemy.
- Survivor: **Menu** in the pause menu ends the run and returns to the start menu.
- Survivor: a Bestiary in the start menu, by category, with the stats, ability and counter of each enemy, elite and boss met.
- Survivor: a Spellbook in the start menu, by role, with the phrase, effects, damage, cooldown, range, casts and kills of each spell and evolution. A spell cast once shows a live preview on dummies, staged for that spell.
- Survivor: the debug Player tab shows the gaze grid, with the direction the eyes pick.
- Survivor: the Unity hub runs the same game.
- Survivor: the debug menu also opens in the start menus, with the Progress, Voice and Audio tabs. Turning off its **Muffle music** toggle keeps the music clear while it is open.
- **Settings > Audio > Speech language** switches speech recognition between French (default) and English without restarting. The Escape Room commands, hints, clues and end card follow it. The game ships the English speech model next to the French one.

### Changed

- The Survivor has its own interface style. The main menu is a panel list like the other menus, level-up choices are medallions, and panels, the spellbook, results and the HUD share one sigil style with a glyph for each spell and upgrade. Results list each spell by full name with its damage, kills and casts. HUD spell chips sit on one grid, with evolutions two cells wide.
- Survivor: each stage has its own floor, generated again for every run. The Grove has trails, stumps and sunlit clearings. The Crypt has catacomb galleries with grave slabs, candles and flooded stone. The Ember Wastes have basalt columns over glowing lava tubes. The Rift has tears into the void and cracks showing the other stages. The start area matches each stage.
- `UiMeshBatch` records a drawing once and `IUiCanvas.Mesh` draws it again. Both hubs keep it as a GPU mesh, so the Survivor floor costs almost nothing per frame.
- Hush has its own warm interface. Fuses show as icons, prompts as a keycap with a verb, the wardrobe breathing guide as a thin ring, and the end screen draws the heart rate as a line colored by fear with the scares marked on it.
- Escape Room: a trail of the six objects at the top shows progress. The hint hangs on the current object with each word underlined once heard, and the end screen shows the total time and the time spent on each object. Its interface is engine-free in `Shared/EscapeRoom`.
- Escape Room: the room is scaled to the player and you enter it through its own door, sized like the hub door, which shuts behind you. At the end the door opens on its hinge onto the hub, and walking through puts you on the landing at the top of the stairs without reloading the hub (`GameFlow.OpenWayBack`). The flashlight lights the other side of a portal. The sofa has collisions, the radio clue sits centered above the radio, and the wall around the window no longer flickers.
- Rooms: the hub door and the room door are one two-sided link that you walk through both ways. The hub stays shown until you are 1.2 m inside the room, and the room is freed once you are 1.2 m back in the hub. The portal screen is a short box behind the doorway, so it is not clipped when the camera passes through it. `RoomExitTrigger` and the `RoomReturn` anchor are gone.
- Hub: the doors hang flush against the wall (carousel radius 20.29), and the entry opening, portal and plug wall match the 1 x 2.1 door leaf.
- The hub room menu shows each door as a plate in its door color with its number, and marks the selected row with an ajar door. Eye control shows the same plate on its card.
- Animals shows its level, matches and time inline, and its cards say which emotion to show. Maze, Car and Escape Room cards and hints are shorter, the Car control instructions fade after 10 s, and the Escape Room end card shows the escape time.
- CI is split into the Lint, Test and Build workflows, run on pull requests to `main`. Lint checks the C# formatting, the C# analyzers, the shell scripts, the workflows, the UFeel version and the Godot sidecar files. Test checks that the import leaves the tree unchanged, and Build checks that UFeel starts in the Linux export. Pushing to `release` runs only the release workflow, which reuses Build to create the release archives.
- The UFeel addon moved to its own repository, [ufeel-godot](https://github.com/UFeel-dev/ufeel-godot), used as a Git submodule in `addons/ufeel`. Clone with `--recurse-submodules`. `tools/update-ufeel.sh` moved there.
- UFeel speech now uses the official Vosk 0.3.45 library. A voice command ends 0.4 to 0.6 s after its last word, and the debug End silence goes down to 0.2 s, its new floor.
- Survivor: level-up cards are picked by saying their name instead of showing an emotion. Spell levels show as pips instead of a number after the name.
- Survivor: spells, statuses and enemies follow a [balance model](Documentation/Mixed/Survivor/Balance.md). Each spell has a role that sets what its levels raise, and every cooldown is at least 1.5 s. Enemies grow tougher and faster over the stage, and Verdant Grove ramps up in five steps with four horde moments. Poison stacks up to 5 times, a third chill freezes, damage over time follows the caster's damage, and elites and bosses resist control. The stats screen and the run summary show the damage, kills and casts of each spell.
- Survivor: damage upgrades add a percentage instead of a flat point, and waves grow larger.
- Survivor: the stage select, upgrade shop and stats screen are tables. Locked stages are grayed out with a lock. The shop shows each upgrade's effect per rank, current bonus, rank and cost. The stats screen closes with **Esc**.
- Survivor: evolutions have their own row above the spell bar, and spells keep the order they were unlocked in.
- Survivor: confused enemies only attack enemies that are not confused, and level-up cards no longer promise damage to spells that deal none.
- Survivor: refused purchases and locked stages play a short muted sound instead of the falling chime.
- Survivor: the eyes steer in 8 directions, and the player stands still only while the eyes look right at it, instead of following the exact gaze.
- Losing the window focus opens a game's own pause menu when it has one (Survivor, Rhythm Game).
- The speech language setting no longer has a caption.
- Both game hubs share their engine-free code (`Shared/`, from the Unity hub), with unit tests run in CI: the Rhythm Game logic and records, the Escape Room speech matching, the pause menu, settings, key bindings, UFeel screens, scene flow, door categories and the sound synths. The engine parts are injected (`HubServices`, `IHubUi`, `IUFeelViews`, `IUiLayer`).
- Survivor: the game is engine-free code in `Shared/Survivor` with a thin Godot host. Its spells, enemies, stages, upgrades and cues are C# catalogs in `Shared/Survivor/Data` instead of `.tres` resources.
- **Project > Tools > Bake Sounds** replaces Bake Common Sounds, Bake Hub Sounds and Bake Maze Sounds.
- Escape Room: words spoken more than 4 s apart no longer combine into a command.
- The hub welcome screen waits until the privacy screen, the startup check and the calibrations started from it are closed.
- UFeel 2.2: an unplugged or busy camera is reopened without restarting the game. Eye-tracking calibrations from UFeel 2.0 no longer load, so players calibrate again.
- UFeel carries its own D-Bus client, so Bluetooth heart rate needs no `libdbus` on the player's system, only BlueZ.
- Shared screens can draw meshes through `IUiLayer.Drawing`. `UiMeshCanvas` and `UiTriangulation` moved from Survivor to `Shared/Common/UI/Layer`.
- Car: the path is drawn on the ground without text. It is green with chevrons ahead when driving, yellow and shortening to a stop line when braking, red with chevrons pointing back in reverse, and it bends with the steering. The gear pad is gone, and in the look up and down mode the path blends toward the next gear while the gaze holds. The camera sits higher, the car tilts much less, and an overturned car no longer sinks through the ground. Its HUD is engine-free in `Shared/Car`.
- Maze: the level menu is a fogged map of one route through the 7 levels and the unlimited mode, with corridors in each level's emotion colors, a marker that walks room by room, the best time per level, and **R** twice to reset. After a level it shows the time and walks to the next level, which starts by itself (**Enter** skips). Each closed door fills like a liquid with its own emotion, and the nearest full door opens. Its screens are engine-free in `Shared/Maze`.
- The F1 panel is a two-column table: emotion, eye tracking, heart rate (or the pairing code while not connected), heart-rate variability, speech and processing times.
- Rhythm Game: a heart monitor look, with a Standard skin in the options. Notes are hearts by default, and arrows and circles remain. Song select draws the difficulty as a curve against the heart rate with Base and Scaling sliders, and shows the note density, the best run and the live heart rate. Results draw the run as a monitor strip with the heart rate, level and misses, and a failed run flatlines. Pause sits beside the playfield, and the HUD layout is edited on the real playfield. Options have four tabs with live previews, the key screen shows a heart above each lane, and the offset calibration shows each tap on an early-late line. Its screens are engine-free in `Shared/RhythmGame/Presentation`.

### Fixed

- The F1 panel gives the speech its own row and shows its latest words, so a long sentence no longer runs over the heart rate.
- Survivor: a black hole active during a level-up or pause no longer breaks enemies and floods the log with knockback errors.
- Survivor: a hit the shield fully absorbs no longer knocks the player back.
- Survivor: the score at the end of a run stays inside the menu, and hit sounds no longer pile up into a drone.
- Survivor: level-ups always offer a choice, experience picked up during an upgrade choice is no longer lost, and the German choose prompt matches the command.
- Survivor: the level-up menu is no longer upside down, and the start menu has no gap under its title.
- Survivor: a spell panel no longer stays highlighted after a denied cast, and a new spell no longer looks grayed out.
- Survivor: menus and the HUD switch language as soon as the new speech language is loaded.
- Survivor: hovering the debug menu tabs no longer repeats the move sound.
- Survivor: leaving the game releases its pause handler, so losing focus later no longer calls the closed game.
- Car: the car no longer falls through the terrain or drives off the edge of the map. A car that still ends up under the terrain is put back on the surface.
- Hub: a game that finishes loading after another door was picked no longer replaces the hub.
- Hub: the Car and Escape Room no longer act inside the hub while their door is open. They load away from the hub, and the Escape Room starts its radio, hints and speech detection once the player walks in.
- Hub: pressing Interact while standing in a doorway enters the room instead of letting the player walk out of the hub.
- Hub: closing a calibration started from the startup check, or finishing it, returns to the check.
- Hub: the camera picker opened from the startup check hides the check until it closes.
- The mouse stays free under the startup check. Starting a scene no longer locks it, which lost it when the window lost focus.
- Car: the car starts on the ground under the arrow, also when the game is entered from the hub.
- Escape Room: a command acts only when its whole phrase is said in one breath. A single word, talk around the command or speech the room does not know no longer opens the next step. UFeel 2.3 gives each spoken word with its confidence.
- Survivor: the French Cleaver, Thrust and Arcane Nova can be cast again. Their names used words the speech model does not know. They are now Hachoir, Transpercer and Nova. Scythe and Leap became Coup de faux and Bondir, so "faut" and "bon" no longer cast them. Two French upgrade names changed for the same reason.
- Survivor: a spell is cast only when its whole name is said in one breath, and once per utterance. Talk, a single word of a longer name, a locked spell or an upgrade name no longer casts a spell, and saying the same spell twice in a row always works. A spell said up to 0.35 s before it is ready is cast as soon as it is, and an earlier one shows its remaining cooldown with a sound.
- Maze: the camera no longer sees through the walls.
- Animals: the player starts centered in front of the stage.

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

- Escape Room commands need full sentences again (an action and an object, such as "allume la lumière" or "active la lampe"). One table defines each command's alternatives, and the recognition, the speech vocabulary and the hints come from it.
- Car eye driving: the car pushes with full force at the gaze cruise speed, so it no longer stays stuck where friction held the reduced force back.
- Car eye driving: the car only turns when the player looks far left or far right, and goes straight around the middle of the screen.
- The carousel is built at runtime from `Hub/CarouselLayout.tres`, which replaces the Carousel Builder and its JSON layout.
- The Car terrain is generated at runtime from its heightmap, splat and detail maps, without a terrain addon.
- The rhythm beep and the Escape Room radio and wind are WAV files, so Godot normalizes them on import like Unity.
- Rhythm Game songs start on the next audio mix, since Godot has no scheduled playback. Charts come from the MP3 decoded by Godot, so they can differ slightly from Unity.
- The game pauses when its window loses focus.
- UFeel library update: camera frames are processed without copying them through C#, and an exception in a `SnapshotPublished` handler no longer stops the UFeel thread.
- UFeel 2.0: the Escape Room only recognizes its commands, which makes it more accurate. The addon ships only the French speech model and a library without debug info (116 MB instead of 417 MB).
