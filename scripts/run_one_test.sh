#!/bin/sh
# Runs one test: bash scripts/run_one_test.sh <test file> <test name>. Fails when no test has that name.
set -eu

folder=$(dirname "$1")
until ls "$folder"/*.csproj >/dev/null 2>&1; do
  parent=$(dirname "$folder")
  if [ "$parent" = "$folder" ]; then
    echo "$1 is in no test project" >&2
    exit 1
  fi
  folder=$parent
done

namespace=$(sed -n 's/^namespace \([A-Za-z0-9_.]*\).*/\1/p' "$1" | head -1)
if [ -z "$namespace" ]; then
  echo "$1 has no namespace, so its tests cannot be told apart from others" >&2
  exit 1
fi

export DOTNET_CLI_UI_LANGUAGE=en
result=0
output=$(dotnet test "$folder" --nologo --filter "FullyQualifiedName~$namespace.$(basename "$1" .cs).$2" --logger "console;verbosity=normal") || result=$?
echo "$output"

# The filter also finds longer names, and a run that finds nothing passes. So the report has to name this test.
if [ "$result" -eq 0 ] && ! echo "$output" | grep -qE "^ *Passed ([A-Za-z0-9_]+\.)*$2(\(.*)? \["; then
  echo "No test named $2 ran from $1" >&2
  exit 1
fi
exit "$result"
