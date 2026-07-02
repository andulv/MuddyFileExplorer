---
type: plan-implementation
description: "Plan 087 - Simplify navigation state"
status: active
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T20:49:50+02:00
---
# Plan 087 Implementation — Simplify Navigation State

## 0. Required Context

- Spec: `plan087-spec.md`
- `plan-task-standards` skill (execution + verification rules)
- `submodules/MuddyFileExplorer/src/MuddyFileExplorer/MuddyFileExplorer.razor.cs`
- Current overbuilt implementation under `src/MuddyFileExplorer/Navigation/`
- Workspace central package management (parent `Directory.Packages.props` already pins
  xUnit / `Microsoft.NET.Test.Sdk`, used by sibling test projects)

## 1. Tasks

Allowed task statuses: not-started, in-progress, blocked, implemented, reviewed, completed.

| Status | Task |
|---|---|
| `implemented` | [Task P087-T01: Add pure navigation-state controller + decision/params types](tasks/task087-01-navigation-state-controller.md) |
| `implemented` | [Task P087-T02: Rewire MuddyFileExplorer to use the controller and drop scattered state fields](tasks/task087-02-rewire-component.md) |
| `implemented` | [Task P087-T03: Add MuddyFileExplorer.Tests project and controller unit tests](tasks/task087-03-tests-project.md) |
| `implemented` | [Task P087-T04: Build everything, run tests, manual verification](tasks/task087-04-build-and-verify.md) |
| `implemented` | [Task P087-T05: Replace navigation controller with a simple navigation request](tasks/task087-05-simplify-component-navigation.md) |
| `implemented` | [Task P087-T06: Replace controller tests with simplified behavior tests](tasks/task087-06-simplify-navigation-tests.md) |
| `in-progress` | [Task P087-T07: Cleanup and final verification](tasks/task087-07-cleanup-and-final-verification.md) |

## 2. Task Parallelism

- T01 is the foundation; T02 and T03 both depend on it.
- T02 (component rewire) and T03 (test project + tests) are independent of each other
  and may run in parallel once T01 is done.
- T04 (verification) runs last, after T02 and T03 are implemented.
- T05 supersedes the controller-based implementation from T01/T02.
- T06 depends on T05, because tests must target the simplified behavior.
- T07 runs last, after T05 and T06.

```
T01 ──► T02 ──► T04
  └────► T03 ──► T04

T04 ──► T05 ──► T06 ──► T07
```

## 3. Acceptance Criteria

- [ ] `NavigationDecision`, `NavigationParams`, and `FileExplorerNavigationState` are
      removed.
- [ ] `RefreshToken` is removed from `MuddyFileExplorer`.
- [ ] `MuddyFileExplorer` uses direct component-local state: current folder, current
      item, initialized flag, and one nullable `NavigationRequest`.
- [ ] There is no last-folder, last-item, or refresh-token tracking.
- [ ] `OnParametersSetAsync` is short, direct, and has no controller/decision/params
      object.
- [ ] `InitialFolderId` seeds only first render; rerenders do not reset internal
      navigation.
- [ ] `RefreshAsync` reloads current folder by setting a navigation request.
- [ ] Ground-truth writes happen only on the success path of `LoadFolderAsync`; a
      failed load leaves folder/item ground truth unchanged.
- [ ] Tests cover: first-render seeding (incl. `null` root and `InitialFolderId`);
      rerender after internal move; `RefreshAsync` reloads current; public root
      navigation; selected-item parent load/select; same selected item no-op.
- [ ] `dotnet build` of `src`, `samples`, and the new `tests` project all succeed.
- [ ] `dotnet test` of the new project passes.
- [ ] Manual sample checks pass: navigate into a subfolder; click an item (no root
      jump); create folder (stays in folder + selects new folder); create file;
      multiselect actions; refresh button; breadcrumb navigation.
- [ ] Intentional public API change is limited to removing `RefreshToken`.
