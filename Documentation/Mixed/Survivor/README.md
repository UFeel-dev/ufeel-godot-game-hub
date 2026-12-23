# Survivor

> [<- Scene Reference](../../GameHub/Scenes.md)

![Survivor](../../Assets/survivor.png)

## Role

2D top-down survival game. Spells are cast by saying their name.

## Gameplay

- Pick a stage in the start menu and survive its waves.
- Move with the eyes, the keys, or toward the mouse.
- The eyes steer in 8 directions. Only looking right at the player stands still.
- Each stage ends with a boss. Beating it unlocks the next stage. The Rift is endless, with a boss every 5 minutes.
- Level-up: say a card's name, then the choose word. With French speech only the spell cards have a spoken name, so point at the others.
- Two paired spells at level 5 unlock their evolution, cast by saying both names.
- Elites have a colored ring and drop a chest of spell levels.
- Waves last 45 s. From wave 2, each break brings an event in turn: magnet, treasure orb, double XP.
- Runs earn essence for permanent upgrades in the start menu.
- The results screen shows each spell's damage and each enemy's kills.
- The Bestiary in the start menu lists the enemies, elites and bosses met, with their stats and counter.
- The Spellbook in the start menu lists the spells and evolutions by role. Each spell cast once shows a live preview of it in use, its phrase, effects, damage, cooldown, range, casts and kills.

Balance: [Survivor Balance Model](Balance.md).

## Voice

- One utterance gives at most one action.
- A spell is cast only when its whole name is heard. Talk, single words and locked spells do nothing.
- A spell said up to 0.35 s before it is ready waits for it.
- The thresholds are in `Shared/Survivor/Data/SurvivorVoiceDefaults.cs` and can be tuned live in the debug Voice tab.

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

## Code

The game is engine-free code in `Shared/Survivor`, synced from the Unity hub (see [Shared code](../../../ARCHITECTURE.md#shared-code)). The Unity hub runs the same game.

| Script | Role |
| --- | --- |
| `SurvivorWorld` | Entities, fixed-order tick, timers and drawing |
| `SurvivorGameManager` | Run state, menus, rewards, debug and test modes, one partial file each |
| `SurvivorPlayerController` | Movement and aim |
| `SurvivorSpawnDirector` | Waves, elites and bosses |
| `SurvivorSpellController` | Spells, levels and evolutions |
| `SurvivorSpeechCommandAdapter` | Utterances to spell casts and card picks |
| `SurvivorSounds` | Cue playback, voice limits and mixing |
| `SurvivorMeshCanvas` | Draws everything as one premultiplied triangle list per run, with text in between |
| `SurvivorUi` | Screens and HUD, built on the `IUiLayer` widgets |

`Games/Mixed/Survivor/Scripts/Host` is the Godot side:

| Script | Role |
| --- | --- |
| `SurvivorHost` | Scene root. Ticks the world, follows the player with the camera and draws the world |
| `GodotSurvivorCanvas` | `SurvivorMeshCanvas` on `RenderingServer` canvas items |
| `GodotSurvivorAudio` | Cue players, music stems and the Survivor buses |
| `GodotSurvivorUiBackend` | UI layers and drawing nodes for the screens |
| `GodotSurvivorInput` | Mouse and screen-to-world conversions |

## Debug Menu

**F9** during a run or in the start menus, in debug builds or with `--survivor-debug`. **Tab** switches tab, **Left** and **Right** change a value, **Shift** steps by 10.

| Tab | Content |
| --- | --- |
| Run | God mode, speed, time skips, boss warning, arena theme, end of the run |
| Player | Level, health, combo, stats, gaze grid |
| Spells | Spell levels, evolutions, cooldowns |
| Enemies | Spawns, elites, patterns, bosses, stage scaling |
| Events | Wave events, pickups |
| Progress | Stage, essence, cleared stages, bestiary, spellbook, meta progress, records |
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

Preview screens: `menu`, `stages`, `shop`, `settings`, `stats`, `upgrade`, `results`, `bestiary:<page>`, `spellbook:<page>`, `debug:<tab>`, `menu-debug:<tab>`, `pause`, `hud`, `boss:<index>`.

## Adding Content

The catalogs in `Shared/Survivor/Data` hold every stage, enemy, spell, evolution, status, upgrade, cue and arena theme. Change them in the Unity hub's `Assets/Shared`, then run `tools/update-shared.sh`.

### Stages

- A `SurvivorStageDefinition` in `SurvivorStages`, with its wave segments, scripted spawns, health and damage growth, boss, theme and music.

### Enemies

- A class deriving from `SurvivorEnemyBase` (`SurvivorBossBase` for a boss) in `Shared/Survivor/Enemies/<Name>`, and a `SurvivorEnemyDefinition` in `SurvivorEnemies`, in `Summoned` when only another enemy spawns it.
- Its shape and particles go in `SurvivorScenes`.
- Its id, ability and counter fill the Bestiary.
- Attacks use the telegraph, projectile and hazard fields, and warn at least 0.5 s ahead.

### Spells

- A `SurvivorSpellDefinition` in `SurvivorSpells`, with English, French and German phrases and an English and French description for the Spellbook.
- `Effect` picks the behavior: projectile, strike, zone, scatter, dash, teleport, grapple, shield, haste, decoy, slow time or echo.
- `SurvivorHit` sets damage, knockback, shake, statuses and hit effects. Statuses are in `SurvivorStatuses`.
- A spell with `StartsUnlocked` off needs an upgrade with a `SurvivorUnlockSpellUpgradeEffect` in `SurvivorUpgrades`.
- Levels 2 to 5 are generated for every spell.
- `SurvivorEvolutions` pairs two spells with their evolution.
- Its visuals go in `SurvivorScenes`.

### Sounds

- **Project > Tools > Bake Survivor Sounds** bakes the cues (`SurvivorSynth`) and music stems (`SurvivorMusicSynth`) into `Audio/`.
- Each song has a base, pulse and boss stem, named after the stage's `Music` field. The menus play `Common/Audio/Music/Survivor.wav`.
- `SurvivorCues` sets the volume, pitch, voice cap and priority of each cue.

## Folders

| Folder | Content |
| --- | --- |
| `Shared/Survivor/Data` | Catalogs |
| `Shared/Survivor/World`, `Core` | World, entities, collisions, math |
| `Shared/Survivor/Game` | Game manager, arena, meta progress, records, Spellbook preview |
| `Shared/Survivor/Player`, `Spells`, `Enemies`, `Combat`, `Stages`, `Upgrades` | Gameplay |
| `Shared/Survivor/Input` | Voice commands and tuning |
| `Shared/Survivor/Audio`, `Synth` | Cues, mixer, music, synths |
| `Shared/Survivor/Visuals` | Canvas, particles, glows, boss looks |
| `Shared/Survivor/Screens`, `UI` | HUD and screens |
| `Games/Mixed/Survivor/Scripts/Host` | Godot host |
| `Games/Mixed/Survivor/Audio` | Baked cues and music stems |
| `Games/Mixed/Survivor/Editor` | Sound baker |
