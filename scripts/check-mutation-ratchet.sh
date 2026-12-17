#!/usr/bin/env bash
# Fails when the mutation score threshold (thresholds.break in .mutato/config.json)
# is lower than on the base ref. Usage: check-mutation-ratchet.sh <base-ref>
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
CONFIG_PATH=".mutato/config.json"
ABSENT_THRESHOLD=0

if [ "$#" -ne 1 ]; then
    echo "usage: $(basename "$0") <base-ref>" >&2
    exit 2
fi
BASE_REF="$1"

if ! command -v jq >/dev/null 2>&1; then
    echo "::error::jq is required but was not found on PATH" >&2
    exit 1
fi

cd "$ROOT"

# The config is JSONC: drop full-line // comments and trailing commas so jq can parse it.
read_break_threshold() {
    sed -E 's#^[[:space:]]*//.*$##' \
        | sed -zE 's/,([[:space:]]*[]}])/\1/g' \
        | jq -er '.thresholds.break | select(type == "number")'
}

if [ ! -f "$CONFIG_PATH" ]; then
    echo "::error::$CONFIG_PATH is missing from the working tree" >&2
    exit 1
fi

if ! head_threshold="$(read_break_threshold < "$CONFIG_PATH")"; then
    echo "::error::$CONFIG_PATH has no numeric thresholds.break" >&2
    exit 1
fi

if base_config="$(git show "$BASE_REF:$CONFIG_PATH" 2>/dev/null)"; then
    if ! base_threshold="$(read_break_threshold <<< "$base_config")"; then
        echo "::error::$CONFIG_PATH on $BASE_REF has no numeric thresholds.break" >&2
        exit 1
    fi
else
    base_threshold="$ABSENT_THRESHOLD"
fi

if [ "$(jq -n "$head_threshold < $base_threshold")" = "true" ]; then
    echo "::error::Mutation threshold lowered: thresholds.break is $head_threshold, base ($BASE_REF) has $base_threshold. The threshold may only increase." >&2
    exit 1
fi

echo "Mutation ratchet OK: thresholds.break base=$base_threshold head=$head_threshold"
