---
type: task
description: "Task 087-03 — Add MuddyFileExplorer.Tests project and controller unit tests"
status: implemented
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T19:44:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Add a unit-test project for the library and cover the navigation controller's decision
logic — the regression-prone part — without a rendered component or provider.

## Scope

Included:
- New project `tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj`
  (`net10.0`, xUnit, `Microsoft.NET.Test.Sdk`), referencing
  `src/MuddyFileExplorer/MuddyFileExplorer.csproj`.
- Add the project to `MuddyFileExplorer.slnx`.
- Reference `FileExplorerNavigationState` by exposing it to tests via
  `InternalsVisibleTo("MuddyFileExplorer.Tests")`. The controller types **must remain
  `internal`** — do not make them public (no public API change).
- Unit tests for `Synchronize` ground-truth updates and decisions.

Excluded:
- Component-level / browser tests (those run in T04 manually).
- Tests for provider, dialog, or CSS behavior.
- Making any library type public.

## Steps

1. Create the csproj referencing the lib; the required packages (xUnit,
   `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`) resolve via the workspace's
   central package management (parent `Directory.Packages.props`) without explicit
   versions. Do not edit the parent package file; if a version is genuinely missing,
   stop and request explicit approval (nested-project scope boundary).
2. Add `tests/MuddyFileExplorer.Tests` to `MuddyFileExplorer.slnx`.
3. Add `InternalsVisibleTo("MuddyFileExplorer.Tests")` to the library (csproj
   `<InternalsVisibleTo>` item or an `AssemblyInfo`). Keep all controller types
   `internal`.
4. Write `FileExplorerNavigationStateTests` covering:
   - first render with `InitialFolderId` seeds it; `null` seeds root;
   - uncontrolled host (constant `null` params) returns `None` after the controller is
     told it moved into a subfolder (no root reset);
   - controlled `SelectedFolderId` change returns `Load`;
   - `SelectedFolderId` equal to current folder returns `None` (no redundant reload);
   - `RefreshToken` bump returns `ReloadCurrent`;
   - `SelectedItemId` in another folder returns `Load(parent, item)`;
   - `SelectedItemId` in the current folder returns `SelectItem`;
   - identical `SelectedItemId` returns `None`;
   - `OnFolderLoaded`/`OnItemSelected` update `CurrentFolder`/`CurrentItem`.
5. Run `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj`.

## Verification

- `dotnet build tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` exits 0.
- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` passes
  (all tests green).
- The test project appears in `MuddyFileExplorer.slnx`.

---

# Execution

## Executor Notes
By: kilo @ 2026-07-02T19:44:00+02:00

- Created `tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` (net10.0,
  xUnit, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`) referencing the lib.
  Versions resolve via the parent central package management; no parent file edited.
- Added `<InternalsVisibleTo Include="MuddyFileExplorer.Tests" />` to the library csproj;
  controller types remain `internal`.
- Added the project to `MuddyFileExplorer.slnx` under `/tests/`.
- Wrote `FileExplorerNavigationStateTests` (12 tests): first-render seeding (incl. null→root
  and SelectedItemId parent), uncontrolled-host no-op after internal move, controlled
  folder change, equal-folder no-op, RefreshToken reload, cross-folder item load+select,
  in-folder select without reload, identical-item no-op, OnFolderLoaded/OnItemSelected
  ground truth, first-render item load+select.

## Executor Verification
By: kilo @ 2026-07-02T19:44:00+02:00

- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` →
  Passed: 12, Failed: 0 (build succeeded).
- Project present in `MuddyFileExplorer.slnx` under `/tests/`.

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
