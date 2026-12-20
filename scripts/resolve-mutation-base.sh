#!/usr/bin/env bash
# Prints the sha that mutation scripts should diff against.
# Usage: resolve-mutation-base.sh <base-sha> [<stack-base-sha> <stack-position>]
# Exit codes: 0 ok, 1 stack parent base not resolved, 64 usage error.
set -euo pipefail

EXIT_USAGE=64
EXIT_UNRESOLVED=1
BOTTOM_POSITION=1

usage() {
    echo "usage: $(basename "$0") <base-sha> [<stack-base-sha> <stack-position>]" >&2
    exit "$EXIT_USAGE"
}

# Native stacks report the stack base as base_ref for every layer, so a layer above the bottom
# whose base sha is still the stack base means the payload did not give us its real parent.
resolve() {
    local base_sha="$1" stack_base_sha="$2" stack_position="$3"

    if [ -z "$stack_base_sha" ] && [ -z "$stack_position" ]; then
        echo "$base_sha"
        return
    fi

    if [ -z "$stack_base_sha" ] || ! [[ "$stack_position" =~ ^[1-9][0-9]*$ ]]; then
        usage
    fi

    if [ "$stack_position" -gt "$BOTTOM_POSITION" ] && [ "$base_sha" = "$stack_base_sha" ]; then
        echo "::error::Stack parent base not resolved: layer $stack_position still has the stack base $base_sha" >&2
        exit "$EXIT_UNRESOLVED"
    fi

    echo "$base_sha"
}

if [ "$#" -ne 1 ] && [ "$#" -ne 3 ]; then
    usage
fi
if [ -z "$1" ]; then
    usage
fi

resolve "$1" "${2:-}" "${3:-}"
