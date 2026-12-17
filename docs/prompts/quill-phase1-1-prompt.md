# Quill: implement subphase 1.1, solution skeleton (NFR-06)

Do **only** subphase 1.1, then stop.

## Goal

Four source projects, four test projects, a test that guards the Domain layer, and CI on GitHub Actions.

**Done when:** build and tests pass locally **and** in CI.

## Context

- Quill is a Windows-only writing app: C#, .NET 10, WPF, SQLite with EF Core.
- Layers: `Domain` (depends on nothing), `Application` (on Domain), `Infrastructure` (on Application and Domain), `Desktop` (WPF, on Application and Infrastructure).
- Everything you need is in this file. Do not open the SRS, architecture document or implementation plan.

## Rules

- Windows PowerShell. Do not chain commands with `&&`.
- You are already in the repository root. Do not create another `Quill` folder or run `git init` again.
- **Skip anything that already exists** and never use `--force`. Do not delete existing work without asking me.
- Do not add NuGet packages beyond what the templates bring. MVVM, DI, Serilog and EF Core belong to later subphases.
- No domain classes, services or UI. No `Directory.Build.props` or central package management.
- Leave `spikes/` alone and keep it out of the solution.
- Never read `bin/`, `obj/` or `.vs/`. Do not paste file contents into chat.
- If the same error happens twice after a fix attempt, stop and tell me.

## Step 1: check the current state

Run `git status`, `git branch`, `git remote -v`, `dotnet --version` and list the root, `src/` and `tests/`.

- The SDK must be 10.0.x.
- If an earlier branch is unmerged and finished, merge it into the default branch. If it is unfinished, or there are uncommitted changes, stop and ask.
- Subphase 0.1 made a test WPF app. If you find one outside `src/Quill.Desktop`, or an existing `.sln`/`.slnx` with other projects, tell me and ask what to do.

Then create branch `feat/1.1-solution-skeleton`.

## Step 2: root files

- `.gitignore`: if missing, run `dotnet new gitignore`. If it exists without `bin/` and `obj/` rules, generate the template in a temporary folder and append it, keeping existing lines.
- `global.json`: if missing, run `dotnet new globaljson --sdk-version 10.0.100 --roll-forward latestFeature`.
- Solution: `dotnet new sln -n Quill`. This creates `Quill.slnx`. Keep that format.

## Step 3: source projects

```powershell
dotnet new classlib -n Quill.Domain -o src/Quill.Domain -f net10.0
dotnet new classlib -n Quill.Application -o src/Quill.Application -f net10.0
dotnet new classlib -n Quill.Infrastructure -o src/Quill.Infrastructure -f net10.0
dotnet new wpf -n Quill.Desktop -o src/Quill.Desktop -f net10.0

dotnet add src/Quill.Application reference src/Quill.Domain
dotnet add src/Quill.Infrastructure reference src/Quill.Application src/Quill.Domain
dotnet add src/Quill.Desktop reference src/Quill.Application src/Quill.Infrastructure
```

Delete the three `Class1.cs` files.

## Step 4: test projects

```powershell
dotnet new install xunit.v3.templates
dotnet new xunit3 -n Quill.Domain.Tests -o tests/Quill.Domain.Tests
dotnet new xunit3 -n Quill.Application.Tests -o tests/Quill.Application.Tests
dotnet new xunit3 -n Quill.Infrastructure.Tests -o tests/Quill.Infrastructure.Tests
dotnet new xunit3 -n Quill.Desktop.Tests -o tests/Quill.Desktop.Tests
```

**Before adding references**, edit the four test `.csproj` files:
- Domain, Application and Infrastructure tests: `<TargetFramework>net10.0</TargetFramework>`.
- Desktop tests: `<TargetFramework>net10.0-windows</TargetFramework>` and `<UseWPF>true</UseWPF>`.

```powershell
dotnet add tests/Quill.Domain.Tests reference src/Quill.Domain
dotnet add tests/Quill.Application.Tests reference src/Quill.Application
dotnet add tests/Quill.Infrastructure.Tests reference src/Quill.Infrastructure
dotnet add tests/Quill.Desktop.Tests reference src/Quill.Desktop

Get-ChildItem src,tests -Recurse -Filter *.csproj |
  ForEach-Object { dotnet sln Quill.slnx add $_.FullName }
```

