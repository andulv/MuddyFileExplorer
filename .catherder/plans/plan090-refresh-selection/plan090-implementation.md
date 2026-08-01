---
type: plan-implementation
description: "Plan 090 - preserve valid item selection across explorer refresh"
status: completed
created: 2026-08-01T11:57:37+02:00
updated: 2026-08-01T12:16:00+02:00
---
# Plan 090 Implementation — Preserve Refresh Selection

## 0. Required Context

- Spec: `plan090-spec.md`
- `plan-task-standards`
- `src/MuddyFileExplorer/MuddyFileExplorer.razor.cs`
- `tests/MuddyFileExplorer.Tests/MuddyFileExplorerNavigationTests.cs`

## 1. Tasks

Allowed task statuses: not-started, in-progress, blocked, implemented, reviewed, completed.

| Status | Task |
|---|---|
| `completed` | [Task P090-T01: separate refresh selection retention from navigation reset](tasks/task090-01-preserve-refresh-selection.md) |

## 2. Task Parallelism

T01 is the only task. It must be reviewed and published before parent Plan 147 task
T07 updates the CatHerder submodule pin.

## 3. Acceptance Criteria

- [x] Refresh preserves current and selected items that remain in the refreshed listing.
- [x] Navigation to another folder resets selection; a deleted item is not retained.
- [x] Component tests cover the sibling-change regression through the public refresh API.
- [x] `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` and
  `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` exit 0.
