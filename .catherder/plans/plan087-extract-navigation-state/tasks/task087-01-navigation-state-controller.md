---
type: task
description: "Task 087-01 — Add pure navigation-state controller + decision/params types"
status: implemented
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T19:42:30+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Create a pure, dependency-free class that owns all navigation state and the
controlled-vs-uncontrolled diffing, plus the small supporting records it returns and
consumes.

## Scope

Included:
- `FileExplorerNavigationState` (internal) in `src/MuddyFileExplorer`.
- `NavigationParams` record and a `NavigationDecision` sealed-record hierarchy
  (`None`, `Load(folderId, selectItemId)`, `ReloadCurrent(selectItemId)`,
  `SelectItem(itemId)`).
- Move `ResolveDesiredFolder` logic into the controller (selected-item parent →
  selected folder → initial folder on first render only).

Excluded:
- Touching the component (T02), tests (T03), or any provider code.
- Changing public component parameters/events.

## Steps

1. Add `Navigation/NavigationParams.cs`, `Navigation/NavigationDecision.cs`, and
   `Navigation/FileExplorerNavigationState.cs` under `src/MuddyFileExplorer`.
2. `FileExplorerNavigationState` holds: `_currentFolder` (string), `_currentItem`
   (`FileExplorerItem?`), `_lastFolderParam`, `_lastItemParam`, `_lastRefreshToken`,
   `_initialized`; exposes read-only `CurrentFolder` (string?) and `CurrentItem`
   (`FileExplorerItem?`). `FileExplorerItem` is a plain model record, so this adds no
   Blazor/provider coupling.
3. Implement `Synchronize(NavigationParams)`:
   - Resolve desired folder (item parent if `SelectedItemId` set and non-empty; else
     `SelectedFolderId`; else `InitialFolderId` on first render only).
   - Capture previous snapshots, update snapshots to the new values, set
     `_initialized`.
   - Return: first render → `Load(desired, SelectedItemId)`; `RefreshToken` changed →
     `ReloadCurrent(SelectedItemId)`; desired folder differs from previous param
     **and** from current → `Load(desired, SelectedItemId)`; `SelectedItemId` differs
     from previous **and** from current → `SelectItem(SelectedItemId)`; else `None`.
   - Use `StringComparison.Ordinal` equality throughout.
4. Implement `OnFolderLoaded(string?)` (sets current folder **and clears the current
   item**) and `OnItemSelected(FileExplorerItem?)` (sets current item). These are the
   ONLY mutators of ground truth.
5. Build the library: `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj`.

## Verification

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exits 0.
- `FileExplorerNavigationState` references no `Microsoft.AspNetCore.Components.*`,
  `MudBlazor`, or `IFileExplorerProvider` types (grep its usings).
- The class compiles standalone (it will be exercised by tests in T03).

---

# Execution

## Executor Notes
By: kilo @ 2026-07-02T19:42:30+02:00

Added `src/MuddyFileExplorer/Navigation/` with three files:
- `NavigationParams.cs` — record of the host param snapshot.
- `NavigationDecision.cs` — sealed-record hierarchy: `None`, `Load(folderId, selectItemId)`,
  `ReloadCurrent(selectItemId)`, `SelectItem(itemId)`.
- `FileExplorerNavigationState.cs` — owns ground-truth `CurrentFolder`/`CurrentItem`
  (item is the `FileExplorerItem` object), the param snapshots, and `Synchronize()`
  (compare-against-previous-snapshot-then-update), plus `OnFolderLoaded`/`OnItemSelected`.
  `ResolveDesiredFolder` lives here; `InitialFolderId` seeds first render only.

## Executor Verification
By: kilo @ 2026-07-02T19:42:30+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` → 0 errors, 0 warnings.
- `rg 'Microsoft\.AspNetCore|MudBlazor|IFileExplorerProvider' src/MuddyFileExplorer/Navigation/`
  → no matches (pure, no Blazor/provider deps).

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
