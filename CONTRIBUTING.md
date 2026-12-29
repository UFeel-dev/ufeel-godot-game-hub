# Contributing

> [<- Back to README](README.md)

Bug fixes, tests, translations of the commands and documentation are welcome. For a new game or a large change, open an issue first so we can agree on it.

## Where to change things

- The rules, menus and screens of the games are in `Shared`, a copy of the code of the [Unity hub](https://github.com/UFeel-dev/ufeel-unity-game-hub). Change them and their tests there, then run `tools/update-shared.sh <path to the Unity hub>` here. Use the same branch name in both, CI compares them.
- UFeel itself is in [ufeel](https://github.com/UFeel-dev/ufeel), and its Godot addon in [ufeel-godot](https://github.com/UFeel-dev/ufeel-godot). `addons/ufeel` is a submodule of it, moved to its latest commit with `git submodule update --remote addons/ufeel`.
- For the rest, see [Architecture](ARCHITECTURE.md).

## Test your change

```sh
tools/smoke-test.sh
```

It builds the project, runs every scene with and without UFeel, and walks through the doors of the hub. It fails on any error in the log. It opens no window, camera or microphone, and leaves your settings alone. Set `GODOT` if `godot` is not Godot 4.7.2 .NET.

The game rules have their own tests in the Unity hub.

To play without a camera, add `-- --ufeel-video <path>` to the command that starts the game. It plays an MJPEG `.avi` video instead.

To run the hub from a script, set `GAMEHUB_AUTOMATED=1`. The privacy screen, the startup check and the welcome screen are skipped, the game goes on without focus, and the mouse stays free.

## Send it

1. Fork the repository and create a branch from `main`.
2. Run `pre-commit install` once. It formats the C# files you commit.
3. Keep each commit to one change, and follow [Conventional Commits](https://www.conventionalcommits.org/), such as `fix: stop the car while a panel is open`.
4. Commit the `.uid` and `.import` files Godot creates, and keep large files in Git LFS.
5. Update `Unreleased` in the [changelog](CHANGELOG.md) when players will notice the change.
6. Open a pull request that says what changed and why.

A pull request to `main` runs three workflows:

- **Lint**: C# formatting, analyzers, shell scripts, workflows, the same ufeel version in the hub, addon and adapter, leftover `.uid` and `.import` files, and `Shared` compared with the Unity hub.
- **Test**: the smoke test, then a check that the Godot import created or changed no file.
- **Build**: both exports. The Linux one then runs and must start UFeel.

Only add pictures, models, music and fonts whose license allows us to share them, and keep that license next to them. Your contribution is licensed under [Apache 2.0](LICENSE), like the rest of the project.
