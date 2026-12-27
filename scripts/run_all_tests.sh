#!/bin/sh
# Publishes the native fakes that some tests load, then runs every test.
set -eu

# The NativeAOT linker finds the C++ toolchain through vswhere, which Git Bash does not have on PATH.
PATH="$PATH:/c/Program Files (x86)/Microsoft Visual Studio/Installer"

rid=$(dotnet --info | sed -n 's/^ *RID: *//p')
uv run python scripts/publish_native_fakes.py "$rid"
dotnet test rin.sln --nologo -v q
