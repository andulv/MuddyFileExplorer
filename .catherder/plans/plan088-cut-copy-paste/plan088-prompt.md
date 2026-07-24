---
created: 2026-07-24T01:05:00+02:00
updated: 2026-07-24T01:05:00+02:00
---
# Plan 088 Prompt

## Original prompt

In our fileexplorer we dont have functionality for copying files or folders. We have functionality for move, but UX is quite horrible (we get drodownlist with all folders and subfolders in filespace to select as destination)
- I was thinking of more cut/copy/paste functionality, just like in windows explorer and similar
does that sound like a good idea?
Please look at existing code, and you can open sample application here: http://localhost:5022/sample-full-size

## Interpreted prompt

The MuddyFileExplorer component has no copy capability, and its only move UX is
poor: the Move action opens a dialog whose destination picker is a single
flat `MudSelect` populated by `ListMoveTargetsAsync` (every folder in the
filespace, recursively). On a real filespace that dropdown is unsearchable and
unusable. Replace the move action with a Windows-Explorer-style cut/copy/paste
model: an internal clipboard holds the selected items plus a cut/copy mode, the
user navigates to the destination with the existing breadcrumb/folder
navigation, then pastes. Copy must be added at the provider layer (it does not
exist today); cut reuses the existing move operation. Name conflicts on paste
are resolved by auto-rename for both cut and copy. Keyboard shortcuts are
deferred to a follow-up. The now-dead Move dialog and `ListMoveTargetsAsync`
API are removed.
