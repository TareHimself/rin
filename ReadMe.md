# Rin

A C# game engine on Vulkan, with shaders written in C# (Rin.Shade).

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/en-us/download)
- [Vulkan SDK](https://www.lunarg.com/vulkan-sdk/)
- [uv](https://docs.astral.sh/uv/), which installs Python and [silo](https://github.com/TareHimself/silo) for the native modules
- A C++ toolchain, to build the native modules

## First-time setup

The native libraries come from a local NuGet feed (`.feed/`). Build them once:

```
uv run silo profile detect
uv run python scripts/pack_native.py
```

The first run takes a while. After changing a module's C++, rebuild just that one: `uv run python scripts/pack_native.py Rin.Native`.

## Build, run, test

```
dotnet build rin.sln
dotnet run --project Examples/Examples/Examples.csproj -- scene-test
dotnet test Engine/Rin.Core.Tests/Rin.Core.Tests.csproj -p:RinShadeSkipCompile=true
```

Run the examples project without a name for a launcher. `-p:RinShadeSkipCompile=true` skips shader compilation for tests that don't load shaders. See [native/ReadMe.md](native/ReadMe.md) for real, stub and fake native libraries.

## Checks

Warnings are errors in every build, and that covers the limits on complexity, length and unused code. CI runs the same checks.

| Command | Checks |
| --- | --- |
| `dotnet build rin.sln` | Warnings, size limits, unused members and references |
| `bash scripts/check_copies.sh` | Copied C# code. Needs [pnpm](https://pnpm.io/), and `pnpm install` once |
| `bash scripts/run_all_tests.sh` | Every test, with the native fakes published first |
| `bash scripts/run_one_test.sh <test file> <test name>` | One test |

Code that broke a rule before the checks existed is listed by file in `.editorconfig` and in `.jscpd-baseline.json`. Take a line out when you fix it. `.globalconfig` holds the rules that are off everywhere.

## Layout

| Folder | What's in it |
| --- | --- |
| `Engine/` | Rin.Core, Rin.World, graphics and audio backends, glTF, source generators |
| [`Engine/Rin.World.Benchmarks/`](Engine/Rin.World.Benchmarks/ReadMe.md) | BenchmarkDotNet suite for the ECS |
| [`Shade/`](Shade/ReadMe.md) | The C# to Slang shader transpiler |
| `Slang/` | Managed Slang compiler wrapper and CLI |
| [`native/`](native/ReadMe.md) | C++ modules, their packaging, and test fakes |
| `Examples/`, `Experiments/` | Demo apps and prototypes |
| [`Tools/Blender/rin/`](Tools/Blender/rin/ReadMe.md) | Blender add-on for authoring levels as glTF |
| [`Tools/Rin.EditorSchema/`](Tools/Rin.EditorSchema/ReadMe.md) | Writes a game's component schema for the add-on |
| [`Tools/Rin.Checks.Tests/`](Tools/Rin.Checks.Tests/ReadMe.md) | Proves that each check fails on a planted mistake |
| `msbuild/`, `scripts/` | Shared shader build targets and CI helpers |

[ARCHITECTURE.md](ARCHITECTURE.md) shows how the pieces fit. [AGENTS.md](AGENTS.md) has contributor conventions.
