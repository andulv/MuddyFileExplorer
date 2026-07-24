---
type: plan-spec
description: "Plan 088 - Cut/copy/paste for MuddyFileExplorer"
status: ready
created: 2026-07-24T01:05:00+02:00
updated: 2026-07-24T01:35:00+02:00
---
# Plan 088 Spec — Cut/Copy/Paste for MuddyFileExplorer

## 0. Required Context

- `plan-task-standards` skill (method, roles, formats).
- `src/MuddyFileExplorer/IFileExplorerProvider.cs` — provider contract (move exists, copy does not).
- `src/MuddyFileExplorer/MuddyFileExplorer.razor.cs` — current `MoveAsync`/`MoveSelectedAsync`, `RowMenu`, selection-header menu, `AllowMove` parameter, `RowClassFunc` (returns a single class; reuse pattern for cut dim), `RunBulkOperationAsync` (returns `Task`, no aggregate result).
- `src/MuddyFileExplorer/MuddyFileExplorer.razor(.css)` — toolbar, row menu, selection menu; shell is a plain non-focusable `<div>`; grid row styles use `::deep`.
- `src/MuddyFileExplorer/FileExplorerMoveDialog.razor` — the dialog being removed.
- `src/MuddyFileExplorer/FileExplorerItem.cs` — item flags (`CanMove` reused for cut; add `CanCopy`).
- `samples/MuddyFileExplorer.Sample/Services/SandboxFileExplorerProvider.cs` — sample provider (`MoveAsync`, `IsSameOrChild` circular guard, `ListMoveTargetsAsync`).
- `tests/MuddyFileExplorer.Tests/MuddyFileExplorerNavigationTests.cs` — test conventions + `RecordingFileExplorerProvider` stub; the test project currently references only the RCL (`MuddyFileExplorer.Tests.csproj:26`).
- **External consumer (read-only, out of this plan's scope):** the parent workspace consumes this RCL —
  `src/CatHerder.Web/Services/CatHerderFileExplorerProvider.cs` implements `IFileExplorerProvider`
  (its own `ListMoveTargetsAsync`, `MoveAsync`) and
  `src/CatHerder.Web/Components/Shared/FileView/FilespaceView.razor:59` passes `AllowMove`.
  These break on this plan's API change **by design**; the consumer is migrated in companion plan 089.
- `.agents/project.instructions.md` — API boundaries: file-system ops stay behind `IFileExplorerProvider`; UI models use opaque IDs; no physical paths to the browser; scope is this project only.

## 1. Goal

Give MuddyFileExplorer a Windows-Explorer-style cut/copy/paste model so users can
copy and relocate files/folders by selecting, navigating to a destination, and
pasting — replacing the unusable flat-dropdown Move dialog and adding the missing
copy capability.

## 2. Context / Why

Two problems today:

1. **No copy.** `IFileExplorerProvider` has only `MoveAsync`. Duplicating a file
   or folder is impossible.
2. **Move UX is bad.** `MoveAsync`/`MoveSelectedAsync` call
   `Provider.ListMoveTargetsAsync()`, which in the sample returns *every* folder
   recursively (`SandboxFileExplorerProvider.cs`, `EnumerateDirectories(...,
   SearchOption.AllDirectories)`). That flat list is shown in one `MudSelect`
   (`FileExplorerMoveDialog.razor`). On a real filespace it is a giant,
   unsearchable dropdown.

Cut/copy/paste fixes both: the destination is reached with the existing, good
breadcrumb/folder navigation, so no folder-picker dialog is needed; and copy is
added at the provider boundary. The public API change is breaking for the existing
external consumer, which is accepted (the consumer is migrated afterwards in
plan 089). The submodule itself builds and tests independently.

## 3. What We Want To Achieve (Outcomes)

- A provider `CopyAsync(string itemId, string destinationFolderId, …)` added as a
  normal interface member that the sandbox provider implements (file + recursive
  folder copy).
- A component-internal clipboard (item set + cut/copy mode) that survives folder
  navigation.
- **Copy-paste** calls `CopyAsync` per clipboard item; the clipboard is kept so
  the same items can be pasted repeatedly.
- **Cut-paste** calls `MoveAsync` per clipboard item; the clipboard is pruned of
  successfully-pasted item ids and **cleared only when none remain** (failed items
  are retained, still dimmed, so they are retryable).
- **Name conflicts auto-rename** for both cut and copy (e.g. `x.txt` →
  `x (2).txt` → `x (3).txt`). Sandbox `MoveAsync` changes from fail → auto-rename.
- **Same-folder semantics (cut-only skip):** cutting an item into its own folder
  is a no-op; **copying** into the same folder runs and relies on auto-rename to
  produce a duplicate.
- Paste targets: the toolbar Paste button pastes into the current folder; a
  folder row offers "Paste into `<folder>`".
- Cut items are visually dimmed in the list (class composition + `::deep`).
- The Move menu item, "Move selected", `FileExplorerMoveDialog.razor`, and
  `ListMoveTargetsAsync` are removed.
- `AllowMove` is removed; `AllowCut` + `AllowCopy` (default true) replace it.
  `FileExplorerItem` gains `CanCopy` (default true); `CanMove` gates cut.
- Tests cover clipboard transitions, provider-call wiring, partial-failure
  clipboard pruning, the sandbox copy/auto-rename behavior, and the circular guard.
- The sample and existing navigation flows continue to work.

## 4. Key Principles / Constraints

- Provider is the security/storage boundary: copy + auto-rename + circular guard
  live behind `IFileExplorerProvider`. No physical paths reach the browser.
- **Breaking API change is accepted.** `CopyAsync` is a normal interface member;
  `ListMoveTargetsAsync` is removed; `AllowMove` is removed. The submodule builds
  and tests on its own; the external consumer is migrated in plan 089.
- Use an **internal** clipboard (opaque item IDs + mode), not the OS clipboard.
- Reuse `CanMove` to gate cut (cut is a move); add `CanCopy` for symmetry.
- Explorer-consistent semantics: copy keeps the clipboard; cut prunes succeeded
  ids and clears only when none remain; cutting without pasting changes nothing.
- Reuse the existing circular guard (`IsSameOrChild`) pattern for copy.
- Keep the component the sole owner of provider calls and UI.
- New/changed code targets the current stack (`net10.0`, central package
  management). Nested-project scope boundary: no edits outside the submodule
  root without explicit approval.

## 5. Out of Scope

- Migrating the external consumer (`CatHerder.Web`) — companion plan 089.
- Keyboard shortcuts, including **Esc-to-cancel a cut**, Ctrl+X/C/V, Ctrl+A —
  deferred to a follow-up plan. (Esc is dropped from this plan; a pending cut is
  safely inert until pasted and is replaced by any new cut/copy.)
- Drag-and-drop move/copy.
- Overwrite-vs-rename prompts; conflict resolution is auto-rename only.
- Changing `FileExplorerFolder` (still used by breadcrumbs/listings).
- Touch/mobile-specific affordances.

## 6. Implementation Notes

Direction only; tasks live in the implementation file.

- **Provider contract:** add `CopyAsync` as a normal interface member; **remove**
  `ListMoveTargetsAsync`; add `FileExplorerItem.CanCopy` (default true). Update
  the sandbox provider and the test recording provider so the submodule builds.
- **Sandbox provider:** implement `CopyAsync` (recursive directory copy via
  `Directory.EnumerateFiles`/`EnumerateDirectories`, chunked streaming file copy);
  **propagate the CancellationToken** through traversal and stream I/O; **validate
  the destination resolves to an existing directory** (clear failure otherwise);
  change `MoveAsync` to auto-rename on conflict; add a shared `ResolveUniqueName(parent,
  name)` helper that finds the next free `name (N)` / `name (N).ext` (probing both
  `File.Exists` and `Directory.Exists`, so file/dir name collisions are handled);
  apply the `IsSameOrChild` circular guard to copy; remove `ListMoveTargetsAsync`.
- **Rename scheme:** locale-neutral `x.txt` → `x (2).txt` → `x (3).txt`; no
  extension → `x (2)`.
- **Component clipboard:** a private `Clipboard` record holding `ClipboardMode`
  (`Copy`/`Cut`) and `IReadOnlyList<FileExplorerItem>`; fields `_clipboard` and a
  `_cutItemIds` set (mode == Cut) so `RowClassFunc` can dim. A new cut/copy
  replaces the clipboard.
- **Cut:** set clipboard mode=Cut. (Esc cancellation is out of scope.)
- **Paste:** obtain **per-item success** (extend `RunBulkOperationAsync` to return
  the succeeded item ids, or use a dedicated paste loop). Skip same-parent items
  **only in cut mode** (no-op); in copy mode, same-parent items still run. Call
  `CopyAsync` (copy mode) or `MoveAsync` (cut mode) with the target folder id. On
  cut, prune succeeded ids from the clipboard (clear when none remain; keep
  failed). On copy, keep the clipboard.
- **UI:** toolbar Paste button (enabled when clipboard non-empty and not busy);
  row-menu Cut/Copy (gated by `AllowCut`/`AllowCopy` and `CanMove`/`CanCopy`);
  selection-menu "Cut selected"/"Copy selected" (replace "Move selected"); folder
  row "Paste into `<folder>`"; status-bar hint showing clipboard state.
- **Parameters:** remove `AllowMove`; add `AllowCut` and `AllowCopy` (defaults true).
- **CSS:** compose the row classes in `RowClassFunc` (space-joined
  `muddy-file-explorer-row-current` + `muddy-file-explorer-row-cut`) and use a
  `::deep .muddy-file-explorer-row-cut` selector.

## 7. Open Questions

1. How should name conflicts be handled? (resolved: auto-rename for both cut and
   copy.)
2. What happens to the existing Move action? (resolved: remove its UI and the
   dialog; relocate via cut-paste only.)
3. Should `MoveAsync` keep failing on conflict, or auto-rename? (resolved: change
   to auto-rename — in the sandbox provider. The external provider's `MoveAsync`
   is migrated in 089.)
4. Keyboard shortcuts / Esc now or later? (resolved: defer all keyboard input,
   including Esc-cancel, to a follow-up plan.)
5. What to do with `ListMoveTargetsAsync` and the Move dialog? (resolved: delete
   both the Move dialog file and `ListMoveTargetsAsync`.)
6. Rename scheme? (resolved: locale-neutral `x (2).txt` numbering.)
7. Parameter design? (resolved: remove `AllowMove`; add `AllowCut` + `AllowCopy`
   (defaults true); add `FileExplorerItem.CanCopy`; reuse `CanMove` for cut.)
8. Does same-folder paste skip or duplicate? (resolved: cut into the item's own
   folder is a no-op; copy into the same folder runs and auto-renames to a
   duplicate. The skip rule is cut-only.)
9. Is the breaking API change acceptable? (resolved: yes — the user accepts it;
   the external consumer is migrated afterwards in plan 089. `CopyAsync` is a
   normal interface member; `ListMoveTargetsAsync` and `AllowMove` are removed.)
10. Cut clipboard behavior on partial bulk failure? (resolved: paste obtains
    per-item success; succeeded ids are pruned from the cut clipboard, failed ids
    are retained (still dimmed, retryable), and the clipboard clears only when
    none remain. Copy-paste retains the clipboard regardless.)
11. Is the test project able to test the sandbox provider? (resolved: add a
    ProjectReference from the test project to the sample project so
    `SandboxFileExplorerProvider` is reachable; in-test fake provider is the
    fallback. Verification includes restoring/building with the reference.)
12. Can the test build gate be met as-is? (resolved: no — `NU1902` (AngleSharp
    1.4.0 transitive via bunit + parent `TreatWarningsAsErrors=true`) fails
    restore today. It is a pre-existing, out-of-scope (parent config) blocker;
    the 088 test gates are conditional on it, with `dotnet test
    -p:TreatWarningsAsErrors=false` as interim verification.)
13. Is documentation in scope? (resolved: yes — add a documentation task (T05)
    to update the README provider-contract and feature sections.)
