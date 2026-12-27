# Rin.Checks.Tests

NUnit tests for Rin's own checks: each one plants a mistake in a throwaway project and expects the build or script to fail. The throwaway projects are written under this project's `bin/`, so Rin's build settings apply to them.

```
pnpm install
dotnet test Tools/Rin.Checks.Tests/Rin.Checks.Tests.csproj -p:RinShadeSkipCompile=true
```

Needs Git Bash on Windows. The copy check test is skipped until `pnpm install` has run.

References: `Rin.Core` and `Rin.World`, only so they are built before a throwaway project uses them.
