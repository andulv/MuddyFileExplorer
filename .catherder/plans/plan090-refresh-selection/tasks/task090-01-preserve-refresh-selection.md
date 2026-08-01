---
type: task
description: "Task 090-01 — separate refresh selection retention from navigation reset"
status: completed
created: 2026-08-01T11:57:37+02:00
updated: 2026-08-01T12:16:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`
- `blazor-expert`

Read:
- `../plan090-spec.md`
- `../plan090-implementation.md`
- `src/MuddyFileExplorer/MuddyFileExplorer.razor.cs`
- `tests/MuddyFileExplorer.Tests/MuddyFileExplorerNavigationTests.cs`

## Objective
Make `RefreshAsync` preserve valid current and selected items while folder navigation
continues to clear them.

## Scope
Included:
- Refactor common listing reload so refresh and navigation have explicit, separate
  selection semantics.
- Rehydrate captured opaque IDs from the new listing after refresh.
- Add one focused product-regression test for a selected item surviving a refresh, plus
  coverage that a missing item is removed if not already adequately covered.

Excluded:
- Parent application code, provider contract changes, and persistent selection.
- Host-specific callbacks or restoration code.

## Steps
1. Identify the common reload operation and current selection-reset location.
2. Split navigation reset from refresh retention without duplicating provider reads.
3. Rehydrate current and multiple selected IDs from the fresh listing.
4. Add behavioural tests and run the package build/test commands.

## Verification
- After `RefreshAsync`, a still-present current item and selected items remain selected.
- After navigation, prior-folder selections are cleared.
- If a selected item disappeared from the fresh listing, it is no longer selected.
- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exits 0.
- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` exits 0.

---

Everything above this line is the task specification. Everything below is the
execution record.

# Execution

## Executor Notes
By: pi @ 2026-08-01T12:14:00+02:00

Separated navigation's intentional selection reset from `RefreshAsync`. Refresh now
captures opaque current/selected IDs, reloads the listing, and resolves those IDs from
the new listing. Navigation still clears selection before loading its destination.

## Executor Verification
By: pi @ 2026-08-01T12:14:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj`: passed, 0 warnings
  and 0 errors.
- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj`: passed,
  29 tests, including the selected-item refresh regression.
- The standalone worktree temporarily linked the parent repository's
  `Directory.Packages.props` only for restore, then removed that link; no package or
  project configuration changed.

## Reviewer Verification
By: pi @ 2026-08-01T12:16:00+02:00

Accepted. The generic reload no longer owns selection reset; navigation does, while
refresh rehydrates only IDs present in the new listing. Re-ran package build (0
warnings/errors), the full MuddyFileExplorer suite (29 passed), plan validation (0
errors/warnings), and `git diff --check`.

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
