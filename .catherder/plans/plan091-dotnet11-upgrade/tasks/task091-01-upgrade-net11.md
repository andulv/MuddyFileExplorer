---
type: task
description: "Task 091-01 — target .NET 11 and adapt MuddyFileExplorer to current packages"
status: implemented
created: 2026-11-27T01:54:58+01:00
updated: 2026-11-27T02:52:00+01:00
---
## Required Context
- `nuget-manager`
- `plan-task-standards`
- `.agents/project.instructions.md`

## Objective

Move the component, sample, and tests to .NET 11 and resolve current ASP.NET/MudBlazor compatibility issues.

## Scope

Target framework and active .NET output paths in this repository, plus source/test changes required by the package update.

## Steps

1. Use SDK 11.0.100 on the upgrade branch.
2. Change active `net10.0` targets/paths to `net11.0`.
3. Restore with current package pins and adapt verified build/test breaks.
4. Build the complete solution and run tests, then commit with this task ID.

## Verification

- `dotnet build MuddyFileExplorer.slnx` exits 0.
- `dotnet test MuddyFileExplorer.slnx` exits 0.
- Active search finds no `net10.0` target/path hits.
- `git diff --check` exits 0.

---

# Execution

## Executor Notes
By: pi @ 2026-11-27T02:24:00+01:00

- Changed all three active projects to `net11.0`.
- Restore is blocked by parent `Directory.Packages.props`: bUnit's .NET 11 asset requires ASP.NET/Extensions 11.0 RC-or-later dependencies, while the inherited central pins remain 10.0.12, producing NU1109 downgrade errors.
- `NU1510` also flags the test project's redundant `Microsoft.Extensions.Logging.Abstractions` reference.
- Parent Plan 246 places central package updates in P246-T02, which depends on this P246-T01 submodule task. Per CatHerder method, the sequencing conflict requires a return-to-planning decision before continuing.

The .NET 11 central parent package update removed the NU1109 blocker. Work resumed at 2026-11-27T02:45:00+01:00.

- Removed the redundant `Microsoft.Extensions.Logging.Abstractions` test reference with `dotnet remove package` after NU1510.
- Updated the active launch output path to `net11.0`.
- The .NET 11 analyzer BL0016 flagged the JS module import; added a guarded import that clears a failed cached module and preserves exception propagation.

## Executor Verification
By: pi @ 2026-11-27T02:52:00+01:00

- Restore: passed.
- Full solution build: passed with 0 warnings/errors under SDK 11.0.100.
- Tests: passed 30/30 on `net11.0`.
- Active `.vscode/src/samples/tests` search for `net10.0`: no matches.
- `git -c core.whitespace=cr-at-eol diff --check`: passed.

## Reviewer Verification

## Review Notes
