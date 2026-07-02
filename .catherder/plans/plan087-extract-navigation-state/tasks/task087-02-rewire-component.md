---
type: task
description: "Task 087-02 — Rewire MuddyFileExplorer to use the controller and drop scattered state fields"
status: implemented
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T19:43:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Make `MuddyFileExplorer` a thin executor of the navigation controller: replace the
inline diffing in `OnParametersSetAsync` with a single `Synchronize` call + decision
switch, route ground-truth updates through the controller, and delete the now-redundant
state fields.

## Scope

Included:
- Instantiate `FileExplorerNavigationState` in the component.
- Rewrite `OnParametersSetAsync` to call `Synchronize` and execute the decision
  (`Load`/`ReloadCurrent`/`SelectItem`/`None`) via the existing
  `LoadFolderAsync(.., raiseChanged:false)` and `ApplyItemSelectionAsync(.., raiseChanged:false)`.
- Remove `_initialized`, `_appliedRefreshToken`, `_lastAppliedFolder`,
  `_lastAppliedItemId`, **and `_currentFolderId`/`_currentItem`** from the component.
- The controller is the sole owner/writer of ground truth:
  - In `LoadFolderAsync`, call `_nav.OnFolderLoaded(_listing.FolderId)` on the **success
    path only**, immediately after assigning `_listing`/`_currentFolderId`-equivalent
    state and before the `finally` (a failed load must not mutate ground truth).
    `OnFolderLoaded` clears the current item, so the explicit current-item clear moves
    out of the component.
  - Introduce one private component method that sets the current item (e.g.
    `SetCurrentItem(FileExplorerItem?, bool raiseChanged)` → `_nav.OnItemSelected(item)`
    + optional `CurrentItemChanged` raise) and route **every** current-item writer
    through it: `RowClickedAsync`, `SelectItemByNameAsync`, `ApplyItemSelectionAsync`.
    No component code may assign a current item directly.
- Replace all reads of `_currentFolderId`/`_currentItem` (breadcrumbs,
  `RefreshAsync`, `NavigateToFolderAsync`, `NavigateToItemAsync`, `SelectItemByNameAsync`,
  create/bulk operations, `RowClassFunc`) with `_nav.CurrentFolder` / `_nav.CurrentItem`.
- Delete the now-unused `ResolveDesiredFolder` private method from the component.

Excluded:
- Changing parameters, events, or observable behavior.
- Touching CSS, the multiselect menu, or provider/dialog logic.

## Steps

1. Add `private readonly FileExplorerNavigationState _nav = new();`.
2. Rewrite `OnParametersSetAsync` per the Objective (keep the early `Provider is null`
   guard).
3. Wire ground truth: success-path `OnFolderLoaded` in `LoadFolderAsync`, and the
   single `SetCurrentItem` setter used by all current-item writers.
4. Replace all `_currentFolderId`/`_currentItem` reads with `_nav.CurrentFolder`/
   `_nav.CurrentItem`; remove the two fields.
5. Remove the obsolete fields and `ResolveDesiredFolder`.
6. Build: `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj`.

## Verification

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` and
  `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj`
  both exit 0.
- Grep the component for `_initialized`, `_appliedRefreshToken`, `_lastAppliedFolder`,
  `_lastAppliedItemId`, `_currentFolderId`, `_currentItem`, and `ResolveDesiredFolder`
  → no matches.
- Grep the component for direct current-item assignment (`_currentItem =`) → no matches.
- Confirm `OnFolderLoaded` is called inside the `try` (success) block of
  `LoadFolderAsync`, not in/at the `finally`.
- Behavior unchanged: the diffing rules now live only in `FileExplorerNavigationState`.

---

# Execution

## Executor Notes
By: kilo @ 2026-07-02T19:43:00+02:00

- Added `private readonly FileExplorerNavigationState _nav = new();`.
- `OnParametersSetAsync` now builds a `NavigationParams` and switches on the
  `NavigationDecision` from `_nav.Synchronize`, executing `Load`/`ReloadCurrent`/`SelectItem`.
- Removed `_currentFolderId`, `_currentItem`, `_initialized`, `_appliedRefreshToken`,
  `_lastAppliedFolder`, `_lastAppliedItemId`, and `ResolveDesiredFolder`.
- `LoadFolderAsync` calls `_nav.OnFolderLoaded(_listing.FolderId)` on the success path
  (inside `try`, before `catch`/`finally`); the explicit current-item clear is gone
  (handled by `OnFolderLoaded`).
- Introduced `SelectItemAsync(item, raiseChanged)` (item + selection rebuild) and
  `SetCurrentItemAsync(item, raiseChanged)` (item only, no selection change) — both the
  sole current-item writers via `_nav.OnItemSelected`. `ApplyItemSelectionAsync`,
  `SelectItemByNameAsync`, and `RowClickedAsync` route through them.
- All `_currentFolderId`/`_currentItem` reads → `_nav.CurrentFolder`/`_nav.CurrentItem`
  (incl. `RefreshAsync`, `NavigateToItemAsync`, create/upload lambdas, `RowClassFunc`,
  `CurrentFolderChanged` callback).

## Executor Verification
By: kilo @ 2026-07-02T19:43:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` → 0/0.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` → 0/0.
- Grep for `_initialized`, `_appliedRefreshToken`, `_lastAppliedFolder`, `_lastAppliedItemId`,
  `_currentFolderId`, `_currentItem`, `ResolveDesiredFolder` → no matches.
- Grep for `_currentItem =` → no matches.
- `OnFolderLoaded` located inside the `try` block (line 295), not in `catch`/`finally`.

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
