#!/usr/bin/env bash
# Mutation-tests the mutable F# files changed since <base-ref>.
# Usage: mutate-changed.sh <base-ref>
# Exit codes: Mutato's own (0 ok, 1 untrustworthy result, 2 below thresholds.break), or 64 for a usage error.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
EXIT_USAGE=64
MUTABLE_PROJECTS=(Duel CardEffects Cards GameLoop RandomPlayer)

if [ "$#" -ne 1 ]; then
    echo "usage: $(basename "$0") <base-ref>" >&2
    exit "$EXIT_USAGE"
fi
BASE_REF="$1"

cd "$ROOT"

project_alternation="$(IFS='|'; echo "${MUTABLE_PROJECTS[*]}")"
mutable_source_pattern="^src/YugiohBot\.(${project_alternation})/.*\.fs$"

# Deleted files are excluded: Mutato's --files stops with exit 1 on an entry that matches nothing.
changed_sources=()
while IFS= read -r path; do
    changed_sources+=("$path")
done < <(git diff --name-only --diff-filter=d "$BASE_REF...HEAD" | grep -E "$mutable_source_pattern" || true)

if [ "${#changed_sources[@]}" -eq 0 ]; then
    echo "no mutable F# changes; skipping mutation testing"
    exit 0
fi

# Comma-joined for --files; paths come from git, so none contains a comma in this repo.
files_argument="$(IFS=','; echo "${changed_sources[*]}")"

echo "mutating ${#changed_sources[@]} changed file(s):"
printf '  %s\n' "${changed_sources[@]}"

dotnet tool run mutato --plain --files "$files_argument"
