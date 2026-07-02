---
type: plan-spec
description: "Plan 087 - Simplify MuddyFileExplorer navigation state"
status: ready
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T20:49:50+02:00
---
# Plan 087 Spec — Simplify Navigation State

## 0. Required Context

- `plan-task-standards` skill (method, roles, formats).
- `submodules/MuddyFileExplorer/src/MuddyFileExplorer/MuddyFileExplorer.razor.cs` — current navigation logic (`OnParametersSetAsync`, `LoadFolderAsync`, `ApplyItemSelectionAsync`, `RefreshAsync`, `NavigateToFolderAsync`, `NavigateToItemAsync`).
- `submodules/MuddyFileExplorer/.agents/project.instructions.md` — API boundaries (no physical paths to browser; host-specific concerns stay out of the RCL).

## 1. Goal

Make MuddyFileExplorer navigation simple enough to reason about directly. Remove
the `NavigationDecision`, `NavigationParams`, controller-style state object, and
`RefreshToken`. Keep current folder/item as component state and use one nullable
component-local navigation request to represent pending folder navigation.

## 2. Context / Why

The navigation diffing is the most bug-prone part of the component and has produced
two regressions in recent sessions:

1. After the param-driven refactor, the first render at root (`SelectedFolderId == null`
   vs `_currentFolderId == null`) skipped loading, showing "No files found".
2. On uncontrolled hosts (those that never bind `SelectedFolderId`, e.g. the sample),
   any parent re-render driven by a bound `EventCallback` (`CurrentItemChanged`,
   `OperationCompleted`) re-ran `OnParametersSetAsync`, saw `null != _currentFolderId`,
   and reset the explorer to root — surfacing as "creating a folder jumps back to root".

The first implementation extracted this into a controller with `NavigationDecision`,
`NavigationParams`, and six internal state fields. That moved the complexity instead
of reducing it, and it still missed an `InitialFolderId` case: an uncontrolled host
that starts from `InitialFolderId` can still be reset when later rerenders pass
`SelectedFolderId == null`.

The better target is a direct component-local lifecycle rule:

- first render always loads the initial desired folder, including root;
- later rerenders with no explicit method call do not reset navigation;
- imperative component methods request navigation directly;
- `SelectedItemId` loads/selects only what is needed.

## 3. What We Want To Achieve (Outcomes)

- Delete `NavigationDecision`, `NavigationParams`, and `FileExplorerNavigationState`.
- Delete `RefreshToken`.
- `MuddyFileExplorer` owns `_currentFolderId` and `_currentItem` directly.
- The only extra navigation bookkeeping is `_initialized` and
  `NavigationRequest? _navigationRequest`.
- `NavigationRequest` has one property: `DestinationFolderId`.
- No last-folder, last-item, or refresh-token tracking.
- `OnParametersSetAsync` is short and explicit: first render may request an initial
  folder; later renders may react to non-null selected folder/item parameters only
  when they differ from current state.
- Tests cover the simple behavior at the component boundary or through the smallest
  practical helper, not by preserving the controller abstraction.
- No change to public component parameters, events, or observable behavior.
- Existing sample and CatHerder `FileBrowser` flows continue to work unchanged.

## 4. Key Principles / Constraints

- Prefer obvious component-local state over abstraction. Do not add a controller,
  decision object, command object, or snapshot record for this.
- **Behavior-preserving**: controlled hosts (e.g. CatHerder `FileBrowser`, which binds
  `SelectedFolderId` and keeps it in sync) and uncontrolled hosts (e.g. the sample,
  which leaves `SelectedFolderId` null) must both behave exactly as today.
- Backward compatibility is not a priority. Remove public API that only exists to
  preserve the old parameter-driven refresh model.
- `InitialFolderId` may remain as first-render seed only.
- The component remains the sole place that touches the provider and the UI.
- New tests use the workspace's existing test stack and central package management;
  target framework `net10.0`. The nested-project scope boundary applies: no edits
  outside the submodule root without explicit approval.

## 5. Out of Scope

- Deprecating or removing `InitialFolderId`.
- Changing the responsive CSS / column logic, the multiselect actions, or the
  busy/callback isolation work done earlier.
- Refactoring provider- or dialog-level logic.
- Changing CatHerder `FileBrowser` (the consuming host) — it is only a verification
  target, not modified here.

## 6. Implementation Notes

Direction only; tasks live in the implementation file.

- Remove the navigation controller files and route `OnParametersSetAsync` directly.
- Suggested component fields:
  - `_currentFolderId`
  - `_currentItem`
  - `_initialized`
  - `_navigationRequest`
- `NavigationRequest` is a private one-property record/class. Null request means no
  pending navigation. A request with `DestinationFolderId == null` means navigate to
  root.
- Do not track last selected item or last selected folder. The current folder/item is
  enough.
- Treat `InitialFolderId` as first-render-only.
- Public methods (`RefreshAsync`, `NavigateToFolderAsync`, `NavigateToItemAsync`) set
  navigation requests directly.
- Ground-truth writes happen only on the success path of `LoadFolderAsync`, so a
  failed load never mutates folder/item ground truth.
- Keep helper methods local and boring: `GetItemParentFolder`, `ApplyItemSelectionAsync`,
  `LoadFolderAsync`.

## 7. Open Questions

1. Where should ground truth live — in the controller or the component? (resolved:
   component. The controller extraction was too complex for this behavior.)
2. Include a unit-test project now, or defer? (resolved: include now, but tests must
   not force an abstraction.)
3. Test stack and location? (resolved: xUnit, `tests/MuddyFileExplorer.Tests/`, target
   `net10.0`, added to `MuddyFileExplorer.slnx`; packages resolve via the workspace's
   central package management already used by sibling test projects.)
4. Decision type shape? (resolved: no decision type. Inline direct logic is clearer.)
5. Keep `InitialFolderId`? (resolved: yes, first-render seed only.)
6. Keep `RefreshToken`? (resolved: no. Parent refresh should call `RefreshAsync`.)
