#!/usr/bin/env bash

# * exports the Linux build to build/, installing the export templates if missing

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

project_dir="$(realpath "$(dirname "$0")/..")"
godot="${GODOT:-godot}"
command -v "$godot" > /dev/null || error "set GODOT to the Godot 4.7.2 .NET executable"

version="$("$godot" --headless --version | grep -oE '^[0-9]+\.[0-9]+(\.[0-9]+)?')"
[[ "$("$godot" --headless --version)" == *mono* ]] || error "$godot is not a Godot .NET build"
templates="${XDG_DATA_HOME:-$HOME/.local/share}/godot/export_templates/$version.stable.mono"

if [[ ! -f "$templates/linux_release.x86_64" ]]; then
    archive="$(mktemp -d)"
    trap 'rm -rf "$archive"' EXIT
    url="https://github.com/godotengine/godot/releases/download/$version-stable/Godot_v$version-stable_mono_export_templates.tpz"
    printf 'downloading the export templates for %s\n' "$version"
    curl -fL --progress-bar -o "$archive/templates.tpz" "$url"
    unzip -q "$archive/templates.tpz" -d "$archive"
    mkdir -p "$(dirname "$templates")"
    rm -rf "$templates"
    mv "$archive/templates" "$templates"
    rm -rf "$archive"
    trap - EXIT
fi

cd "$project_dir"
rm -rf build
mkdir -p build
dotnet build UFeelGameHub.sln --nologo --verbosity quiet

settings="$(mktemp)"
cp project.godot "$settings"
trap 'cp "$settings" "$project_dir/project.godot"; rm -f "$settings"' EXIT
sed -i '/^theme\/custom_font=/d' project.godot
"$godot" --headless --path . --import
cp "$settings" project.godot
rm -f "$settings"
trap - EXIT

"$godot" --headless --path . --export-release "Linux" build/GameHub.x86_64

[[ -x build/GameHub.x86_64 ]] || error "the export failed"
compgen -G "build/data_*/*.dll" > /dev/null || error "the C# build failed, run dotnet build -c ExportRelease for details"
[[ -f build/ufeel/libufeel_wrapper.so ]] || error "the UFeel native library was not copied to build/ufeel"
printf 'exported to %s/build\n' "$project_dir"
