#!/usr/bin/env bash

# * exports the Linux or Windows build to build/<platform>/, installing the export templates if missing

set -euo pipefail

TEMPLATES_VERSION="4.7.2"
TEMPLATES_SHA512="bb5c41d72370ed743660361f6228006f808ab04ca33abdc545d740b044f3fe057f32ae8cb7873a1bc86ddcd82ae683b9f6dfdfe4179852f2c0f1acde2ff6bd5a"

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

(($# == 1)) || error "usage: $0 <linux|windows>"
case "$1" in
    linux)
        preset="Linux"
        executable="GameHub.x86_64"
        library="libufeel_wrapper.so"
        ;;
    windows)
        preset="Windows"
        executable="GameHub.exe"
        library="ufeel_wrapper.dll"
        ;;
    *) error "unknown platform '$1' (choose: linux windows)" ;;
esac

project_dir="$(realpath "$(dirname "$0")/..")"
godot="${GODOT:-godot}"
command -v "$godot" > /dev/null || error "set GODOT to the Godot 4.7.2 .NET executable"

version="$("$godot" --headless --version | grep -oE '^[0-9]+\.[0-9]+(\.[0-9]+)?')"
[[ "$("$godot" --headless --version)" == *mono* ]] || error "$godot is not a Godot .NET build"
templates="${XDG_DATA_HOME:-$HOME/.local/share}/godot/export_templates/$version.stable.mono"

if [[ ! -f "$templates/linux_release.x86_64" || ! -f "$templates/windows_release_x86_64.exe" ]]; then
    [[ "$version" == "$TEMPLATES_VERSION" ]] || error "install the export templates of Godot $version in the editor, this script only knows those of $TEMPLATES_VERSION"
    archive="$(mktemp -d)"
    trap 'rm -rf "$archive"' EXIT
    url="https://github.com/godotengine/godot/releases/download/$version-stable/Godot_v$version-stable_mono_export_templates.tpz"
    printf 'downloading the export templates for %s\n' "$version"
    curl -fL --progress-bar -o "$archive/templates.tpz" "$url"
    printf '%s  %s\n' "$TEMPLATES_SHA512" "$archive/templates.tpz" | sha512sum --check --quiet || error "the export templates do not match their hash"
    unzip -q "$archive/templates.tpz" -d "$archive"
    mkdir -p "$(dirname "$templates")"
    rm -rf "$templates"
    mv "$archive/templates" "$templates"
    rm -rf "$archive"
    trap - EXIT
fi

cd "$project_dir"
output="build/$1"
rm -rf "$output"
mkdir -p "$output"
dotnet build UFeelGameHub.sln --nologo --verbosity quiet

settings="$(mktemp)"
cp project.godot "$settings"
trap 'cp "$settings" "$project_dir/project.godot"; rm -f "$settings"' EXIT
sed -i '/^theme\/custom_font=/d' project.godot
"$godot" --headless --path . --import
cp "$settings" project.godot
rm -f "$settings"
trap - EXIT

"$godot" --headless --path . --export-release "$preset" "$output/$executable"

[[ -f "$output/$executable" ]] || error "the export failed"
compgen -G "$output/data_*/*.dll" > /dev/null || error "the C# build failed, run dotnet build -c ExportRelease for details"
[[ -f "$output/ufeel/$library" ]] || error "the UFeel native library was not copied to $output/ufeel"
printf 'exported to %s/%s\n' "$project_dir" "$output"
