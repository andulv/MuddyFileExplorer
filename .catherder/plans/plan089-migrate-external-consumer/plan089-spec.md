---
type: plan-spec
description: "Plan 089 - Migrate the external MuddyFileExplorer consumer to the cut/copy/paste API"
status: draft
created: 2026-07-24T01:20:00+02:00
updated: 2026-07-24T01:35:00+02:00
---
# Plan 089 Spec — Migrate External Consumer to Cut/Copy/Paste API

## 0. Required Context

- `plan-task-standards` skill (method, roles, formats).
- Plan 088 (cut/copy/paste, **breaking**): added `CopyAsync` as a required
  interface member; removed `ListMoveTargetsAsync`; removed `AllowMove` in favor of
  `AllowCut`/`AllowCopy`.
- `src/CatHerder.Web/Services/CatHerderFileExplorerProvider.cs:19,69,127` — external
  provider implementing `IFileExplorerProvider` (its own `ListMoveTargetsAsync`,
  `MoveAsync`); it no longer compiles until it implements `CopyAsync` and drops
  `ListMoveTargetsAsync`.
- `src/CatHerder.Web/Components/Shared/FileView/FilespaceView.razor:49-61` — passes
  the now-removed `AllowMove`; must switch to `AllowCut`/`AllowCopy`.
- Scope boundary: this plan edits files **outside** the MuddyFileExplorer submodule
  and requires explicit user approval before execution.

## 1. Goal

Make the parent workspace's MuddyFileExplorer consumer compile against and fully
use the new cut/copy/paste provider contract from plan 088.

## 2. Context / Why

Plan 088 deliberately broke the provider/component API (user-accepted). The
external provider still lacks a real `CopyAsync` (won't compile), still has an
orphaned `ListMoveTargetsAsync`, still uses fail-on-conflict move, and
`FilespaceView` still references the removed `AllowMove`. This plan completes the
migration so the parent builds and copy/paste works there.

## 3. What We Want To Achieve (Outcomes)

- `CatHerderFileExplorerProvider` implements `CopyAsync` with a real recursive
  file/folder copy that propagates the cancellation token, validates the
  destination, applies the circular guard, and auto-renames on conflict (mirroring
  the sandbox provider in 088).
- `CatHerderFileExplorerProvider.MoveAsync` adopts auto-rename on conflict.
- `CatHerderFileExplorerProvider.ListMoveTargetsAsync` is removed.
- `FilespaceView` switches from `AllowMove` to `AllowCut`/`AllowCopy`, gating
  paste appropriately for read-only spaces.
- The parent workspace builds and its existing flows continue to work (with the
  move→cut/copy/paste UX shift).

## 4. Key Principles / Constraints

- Provider remains the security/storage boundary; copy/auto-rename/circular guard
  live behind the provider, consistent with the 088 sandbox implementation.
- Behavior-preserving for end users except the intentional move→cut/copy/paste UX
  shift already agreed in plan 088.
- Out-of-submodule edits require explicit approval.

## 5. Out of Scope

- New cut/copy/paste component behavior (done in 088).
- Keyboard shortcuts (separate follow-up).
- Changing `FileExplorerFolder`.

## 6. Implementation Notes

Direction only; tasks live in the implementation file.

- Mirror the sandbox provider's `ResolveUniqueName` + recursive copy in the
  external provider, adapting to its backing store (`FileBrowserService`).
- For `FilespaceView`, map read-only spaces to `AllowCut=false`/`AllowCopy=false`
  (or per writability) so a read-only space cannot mutate via paste.

## 7. Open Questions

1. Where does the external provider's storage live, and can copy reuse existing
   primitives? (resolved at execution: adapt to `FileBrowserService` in
   `CatHerderFileExplorerProvider.cs`.)
2. Read-only semantics for copy in `FilespaceView`? (resolved: copy is a write,
   so gate on writability like cut.)
3. Approve editing outside the submodule? (open until the user explicitly approves
   this plan's execution.)
