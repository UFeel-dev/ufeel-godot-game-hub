#!/usr/bin/env bash

# * syncs a built ufeel package into addons/ufeel

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

(($# == 1)) || error "usage: $0 <ufeel package directory>"

source_dir="$(realpath "$1")"
addon_dir="$(realpath "$(dirname "$0")/../addons/ufeel")"
native_dir="$addon_dir/native/linux-x86_64"
core_dir="$addon_dir/Runtime/Core"
adapter_dir="$source_dir/adapters/csharp/UFeel.Core"

[[ -f "$source_dir/libufeel_wrapper.so" ]] || error "$source_dir/libufeel_wrapper.so not found"
[[ -d "$source_dir/licenses" ]] || error "$source_dir/licenses not found, rebuild the package"

sync() { rsync -a --delete --exclude='*.asmdef' --exclude='*.uid' "$@"; }

mkdir -p "$native_dir"
sync "$source_dir/libufeel_wrapper.so" "$native_dir/"
sync --copy-links --exclude='*.so.*.*.*' "$source_dir/dependencies/" "$native_dir/dependencies/"
sync "$source_dir/models/" "$native_dir/models/"
sync "$source_dir/licenses/" "$native_dir/licenses/"
sync "$source_dir/LICENSE" "$source_dir/THIRD_PARTY_NOTICES.md" "$native_dir/"

if [[ -d "$adapter_dir" ]]; then
    sync "$adapter_dir/" "$core_dir/"
else
    printf 'warning: no C# adapter in the package (build it with --adapter csharp), Runtime/Core left unchanged\n' >&2
fi

find "$core_dir" -name '*.uid' -print0 2>/dev/null |
    while IFS= read -r -d '' uid; do
        [[ -e "${uid%.uid}" ]] || rm -- "$uid"
    done

printf 'Updated %s from %s\n' "$addon_dir" "$source_dir"
