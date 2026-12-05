# Scene Reference

> [<- Game Hub](README.md)

Scenes live in `Hub/Scenes` and `Games/<Category>/<Game>/Scenes`.

## Game Hub (`GameHub`)

**Role:** Lobby used to reach every game.

- First-person controller with mouse look.
- Door carousel: pick a room in the room menu (one sub-menu per category, with the mouse, the arrow keys, the door number or the eyes). The door comes down halfway and a staircase rises to it. Climb it and press **E**. Picking another door lowers the staircase first.
- Doors whose game is not ready show "In progress" and stay closed.

**Main scripts:** `CarouselRotator`, `DoorSelectionManager`, `DoorPicker`, `DoorTrigger`, `SceneLoader`

## Emotion-Based Games

### Maze

**Role:** Emotion-driven labyrinth.

**Main script:** `MazeManager`

**See also:** [Maze README](../Emotions/Maze/README.md)

### Animals

**Role:** Emotion-based memory game.

**Main script:** `AnimalsManager`

**See also:** [Animals README](../Emotions/Animals/README.md)

## Eye-Tracking Games

### Car

**Role:** Vehicle driven with the eyes.

**Main script:** `VehicleController`

**See also:** [Car README](../EyeTracking/Car/README.md)

## Speech-To-Text Games

### Escape Room

**Role:** Voice-controlled escape room (French or English commands).

**Main script:** `SpeechManager`

**See also:** [Escape Room README](../SpeechToText/EscapeRoom/README.md)

## Heart Rate Games

### Rhythm Game

**Role:** Four-lane rhythm game whose difficulty follows the heart rate.

**Main script:** `RhythmGameManager`

**See also:** [Rhythm Game README](../HeartRate/RhythmGame/README.md)

### Horror Room

**Role:** Proof of concept: a heartbeat sound and a red flash follow the heart rate.

**Status:** Not ported, its door shows "In progress".

## Mixed-Feature Games

### Survivor

**Role:** 2D top-down survival game played by voice.

**Main scripts:** `SurvivorGameManager` (split in `.Rewards`, `.Debug`, `.Meta`, `.Menus`, `.Results`, `.Bestiary`, `.Benchmark`, `.Simulation`, `.Preview`), `SurvivorPlayerController`, `SurvivorSpawnDirector`, `SurvivorSpellController`, `SurvivorSpeechCommandAdapter`, `SurvivorAudio`

**Play loop:** Pick a stage and survive its waves, casting spells by saying their names. A stage ends with a boss, and beating it unlocks the next stage. The Rift is endless, with a boss every 5 minutes. On a level-up, say a card's name, then the choose word. Say "shuffle" or press **R** to redraw the cards when the Shuffle upgrade allows it. Two spells at level 5 can evolve, and the evolution is cast by saying both names. Elites drop a chest with spell levels. Every 45 s a short break starts the next wave, from wave 2 with an event in turn: magnet, treasure orb, double XP. Each run earns essence for permanent upgrades in the start menu. A run ends on a results screen with each spell's damage and each enemy's kills. **Menu** in the pause menu ends the run there too. The start menu's Bestiary shows the stats, ability and counter of every enemy, elite and boss met.

**Voice:** Each utterance gives at most one action. A spell is cast only when its whole name is heard, so talk, single words and locked spells do nothing. A spell said up to 0.35 s before it is ready waits for it. The thresholds are in `Resources/Voice/VoiceTuning.tres` and can be tuned live in the debug Voice tab, which also shows each utterance and what it did.

**Balance:** [Survivor balance model](SurvivorBalance.md) sets the numbers spells, enemies, stages and upgrades are tuned against.

**Debug menu:** **F9** during a run or in the start menus, in debug builds or with `--survivor-debug` (`./build/GameHub.x86_64 -- --survivor-debug`). **Tab** or a click switches tab. **Left** and **Right** change a value, with **Shift** for steps of 10. Tabs:

