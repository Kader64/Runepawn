#!/usr/bin/env bash
# Runs only the tests that a change needs, to save GitHub Actions minutes. The rules are in Tests/README.md.
# Usage: Tests/run-changed.sh <commit to compare with>
set -euo pipefail
cd "$(dirname "$0")/.."

large_change=300 # changed lines of code, without tests

files=$(git diff --name-only --no-renames "$1" -- ':!*.md' ':!Docs' ':!Assets')
lines=$(git diff --numstat "$1" -- '*.cs' '*.json' '*.tscn' ':!Tests' ':!Client/Tests' | awk '{ sum += $1 + $2 } END { print sum + 0 }')

all=false
long=false
declare -A folders=([Architecture.Tests]=1)

if ((lines >= large_change)); then long=true; fi

while IFS= read -r file; do
  case $file in
    '') ;;
    # Every release raises the version here, so it always gets all tests.
    Client/export_presets.cfg) all=true long=true ;;
    Client/* | Tests/Client.*) folders[Client.Tests]=1 ;;
    # A long test runs when it is changed itself.
    Tests/*.Matches.Tests/* | */RandomMatchTests.cs) long=true; folders[$(cut -d/ -f2 <<<"$file")]=1 ;;
    Tests/*.Tests/*) folders[$(cut -d/ -f2 <<<"$file")]=1 ;;
    Server/Modules/*) folders[$(cut -d/ -f3 <<<"$file").Tests]=1 ;;
    # Shared, the Host, the build and anything new can affect every module.
    *) all=true ;;
  esac
done <<<"$files"

# Whole matches join these three modules.
if $long && [[ -n ${folders[GameRules.Tests]-}${folders[Bot.Tests]-}${folders[GameSession.Tests]-} ]]; then
  folders[Bot.Matches.Tests]=1
  folders[GameSession.Matches.Tests]=1
fi

engine=false
if $long && { $all || [[ -n ${folders[Client.Tests]-} ]]; }; then engine=true; fi
if [[ -n ${GITHUB_OUTPUT-} ]]; then echo "engine=$engine" >>"$GITHUB_OUTPUT"; fi

targets=()
if $all; then
  targets=(Runepawn.slnx)
else
  for folder in "${!folders[@]}"; do
    # A removed module has no tests left.
    if [[ -d Tests/$folder ]]; then targets+=("Tests/$folder"); fi
  done
fi
if $long; then filter=(); else filter=(--filter 'Category!=Long'); fi
echo "Changed lines of code: $lines. Long tests: $long. Engine tests: $engine. Running: ${targets[*]}"
if [[ -n ${DRY_RUN-} ]]; then exit; fi

failed=0
for target in "${targets[@]}"; do dotnet test "$target" "${filter[@]}" || failed=1; done
exit $failed
