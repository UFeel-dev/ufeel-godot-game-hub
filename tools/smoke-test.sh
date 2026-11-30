#!/usr/bin/env bash

# * runs every scene headless for a few seconds and fails on a crash or a C# error

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

project_dir="$(realpath "$(dirname "$0")/..")"
godot="${GODOT:-godot}"
frames="${SMOKE_FRAMES:-300}"
command -v "$godot" > /dev/null || error "set GODOT to the Godot 4.7.2 .NET executable"
[[ "$("$godot" --headless --version)" == *mono* ]] || error "$godot is not a Godot .NET build"

cd "$project_dir"
dotnet build UFeelGameHub.sln --nologo --verbosity quiet
"$godot" --headless --path . --import > /dev/null 2>&1

failed=0
while IFS= read -r scene; do
    log="$(mktemp)"
    status=0
    timeout 180 "$godot" --headless --path . --quit-after "$frames" "res://$scene" > "$log" 2>&1 || status=$?
    if ((status != 0)) || grep -qE 'SCRIPT ERROR|Unhandled exception|System\.[A-Za-z.]*Exception' "$log"; then
        printf 'FAIL %s (exit %d)\n' "$scene" "$status"
        cat "$log"
        failed=1
    else
        printf 'ok   %s\n' "$scene"
    fi
    rm -f "$log"
done < <(find Hub Games -path '*/Scenes/*.tscn' | sort)

exit "$failed"
