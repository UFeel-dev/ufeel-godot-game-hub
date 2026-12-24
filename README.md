# UFeel Game Hub

[![Discord](https://img.shields.io/discord/1461581735631523900.svg)](https://discord.gg/TxYTDXMJkM)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](./LICENSE)
![Godot](https://img.shields.io/badge/Godot-%23478CBF.svg?logo=godotengine&logoColor=white)
![Linux](https://img.shields.io/badge/Linux-FCC624?logo=linux&logoColor=black)
![Windows](https://img.shields.io/badge/Windows-0078D6?logo=windows&logoColor=white)

![C++](https://img.shields.io/badge/c++-%2300599C.svg?style=for-the-badge&logo=c%2B%2B&logoColor=white)
![C#](https://img.shields.io/badge/c%23-%23239120.svg?style=for-the-badge&logo=csharp&logoColor=white)
![Espressif](https://img.shields.io/badge/espressif-E7352C.svg?style=for-the-badge&logo=espressif&logoColor=white)

A Godot project demonstrating the [UFeel](addons/ufeel) library - emotion detection, eye tracking, hand tracking, body tracking, face recognition, speech recognition, and heart rate sensing as gameplay inputs.

Website: [ufeel.guitt.re](https://ufeel.guitt.re).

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
| [Privacy](PRIVACY.md) | Camera, microphone and heart-rate data |
| [Disclaimer](DISCLAIMER.md) | Limitations and prohibited use |

## Quick Start

Needs Linux x86_64 or Windows x86_64, Godot 4.7.2 .NET, the .NET 8 SDK, Git LFS (native libraries and models), a webcam, and a microphone for the speech games.

1. Clone the [repository](https://github.com/UFeel-dev/ufeel-godot-game-hub) with Git LFS and its submodule: `git clone --recurse-submodules https://github.com/UFeel-dev/ufeel-godot-game-hub.git` (or `git submodule update --init` in an existing clone).
2. Open `project.godot` in Godot 4.7.2 .NET.
3. Press Play. The main scene is `Hub/Scenes/GameHub.tscn`.

The UFeel addon is the [ufeel-godot](https://github.com/UFeel-dev/ufeel-godot) repository, a Git submodule in `addons/ufeel`. `git submodule update --remote addons/ufeel` moves it to its latest commit, which is then committed here.

## Export

```sh
GODOT=/path/to/Godot_v4.7.2-stable_mono_linux.x86_64 tools/export.sh linux   # or windows
```

This exports the build of the platform to `build/linux/` or `build/windows/`, with the UFeel native library and models in `ufeel/`. The game runs from `GameHub.x86_64` or `GameHub.exe` and needs the rest of the folder next to it. Both exports run on Linux.

`tools/smoke-test.sh` (same `GODOT`) runs every scene headless and fails on a crash or a C# error.

Pull requests to `main` run three workflows:

- Lint: C# formatting, C# analyzers with warnings as errors, shell scripts, workflows, the UFeel version of the hub, addon and adapter, and leftover `.uid` and `.import` files.
- Test: the smoke test, then a check that the Godot import created or changed no file.
- Build: both exports, then the Linux export runs headless and must start UFeel. The release workflow reuses it.

Releases: [Versioning](VERSIONING.md).

## Vulkan Issues

Godot renders with Vulkan by default. If the game or the editor does not start, crashes or renders incorrectly, run it with OpenGL (Compatibility renderer):

```sh
build/GameHub.x86_64 --rendering-driver opengl3
godot --path . -e --rendering-driver opengl3
```

## License

Apache 2.0 License - see [LICENSE](LICENSE). The UFeel emotion model is for non-commercial use only.
