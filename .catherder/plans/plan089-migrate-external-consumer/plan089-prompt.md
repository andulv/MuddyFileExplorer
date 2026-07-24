---
created: 2026-07-24T01:20:00+02:00
updated: 2026-07-24T01:35:00+02:00
---
# Plan 089 Prompt

## Original prompt

(Derived from plan 088 review finding 2 — plan 088 makes a breaking API change
that the user has accepted; the existing external consumer is migrated in this
follow-up.)

## Interpreted prompt

Plan 088 adds cut/copy/paste to MuddyFileExplorer with a **breaking** API change:
`CopyAsync` is a required interface member, `ListMoveTargetsAsync` is removed, and
`AllowMove` is replaced by `AllowCut`/`AllowCopy`. The parent workspace consumes
the RCL via `src/CatHerder.Web/Services/CatHerderFileExplorerProvider.cs`
(implements `IFileExplorerProvider`) and
`src/CatHerder.Web/Components/Shared/FileView/FilespaceView.razor` (passed
`AllowMove`), both of which no longer compile. This plan migrates those consumers:
implement a real `CopyAsync` (recursive copy + auto-rename) and an auto-rename
`MoveAsync` in the external provider, remove its orphaned `ListMoveTargetsAsync`,
and switch `FilespaceView` to `AllowCut`/`AllowCopy`. This plan edits files
outside the MuddyFileExplorer submodule and requires explicit approval before
execution.