- Run: god mode, speed, time skips, boss warning, arena theme, ending the run
- Player: level, health, combo and each stat
- Spells: the level of each spell, evolutions, cooldowns
- Enemies: spawns, spawn count, elites, spawn patterns, bosses, stage scaling
- Progress: stage, essence, cleared stages, bestiary, meta progress and records
- Events, Perf, Voice, Audio: wave events, perf overlay, auto-cast and stress spawns, voice tuning, the music muffle, the song and its layers, and every sound cue

Before a run, only Progress, Voice and Audio are shown.

**Command line:** `--survivor-stage=<id>` picks the stage (`verdant_grove`, `ember_wastes`, `hollow_crypt`, `rift`). `--survivor-benchmark[=<seconds>]` runs a 400-enemy stress test with every spell, boss and evolution and prints frame times and per-spell stats. `--survivor-sim` plays a fresh run with a bot casting every 1.3 s and prints its progress, to check pacing. `--survivor-preview=<screen>[:index]` opens a screen directly, to check its layout: `menu`, `stages`, `shop`, `settings`, `stats`, `upgrade`, `results`, `bestiary:<page>` (everything revealed), `debug:<tab>`, `menu-debug:<tab>`, `pause`, `hud` or `boss:<index>`. None of them writes records or progress.

**Extending stages and enemies:** A stage is a `SurvivorStageDefinition` in `Resources/Stages/`, listed in `Stages.tres`: wave segments (enemies, spawn interval, group size, cap, elite chance), scripted spawns (ring, line, cluster, surround), health and damage growth, boss, theme and music. An enemy is a folder under `Enemies/` with its scene, script deriving from `SurvivorEnemyBase` (or `SurvivorBossBase` for a boss) and a `SurvivorEnemyDefinition` listed in `Resources/Enemies/Enemies.tres`. Attacks use the shared telegraph, projectile and hazard fields, and must warn for at least 0.5 s.

**Sounds:** Cues are baked by `Editor/SurvivorSynth.cs` and the music stems by `Editor/SurvivorMusicSynth.cs` with **Project > Tools > Bake Survivor Sounds**. Each song in `SurvivorMusicSynth.Songs` gives a base, pulse and boss stem, named after the stage's `Music` field. Runs play the stage's song, and the menus play `Common/Audio/Music/Survivor.wav`. Their volume, pitch, voice cap and priority are in `Resources/Audio/Cues.tres`.

**Extending spells:** Add a folder under `Spells/` with a `SurvivorSpellDefinition` resource (English, French and German phrases) and add it to `Resources/Spells/Spells.tres`. A spell with `StartsUnlocked` off needs an upgrade under `Upgrades/` with a `SurvivorUnlockSpellUpgradeEffect`, listed in `Resources/Upgrades/Upgrades.tres`. Level-up choices draw from power-ups, spell unlocks and spell levels (up to 5, built in code for every spell) alike, weighted by rarity. Upgrades marked `IsFallback` are offered only when nothing else is left. A power-up raises a run stat with a `SurvivorStatUpgradeEffect`. Caps live in `SurvivorRunStats`. The HUD shows a spell once it is unlocked. Its `Effect` picks the behavior: projectile, strike (melee or burst around the player), zone, scatter, dash, teleport, grapple, shield, haste, decoy (enemies nearby chase it instead of the player), slow time (a status on every enemy) or echo (recasts the last spell for free at reduced damage). Projectiles, strikes and zones aim at the nearest enemy within their `autoAimRange`, or at the look direction when there is none. A zone can instead follow the caster or drift toward the nearest enemy. Movement spells follow the look direction. An evolution in `Resources/Evolutions/Evolutions.tres` pairs two spells with an evolved spell, usually built from the composite, repeat and cast-spell effects. Damage, repulsion, screen shake, statuses and hit effects (chain lightning, life steal) are set in a `SurvivorHit`. `CastCue` and `ImpactCue` name its sounds in `Resources/Audio/Cues.tres` (regenerate the sounds with **Project > Tools > Bake Survivor Sounds**). Shared statuses live in `Resources/Effects/`. Scenes hold only the hitbox and visuals. Reusable visual nodes (spin, sweeping slash, falling meteor, glow particles) live in `Scripts/Combat/Visuals/`. Speech vocabulary and per-spell cooldown are derived from the definition.
