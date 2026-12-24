#!/usr/bin/env bash

# * runs every scene headless, without and with UFeel, then walks through every open door of the hub

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

project_dir="$(realpath "$(dirname "$0")/..")"
export GODOT="${GODOT:-godot}"
export SMOKE_FRAMES="${SMOKE_FRAMES:-300}"
command -v "$GODOT" > /dev/null || error "set GODOT to the Godot 4.7.2 .NET executable"
[[ "$("$GODOT" --headless --version)" == *mono* ]] || error "$GODOT is not a Godot .NET build"

cd "$project_dir"
dotnet build UFeelGameHub.sln --nologo --verbosity quiet
"$GODOT" --headless --path . --import > /dev/null 2>&1

work="$(mktemp -d)"
export WORK="$work"
trap 'rm -rf "$work"' EXIT
cp addons/ufeel/tests/face.jpg "$work/face_000.jpg"

# keeps the camera, microphone, Bluetooth and settings of the computer out of the test
export UFEEL_VIDEO="$work/face_%03d.jpg"
export PULSE_SERVER=unix:/nonexistent
export ALSA_CONFIG_PATH=/dev/null
export DBUS_SYSTEM_BUS_ADDRESS=unix:path=/nonexistent

check()
{
    local mode="$1" target="$2" name status=0
    name="$(basename "$target" .tscn)-$mode"
    local log="$WORK/$name.log" user_dir="$WORK/$name/godot/app_userdata/UFeelGameHub"
    export XDG_DATA_HOME="$WORK/$name"
    mkdir -p "$user_dir"
    local -a run=(timeout 180 "$GODOT" --headless --path .)
    case "$mode" in
        tour) run+=(--fixed-fps 60 --script tools/hub-tour.gd -- "--door=$target") ;;
        plain | damaged) run+=(--fixed-fps 60 --quit-after "$SMOKE_FRAMES" "res://$target") ;;
        ufeel) run+=(--quit-after "$SMOKE_FRAMES" "res://$target") ;;
    esac
    [[ "$mode" == ufeel ]] && printf '[UFeel]\n\nConsent="1"\n' > "$user_dir/ufeel.cfg"
    [[ "$mode" == damaged ]] && printf '[prefs\nbroken' > "$user_dir/settings.cfg"

    "${run[@]}" > "$log" 2>&1 || status=$?

    local problem=""
    ((status == 0)) || problem="exit $status"
    if grep -E '^(SCRIPT )?ERROR:|Unhandled exception|System\.[A-Za-z.]*Exception|handle_crash' "$log" |
        grep -qvE 'resources still in use at exit|RID allocations of type|Pages in use exist at exit|No compatible input device found|ConfigFile parse error at user://settings.cfg'; then
        problem="${problem:-error in the log}"
    fi
    case "$mode" in
        ufeel) grep -q '^UFeel started' "$log" || problem="UFeel did not start" ;;
        tour) grep -q '^Hub tour passed' "$log" || problem="the tour did not finish" ;;
        damaged) [[ -f "$user_dir/settings.cfg.damaged" ]] || problem="the damaged settings were not kept" ;;
    esac

    if [[ -n "$problem" ]]; then
        printf 'FAIL %s %s (%s)\n' "$mode" "$target" "$problem"
        cat "$log"
        return 1
    fi
    printf 'ok   %s %s\n' "$mode" "$target"
}
export -f check

open_doors()
{
    local index=0 line scene
    while IFS= read -r line; do
        case "$line" in
            '[sub_resource'*) index=0 ;;
            'DoorIndex = '*) index="${line#DoorIndex = }" ;;
            'TargetScene = '*)
                scene="${line#*res://}"
                [[ -f "${scene%\"}" ]] && printf 'tour %d\n' "$((index + 1))"
                ;;
        esac
    done < Hub/CarouselLayout.tres
}

{
    find Hub Games -path '*/Scenes/*.tscn' | sort | awk '{ print "plain " $0; print "ufeel " $0 }'
    echo "damaged Hub/Scenes/GameHub.tscn"
    open_doors
} | xargs -P "${SMOKE_JOBS:-3}" -L 1 bash -c 'check "$@"' check
