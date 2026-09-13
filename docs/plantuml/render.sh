#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")"

render() {
  if command -v plantuml >/dev/null 2>&1; then
    plantuml "$@"
  elif [ -n "${PLANTUML_JAR:-}" ] && [ -f "$PLANTUML_JAR" ]; then
    java -jar "$PLANTUML_JAR" "$@"
  else
    echo "[render] plantuml not found. Put it on PATH or set PLANTUML_JAR." >&2
    exit 1
  fi
}

mkdir -p svg
shopt -s nullglob
sources=(flows/*.puml)

if [ ${#sources[@]} -eq 0 ]; then
  echo "[render] No flow diagrams under flows/." >&2
  exit 1
fi

render -charset UTF-8 -tsvg -Playout=smetana -o "$PWD/svg" "${sources[@]}"

echo "[render] Rendered ${#sources[@]} flow diagram(s) into svg/."