There must be exactly **one** `global.json`, at the root, with both sections (delete any copy the template put inside `tests/`):

```json
{
  "sdk": { "version": "10.0.100", "rollForward": "latestFeature" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

In Application, Infrastructure and Desktop tests, **keep the template's sample test**. A test project with zero tests makes the run fail.

Write the installed `xunit.v3` package version in `docs/versions.md`. All four test projects must use the same one.

## Step 5: architecture test

Replace the sample test in `tests/Quill.Domain.Tests` with `ArchitectureTests.cs`:

```csharp
#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace Quill.Domain.Tests;

public class ArchitectureTests
{
    private static readonly string[] Forbidden =
    {
        "PresentationCore", "PresentationFramework", "WindowsBase",
        "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite",
        "Quill.Application", "Quill.Infrastructure", "Quill.Desktop"
    };

    [Fact]
    public void Domain_project_declares_no_forbidden_dependencies()
    {
        var elements = XDocument.Load(FindDomainProject()).Descendants().ToList();

        Assert.DoesNotContain(elements, e => e.Name.LocalName == "ProjectReference");
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "FrameworkReference");
        Assert.DoesNotContain(elements, e =>
            e.Name.LocalName is "PackageReference" or "Reference" &&
            IsForbidden((string?)e.Attribute("Include")));
        Assert.DoesNotContain(elements, e =>
            e.Name.LocalName == "UseWPF" &&
            e.Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(elements, e =>
            e.Name.LocalName is "TargetFramework" or "TargetFrameworks" &&
            e.Value.Contains("-windows", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Domain_assembly_uses_no_forbidden_assemblies()
    {
        var references = Assembly.Load("Quill.Domain")
            .GetReferencedAssemblies()
            .Select(a => a.Name);

        Assert.DoesNotContain(references, name => IsForbidden(name));
    }

    private static bool IsForbidden(string? name) =>
        name is not null &&
        Forbidden.Any(f => name.StartsWith(f, StringComparison.OrdinalIgnoreCase));

    private static string FindDomainProject()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Quill.slnx")))
                return Path.Combine(dir.FullName, "src", "Quill.Domain", "Quill.Domain.csproj");
        }

        throw new FileNotFoundException("Quill.slnx not found above the test output folder.");
    }
}
```

## Step 6: local check

```powershell
dotnet build Quill.slnx
dotnet test --solution Quill.slnx
```

Then **prove the guard can fail**:
1. `dotnet add src/Quill.Domain package Microsoft.EntityFrameworkCore --version 10.0.16`
2. Run the tests. The project-file test **must fail**.
3. `dotnet remove src/Quill.Domain package Microsoft.EntityFrameworkCore`
4. Run the tests again. All must pass.

## Step 7: CI

Create `.github/workflows/ci.yml`. These action versions are current, so do not downgrade them.

```yaml
name: ci

on:
  push:
  pull_request:

permissions:
  contents: read

jobs:
  build-and-test:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v7
      - uses: actions/setup-dotnet@v6
        with:
          dotnet-version: 10.0.x
      - run: dotnet restore Quill.slnx
      - run: dotnet build Quill.slnx --configuration Release --no-restore
      - run: dotnet test --solution Quill.slnx --configuration Release --no-build
```

## Step 8: commit, push and verify

1. Commit on the branch.
2. **Ask me before pushing.** If there is no remote, give me the steps to create a **private** GitHub repository and add it (or use `gh` if it is installed and signed in), then wait.
3. Check the run with `gh run watch`, or ask me to check the Actions tab.
4. If CI fails, ask me for the failing step's log if you cannot read it. Fix, commit and push again.

Do not merge the branch.

## Final report (at most 8 lines)

- Projects created or skipped
- Local build and test result
- Guard failed when expected: yes or no
- CI result: PASS, FAIL or PENDING
- Anything I need to do by hand
