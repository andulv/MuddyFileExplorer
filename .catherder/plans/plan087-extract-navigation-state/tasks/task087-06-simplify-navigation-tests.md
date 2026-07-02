---
type: task
description: "Task 087-06 — Replace controller tests with simplified behavior tests"
status: implemented
created: 2026-07-02T20:27:24+02:00
updated: 2026-07-02T20:57:48+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`
- `blazor-expert`

## Objective

Replace tests that preserve the removed controller abstraction with tests that protect
the simple navigation behavior.

## Scope

Included:
- Remove `FileExplorerNavigationStateTests`.
- Add tests for the simplified behavior. Prefer component-boundary tests with a fake
  provider over testing a new navigation abstraction.
- Keep using the existing test project under `tests/MuddyFileExplorer.Tests`.

Excluded:
- Reintroducing `NavigationDecision`, `NavigationParams`, controller tests, or a new
  snapshot/decision abstraction just to make testing easier.
- Browser automation.

## Steps

1. Delete the controller-specific test file or rewrite it completely.
2. Add a fake `IFileExplorerProvider` suitable for deterministic navigation tests.
3. Cover these cases:
   - first render loads root when all navigation params are null;
   - first render loads `InitialFolderId`;
   - rerender after internal navigation does not reset to root;
   - public `NavigateToFolderAsync(null)` loads root;
   - public `RefreshAsync()` reloads `_currentFolderId`;
   - `SelectedItemId` in another folder loads parent and selects item;
   - identical selected item does not cause redundant work.
4. Avoid testing private implementation details unless there is no practical component
   boundary. If a tiny helper is introduced only for tests, stop and reconsider; the
   goal is simpler code, not a new test seam.
5. Run tests.

## Verification

- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` passes.
- `rg -n "FileExplorerNavigationState|NavigationDecision|NavigationParams|RefreshToken" tests`
  returns no matches.
- Test names map to the behavior list in Steps.
- No new public component API was added for tests.

---

# Execution

## Executor Notes
By: codex @ 2026-07-02T20:57:48+02:00

- Deleted the controller-specific `FileExplorerNavigationStateTests`.
- Added bUnit component tests with a deterministic fake `IFileExplorerProvider`.
- Added `bunit` and direct `MudBlazor` test package references.
- Covered first root load, initial folder load, rerender after internal navigation,
  public root navigation, public refresh, selected-item parent loading, duplicate
  selected item rerender, and non-null selected folder loading.

## Executor Verification
By: codex @ 2026-07-02T20:57:48+02:00

- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` -> passed,
  8 total, 0 failed.
- `rg -n "FileExplorerNavigationState|NavigationDecision|NavigationParams|RefreshToken" tests src/MuddyFileExplorer`
  -> no matches.
- No public component API was added for tests.

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
