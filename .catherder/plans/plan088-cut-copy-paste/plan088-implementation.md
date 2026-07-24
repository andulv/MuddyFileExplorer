---
type: plan-implementation
description: "Plan 088 - Cut/copy/paste for MuddyFileExplorer"
status: active
created: 2026-07-24T01:05:00+02:00
updated: 2026-07-24T02:40:00+02:00
---
# Plan 088 Implementation — Cut/Copy/Paste for MuddyFileExplorer

## 0. Required Context

- Spec: `plan088-spec.md`
- `plan-task-standards` skill (execution + verification rules)
- `src/MuddyFileExplorer/IFileExplorerProvider.cs`, `FileExplorerItem.cs`,
  `FileExplorerMoveDialog.razor`, `MuddyFileExplorer.razor(.cs/.css)`
- `samples/MuddyFileExplorer.Sample/Services/SandboxFileExplorerProvider.cs`
- `tests/MuddyFileExplorer.Tests/MuddyFileExplorerNavigationTests.cs`
  (`RecordingFileExplorerProvider` must keep implementing the interface)
- Companion plan: `plan089-migrate-external-consumer/` — migrates the external
  consumer after this plan's breaking API change. Out of scope here.

## 1. Tasks

Allowed task statuses: not-started, in-progress, blocked, implemented, reviewed, completed.

| Status | Task |
|---|---|
| `reviewed` | [Task P088-T01: Add CopyAsync + CanCopy, auto-rename sandbox move, remove ListMoveTargetsAsync](tasks/task088-01-provider-copy-and-rename.md) |
| `reviewed` | [Task P088-T02: Replace Move with clipboard-based Cut/Copy/Paste in the component](tasks/task088-02-component-clipboard.md) |
| `reviewed` | [Task P088-T03: Add clipboard, partial-failure, and copy/auto-rename tests](tasks/task088-03-tests.md) |
| `reviewed` | [Task P088-T04: Build everything, run tests, and manual verification](tasks/task088-04-build-and-verify.md) |
| `reviewed` | [Task P088-T05: Update README documentation](tasks/task088-05-documentation.md) |

## 2. Task Parallelism

- T01 is the foundation (interface change). The submodule builds only when all
  in-submodule implementors match, so T01 updates the interface plus the sandbox
  provider and the test stub together. (The external consumer is out of scope and
  breaks by design; migrated in 089.)
- T02 depends on T01 (needs `CopyAsync` and `CanCopy`).
- T03 depends on T01 (sandbox provider copy/auto-rename tests) and T02 (component
  clipboard wiring tests).
- T05 (docs) depends on T01 and T02 (it documents their public API).
- T04 runs last, after T01–T03 (and ideally T05).

```
T01 ──► T02 ──► T03 ──► T04
  └────► T05 ──► T04
```

## 3. Acceptance Criteria

- [ ] `IFileExplorerProvider` declares `CopyAsync` (normal member) and no longer
      declares `ListMoveTargetsAsync`.
- [ ] `FileExplorerItem` has `CanCopy` (default `true`); `CanMove` still gates cut.
- [ ] Sandbox `CopyAsync` recursively copies folders and copies files into the
      destination, **propagating the CancellationToken**, **validating the
      destination is an existing directory**, and applying the circular
      (`IsSameOrChild`) guard.
- [ ] Both sandbox `MoveAsync` and `CopyAsync` auto-rename on name conflict using
      the `x (N)` scheme (probing both `File.Exists` and `Directory.Exists`) and
      never silently overwrite.
- [ ] The component holds an internal clipboard (items + cut/copy mode) that
      survives folder navigation.
- [ ] Copy-paste keeps the clipboard (repeatable); cut-paste **prunes succeeded
      item ids, retains failed ids (still dimmed), and clears the clipboard only
      when none remain**; cut without pasting changes nothing.
- [ ] Same-folder paste: cut is a no-op (skipped); **copy runs and auto-renames**
      to a duplicate. The same-parent skip rule is cut-only.
- [ ] Toolbar Paste pastes into the current folder; a folder row offers "Paste into
      `<folder>`".
- [ ] Cut items are visually dimmed via composed row classes + a `::deep` selector.
- [ ] `AllowMove` is removed; `AllowCut` and `AllowCopy` (default true) replace it.
- [ ] The Move menu item, "Move selected", `FileExplorerMoveDialog.razor`, and
      `ListMoveTargetsAsync` are removed.
- [ ] Tests cover clipboard mode transitions, provider call wiring
      (cut→`MoveAsync`, copy→`CopyAsync`, correct destination/target), cut-only
      same-parent skip, copy same-folder duplicate, multi-item partial-failure
      clipboard pruning, sandbox `CopyAsync` recursion + auto-rename numbering,
      and the copy circular guard.
- [ ] `dotnet build` of `src` and `samples` succeeds (the submodule is independent;
      the external consumer breaking is expected and tracked in 089).
- [ ] Tests build and pass, contingent on the pre-existing `NU1902` blocker
      (interim: `dotnet test -p:TreatWarningsAsErrors=false`); see open question 12.
- [ ] Manual sample checks pass: copy a file then paste (duplicate, source intact);
      copy a folder and paste; cut a file, navigate, paste (moves, source gone);
      paste into the same folder (copy duplicates `x (2).txt`, cut no-ops); paste
      into a subfolder via its row menu; partial-failure leaves failed cut items
      dimmed; new cut/copy replaces the clipboard.
