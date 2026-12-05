# Survivor

> [<- Scene Reference](../../GameHub/Scenes.md)

![Survivor](../../Assets/survivor.png)

## Role

2D top-down survival game. Spells are cast by saying their name.

## Gameplay

- Pick a stage in the start menu and survive its waves.
- Move with the eyes, the keys, or toward the mouse.
- The eyes steer in 8 directions. Looking inside the frame around the player stands still.
- Each stage ends with a boss. Beating it unlocks the next stage. The Rift is endless, with a boss every 5 minutes.
- Level-up: say a card's name, then the choose word.
- Two paired spells at level 5 unlock their evolution, cast by saying both names.
- Elites have a colored ring and drop a chest of spell levels.
- Waves last 45 s. From wave 2, each break brings an event in turn: magnet, treasure orb, double XP.
- Runs earn essence for permanent upgrades in the start menu.
- The results screen shows each spell's damage and each enemy's kills.
- The Bestiary in the start menu lists the enemies, elites and bosses met, with their stats and counter.

Balance: [Survivor Balance Model](Balance.md).

## Voice

- One utterance gives at most one action.
- A spell is cast only when its whole name is heard. Talk, single words and locked spells do nothing.
- A spell said up to 0.35 s before it is ready waits for it.
- Thresholds: `Resources/Voice/VoiceTuning.tres`, tuned live in the debug Voice tab.

## Keyboard Shortcuts

| Key | Action |
| --- | --- |
| **WASD** / **ZQSD** / arrows | Move |
| **Tab** | Move toward the mouse instead of the gaze |
| **C** | Voice input on or off |
| **R** | Redraw the level-up cards (Shuffle upgrade) |
| **Esc** | Pause |
| **F9** | Debug menu |

Keys can be rebound in **Pause > Settings > Controls > Key bindings**.

## Main Scripts

| Script | Role |
| --- | --- |
| `SurvivorGameManager` | Run state, menus, rewards, debug and test modes, one partial file each |
| `SurvivorPlayerController` | Movement and aim |
| `SurvivorSpawnDirector` | Waves, elites and bosses |
| `SurvivorSpellController` | Spells, levels and evolutions |
| `SurvivorSpeechCommandAdapter` | Utterances to spell casts and card picks |
| `SurvivorAudio` | Cue playback, voice limits and mixing |

## Debug Menu

**F9** during a run or in the start menus, in debug builds or with `--survivor-debug`. **Tab** switches tab, **Left** and **Right** change a value, **Shift** steps by 10.

| Tab | Content |
| --- | --- |
| Run | God mode, speed, time skips, boss warning, arena theme, end of the run |
| Player | Level, health, combo, stats |
| Spells | Spell levels, evolutions, cooldowns |
| Enemies | Spawns, elites, patterns, bosses, stage scaling |
| Events | Wave events, pickups |
| Progress | Stage, essence, cleared stages, bestiary, meta progress, records |
| Perf | Perf overlay, auto-cast, enemy cap, stress spawns |
| Voice | Utterance overlay, voice thresholds |
| Audio | Music muffle, song and layers, every sound cue |

Before a run, only Progress, Voice and Audio are shown.

## Command Line

Arguments go after `--`, for example `./build/GameHub.x86_64 -- --survivor-debug`.

| Argument | Effect |
| --- | --- |
| `--survivor-debug` | Debug menu in release builds |
| `--survivor-stage=<id>` | Stage: `verdant_grove`, `ember_wastes`, `hollow_crypt` or `rift` |
| `--survivor-benchmark[=<seconds>]` | 400 enemies with every spell, boss and evolution. Prints frame times and per-spell stats |
| `--survivor-sim` | A bot plays a fresh run, casting every 1.3 s, and prints its progress |
| `--survivor-preview=<screen>[:<index>]` | Opens one screen, saving nothing |

Preview screens: `menu`, `stages`, `shop`, `settings`, `stats`, `upgrade`, `results`, `bestiary:<page>`, `debug:<tab>`, `menu-debug:<tab>`, `pause`, `hud`, `boss:<index>`.

## Adding Content

### Stages

- A `SurvivorStageDefinition` in `Resources/Stages/`, listed in `Stages.tres`.
- It holds the wave segments, scripted spawns, health and damage growth, boss, theme and music.

### Enemies

- A folder under `Enemies/` with the scene, a script deriving from `SurvivorEnemyBase` (`SurvivorBossBase` for a boss) and a `SurvivorEnemyDefinition`.
- The definition goes in `Resources/Enemies/Enemies.tres`, in `Summoned` when only another enemy spawns it.
- Its id, ability and counter fill the Bestiary.
- Attacks use the telegraph, projectile and hazard fields, and warn at least 0.5 s ahead.

### Spells

- A folder under `Spells/` with a `SurvivorSpellDefinition` (English, French and German phrases), listed in `Resources/Spells/Spells.tres`.
- `Effect` picks the behavior: projectile, strike, zone, scatter, dash, teleport, grapple, shield, haste, decoy, slow time or echo.
- `SurvivorHit` sets damage, knockback, shake, statuses and hit effects. Statuses are in `Resources/Effects/`.
- A spell with `StartsUnlocked` off needs an upgrade with a `SurvivorUnlockSpellUpgradeEffect` in `Resources/Upgrades/Upgrades.tres`.
- Levels 2 to 5 are generated for every spell.
- `Resources/Evolutions/Evolutions.tres` pairs two spells with their evolution.
- Scenes hold only the hitbox and visuals. Reusable visuals are in `Scripts/Combat/Visuals/`.

### Sounds

- **Project > Tools > Bake Survivor Sounds** bakes the cues (`Editor/SurvivorSynth.cs`) and music stems (`Editor/SurvivorMusicSynth.cs`).
- Each song has a base, pulse and boss stem, named after the stage's `Music` field. The menus play `Common/Audio/Music/Survivor.wav`.
- Volume, pitch, voice cap and priority of each cue: `Resources/Audio/Cues.tres`.

## Folders

| Folder | Content |
| --- | --- |
| `Scripts/Game` | Game manager, arena, meta progress, records |
| `Scripts/Player` | Player controller and buffs |
| `Scripts/Spells`, `Spells/` | Spell definitions, effects and scenes |
| `Scripts/Enemies`, `Enemies/` | Enemy base classes, spawning, one folder per enemy |
| `Scripts/Combat` | Hits, statuses, projectiles, zones, telegraphs |
| `Scripts/Stages` | Stage definitions and waves |
| `Scripts/Upgrades`, `Upgrades/` | Level-up cards |
| `Scripts/Input` | Voice commands and tuning |
| `Scripts/Audio`, `Audio/` | Cues, mixer, music |
| `Scripts/UI` | HUD and screens |
| `Resources/` | Catalogs, themes, cues and voice tuning |
| `Editor/` | Sound and music synths |
