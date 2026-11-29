# UFeel Game Hub

[![Discord](https://img.shields.io/discord/1461581735631523900.svg)](https://discord.gg/TxYTDXMJkM)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](./LICENSE)
![Godot](https://img.shields.io/badge/Godot-%23478CBF.svg?logo=godotengine&logoColor=white)
![Linux](https://img.shields.io/badge/Linux-FCC624?logo=linux&logoColor=black)

![C++](https://img.shields.io/badge/c++-%2300599C.svg?style=for-the-badge&logo=c%2B%2B&logoColor=white)
![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=csharp&logoColor=white)
![Espressif](https://img.shields.io/badge/espressif-E7352C.svg?style=for-the-badge&logo=espressif&logoColor=white)

A Godot project demonstrating the [UFeel](addons/ufeel) library - emotion detection, eye tracking, speech recognition, and heart rate sensing as gameplay inputs. It is the Godot port of the [Unity game hub](https://github.com/UFeel-dev/ufeel-unity-game-hub).

You can find the website [here](https://ufeel.guitt.re).

## Documentation

| Document | Description |
| --- | --- |
| [Architecture](ARCHITECTURE.md) | System architecture and component overview |
| [API Reference](addons/ufeel/API.md) | UFeel Godot API usage guide |
| [Game Hub](Documentation/GameHub/README.md) | Game Hub overview and controls |
| [Scene Reference](Documentation/GameHub/Scenes.md) | Scene-by-scene breakdown |
| [Testing & Debugging](Documentation/GameHub/TestingTips.md) | Testing and debugging guide |
| [Changelog](CHANGELOG.md) | Release history |
| [Versioning](VERSIONING.md) | Version numbers and publishing a release |
| [Contributing](CONTRIBUTING.md) | Contribution guidelines |
| [Disclaimer](DISCLAIMER.md) | Limitations and prohibited use |

## Quick Start

Needs Linux x86_64, Godot 4.7.2 .NET, the .NET 8 SDK, Git LFS (native libraries and models), a webcam, and a microphone for the speech games.

1. Clone the [repository](https://github.com/UFeel-dev/ufeel-godot-game-hub) with Git LFS.
2. Open `project.godot` in Godot 4.7.2 .NET.
3. Press Play. The main scene is `Hub/Scenes/GameHub.tscn`.

The UFeel addon is in `addons/ufeel`. `tools/update-ufeel.sh` updates it from a ufeel build.

## Export

```sh
GODOT=/path/to/Godot_v4.7.2-stable_mono_linux.x86_64 tools/export-linux.sh
```

The script installs the matching export templates if needed and exports to `build/`: `GameHub.x86_64`, `GameHub.pck`, the .NET assemblies and `ufeel/` (native library, dependencies and models). Ship the whole folder. Releases are published from the `release` branch, see [Versioning](VERSIONING.md).

## License

Apache 2.0 License - see [LICENSE](LICENSE).
