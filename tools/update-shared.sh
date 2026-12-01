#!/usr/bin/env bash

# * syncs the engine-free game code from the Unity game hub into Shared/

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

(($# == 1)) || error "usage: $0 <ufeel-unity-game-hub directory>"

source_dir="$(realpath "$1")/Assets/Shared"
shared_dir="$(realpath "$(dirname "$0")/..")/Shared"

[[ -f "$source_dir/GameHub.Shared.asmdef" ]] || error "$source_dir is not the Unity game hub's shared code"

mkdir -p "$shared_dir"
rsync -a --delete --exclude='*.meta' --exclude='*.asmdef' --exclude='csc.rsp' --exclude='*.uid' "$source_dir/" "$shared_dir/"

find "$shared_dir" -name '*.uid' -print0 |
    while IFS= read -r -d '' uid; do
        [[ -e "${uid%.uid}" ]] || rm -- "$uid"
    done

printf 'Updated %s from %s\n' "$shared_dir" "$source_dir"
