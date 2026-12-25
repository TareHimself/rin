#!/bin/sh
# Fails when C# code repeats a block that is not in the saved list. Extra folders to scan can be given.
set -eu

pnpm exec jscpd --format csharp --reporters console --baseline .jscpd-baseline.json --fail-on-new-clones=0 \
  Engine Shade Slang Examples Experiments Tools native "$@"
