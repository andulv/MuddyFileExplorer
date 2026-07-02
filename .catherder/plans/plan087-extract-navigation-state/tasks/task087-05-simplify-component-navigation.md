---
type: task
description: "Task 087-05 — Replace navigation controller with a simple navigation request"
status: implemented
created: 2026-07-02T20:27:24+02:00
updated: 2026-07-02T20:54:30+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`
- `blazor-expert`

## Objective

Remove the controller/decision/params navigation architecture and replace it with
straightforward component-local state plus one nullable navigation request.

## Scope

Included:
- Delete `src/MuddyFileExplorer/Navigation/FileExplorerNavigationState.cs`.
- Delete `src/MuddyFileExplorer/Navigation/NavigationDecision.cs`.
- Delete `src/MuddyFileExplorer/Navigation/NavigationParams.cs`.
- Remove the `RefreshToken` parameter.
- Remove `InternalsVisibleTo` from `src/MuddyFileExplorer/MuddyFileExplorer.csproj`
  unless another test still needs it.
- Use simple component fields:
  - `_currentFolderId`
  - `_currentItem`
  - `_initialized`
  - `_navigationRequest`
- Add one private one-property type: `NavigationRequest(string? DestinationFolderId)`.
  `_navigationRequest == null` means no pending navigation. `DestinationFolderId ==
  null` means root.
- Rewrite `OnParametersSetAsync` directly. No controller, no decision object, no
  parameter snapshot record.

Excluded:
- Public parameter/event changes.
- CSS, multiselect, bulk-action, provider, or dialog changes.
- New abstraction layers.

## Steps

1. Remove the `Navigation/` files and all `_nav` usage.
2. Add the component-local fields listed in Scope.
3. Implement `OnParametersSetAsync` with this direct order:
   - return early if `Provider is null`;
   - first render: load `SelectedItemId` parent if present, else `SelectedFolderId`,
     else `InitialFolderId`, including `null` root;
   - later render with `SelectedItemId`: load its parent only if different from
     `_currentFolderId`;
   - later render with non-null `SelectedFolderId`: load it only if different from
     `_currentFolderId`;
   - process a pending navigation request, if any;
   - selected item: apply selection when it differs from `_currentItem?.Id`.
4. Implement `RefreshAsync`, `NavigateToFolderAsync`, and folder-opening by setting a
   navigation request and processing it.
5. Keep `LoadFolderAsync` as the only method that changes `_currentFolderId`; it must
   set `_currentFolderId` and clear `_currentItem` only after `Provider.ListFolderAsync`
   succeeds.
6. Keep item selection boring: `ApplyItemSelectionAsync`, `RowClickedAsync`, and
   `SelectItemByNameAsync` assign `_currentItem` directly and update selection/callbacks
   as needed.
7. Build the library.

## Verification

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exits 0.
- `rg -n "NavigationDecision|NavigationParams|FileExplorerNavigationState|\\b_nav\\b" src/MuddyFileExplorer`
  returns no matches.
- `rg -n "RefreshToken|lastItem|LastItem|lastFolder|LastFolder|lastRefresh|LastRefresh" src/MuddyFileExplorer`
  returns no matches.
- Manual code check: `OnParametersSetAsync` contains direct lifecycle logic, not a
  switch over command/decision types.
- Manual code check: failed `LoadFolderAsync` cannot change `_currentFolderId` or
  `_currentItem`.

---

# Execution

## Executor Notes
By: codex @ 2026-07-02T20:54:30+02:00

- Deleted the `Navigation/` controller, decision, and params files.
- Removed `RefreshToken` from `MuddyFileExplorer`.
- Removed `InternalsVisibleTo` from the library project.
- Replaced `_nav` with direct component fields: `_currentFolderId`, `_currentItem`,
  `_initialized`, and `_navigationRequest`.
- Added a private one-property `NavigationRequest` record.
- Reworked public navigation methods to request a folder and process the request.

## Executor Verification
By: codex @ 2026-07-02T20:54:30+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` -> 0 errors, 0 warnings.
- `rg -n "NavigationDecision|NavigationParams|FileExplorerNavigationState|\\b_nav\\b" src/MuddyFileExplorer` -> no matches.
- `rg -n "RefreshToken|lastItem|LastItem|lastFolder|LastFolder|lastRefresh|LastRefresh" src/MuddyFileExplorer` -> no matches.
- Manual code check: `OnParametersSetAsync` uses direct lifecycle logic, no decision switch.
- Manual code check: `_currentFolderId` and `_currentItem` change on the success path of
  `LoadFolderAsync`, not before the provider call.

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
