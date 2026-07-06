#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
COVERAGE_DIR="$ROOT/coverage"
TEST_PROJECT="$ROOT/tests/YugiohBot.Tests/YugiohBot.Tests.fsproj"
RUN_SETTINGS="$ROOT/coverlet.runsettings"
NO_REPORT=false

for arg in "$@"; do
    case "$arg" in
        --no-report) NO_REPORT=true ;;
    esac
done

rm -rf "$COVERAGE_DIR"

cd "$ROOT"
dotnet tool restore

dotnet test "$TEST_PROJECT" \
    -c Release \
    --settings "$RUN_SETTINGS" \
    --collect:"XPlat Code Coverage" \
    --results-directory "$COVERAGE_DIR"

if [ "$NO_REPORT" = false ]; then
    REPORT_DIR="$COVERAGE_DIR/report"
    dotnet reportgenerator \
        "-reports:$COVERAGE_DIR/**/coverage.cobertura.xml" \
        "-targetdir:$REPORT_DIR" \
        "-reporttypes:Html;TextSummary"

  if [ -f "$REPORT_DIR/Summary.txt" ]; then
        echo
        cat "$REPORT_DIR/Summary.txt"
    fi

    echo
    echo "HTML report: $REPORT_DIR/index.html"
fi
