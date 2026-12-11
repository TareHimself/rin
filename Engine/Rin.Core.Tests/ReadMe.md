# Rin.Core.Tests

NUnit tests for [Rin.Core](../Rin.Core/ReadMe.md). Folders mirror the subsystem folders of Rin.Core (the rule is in `AGENTS.md`).

```
dotnet test Engine/Rin.Core.Tests/Rin.Core.Tests.csproj -p:RinShadeSkipCompile=true
```

CI passes `-p:RinShadeSkipCompile=true` for this project.

| Folder | Covers |
| --- | --- |
| `Extensions/` | Stream read and write helpers |
| `Audio/Effects/` | The effect parameter triple buffer, including a concurrent writer and reader checking for torn reads |
| `Graphics/` | Resource handles, image regions, the frame limiter and the Radiance `.hdr` decoder |
| `Shared/` | Bounds, buffers, math (including `DeterministicRandom` against the reference xoshiro256** outputs), curves, dispatcher, id factory, `ScratchSpan` (stack or pooled, always zeroed), providers, time and video, including `WebmVideoPlayer` driven by a scripted `IWebmDemuxer` with no native library |
| `Views/` | Views, layouts, colour and border radius value types, blur and clip commands, SDF glyph outlines and DPI scaling in `WindowSurface`, with shared fakes in `Views/TestDoubles.cs` |

References: Rin.Core and Rin.Graphics.Null.
