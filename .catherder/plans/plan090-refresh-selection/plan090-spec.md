---
type: plan-spec
description: "Plan 090 - preserve valid item selection across explorer refresh"
status: ready
created: 2026-08-01T11:57:37+02:00
updated: 2026-08-01T11:57:37+02:00
---
# Plan 090 Spec — Preserve Refresh Selection

## 0. Required Context

- `plan-task-standards`
- `src/MuddyFileExplorer/MuddyFileExplorer.razor(.cs)`
- `tests/MuddyFileExplorer.Tests/MuddyFileExplorerNavigationTests.cs`
- Parent integration: `../../../../../../.catherder/plans/plan147-editor-dirty-state-and-file-change-notifications/`

## 1. Goal

Refreshing the current folder keeps its valid current and selected items selected.

## 2. Context / Why

The explorer currently uses one folder-load path for both navigation and refresh. That
path clears `_currentItem` and `_selectedItems`; a host refresh for an unrelated file
therefore removes the visible selection even though the selected item still exists.

## 3. What We Want To Achieve (Outcomes)

- A refresh reloads the current listing and rehydrates current/selected items by their
  opaque IDs when they still exist.
- Navigating to a different folder still clears folder-local selection.
- A deleted selected item is removed naturally after refresh.
- The host needs no private-state workaround to restore selection.

## 4. Key Principles / Constraints

- Keep selection ownership inside MuddyFileExplorer.
- Distinguish refresh from navigation rather than adding host callbacks or timing logic.
- Rehydrate items from the new listing; do not retain stale item record instances.
- Preserve the existing controlled-folder navigation contract.

## 5. Out of Scope

- Parent application routing or filespace notification code.
- Selection persistence across browser reloads or different folders.
- Changing item IDs, provider APIs, or copy/cut semantics.

## 6. Implementation Notes

Use separate refresh and navigation paths around the common listing read. Refresh can
capture current and selected IDs, reload, then resolve those IDs from the new listing;
navigation intentionally resets that state. Keep callbacks consistent with the resulting
selection only.

## 7. Open Questions

1. Deleted selected items — *(resolved: do not retain them; rehydrate only IDs present
   in the refreshed listing.)*
2. Multiple selection — *(resolved: preserve every still-present selected ID, not only
   the current item.)*
3. Host involvement — *(resolved: none; the reusable component owns the refresh
   contract.)*
