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

**Role:** Minimal 2D top-down survival game.

**Main scripts:** `SurvivorGameManager`, `SurvivorPlayerController`, `SurvivorSpawnDirector`, `SurvivorSpellController`, `SurvivorHealth`, `SurvivorScoreManager`

**Play loop:** Survive 10 minutes of waves and trigger spells by saying the spell's name. On a level-up, say a card's name to select it, then the choose command to take it. A power-up card's name is its display name, so keep it to words the speech model knows. Every 45 s a short break starts the next wave, from wave 2 with an event in turn: magnet, treasure orb, double XP. The best score and time are saved. Kills build a combo that raises their points up to x3. Enemies can drop a heart, a magnet or a bomb.

**Balance:** [Survivor balance model](SurvivorBalance.md) sets the numbers spells, enemies, stages and upgrades are tuned against.

**Debug menu:** **F9** during a run, in debug builds or with `--survivor-debug` (`./build/GameHub.x86_64 -- --survivor-debug`). It toggles god mode, game speed and spawns, levels up, unlocks and maxes spells and stats, spawns enemies, triggers wave events and pickups, and ends the run.

**Extending spells:** Add a folder under `Spells/` with a `SurvivorSpellDefinition` resource (English, French and German phrases) and add it to `Resources/Spells/Spells.tres`. A spell with `StartsUnlocked` off needs an upgrade under `Upgrades/` with a `SurvivorUnlockSpellUpgradeEffect`, listed in `Resources/Upgrades/Upgrades.tres`. Level-up choices draw from power-ups, spell unlocks and spell levels (up to 5, built in code for every spell) alike, weighted by rarity. Upgrades marked `IsFallback` are offered only when nothing else is left. A power-up raises a run stat with a `SurvivorStatUpgradeEffect`. Caps live in `SurvivorRunStats`. The HUD shows a spell once it is unlocked. Its `Effect` picks the behavior: projectile, strike (melee or burst around the player), zone, scatter, dash, teleport, grapple, shield, haste, decoy (enemies nearby chase it instead of the player), slow time (a status on every enemy) or echo (recasts the last spell for free at reduced damage). Projectiles, strikes and zones aim at the nearest enemy within their `autoAimRange`, or at the look direction when there is none. A zone can instead follow the caster or drift toward the nearest enemy. Movement spells follow the look direction. Damage, repulsion, screen shake, statuses and hit effects (chain lightning, life steal) are set in a `SurvivorHit`. `CastCue` and `ImpactCue` name its sounds in `Resources/Audio/Cues.tres` (regenerate the sounds with **Project > Tools > Bake Survivor Sounds**). Shared statuses live in `Resources/Effects/`. Scenes hold only the hitbox and visuals. Reusable visual nodes (spin, sweeping slash, falling meteor, glow particles) live in `Scripts/Combat/Visuals/`. Speech vocabulary and per-spell cooldown are derived from the definition.
