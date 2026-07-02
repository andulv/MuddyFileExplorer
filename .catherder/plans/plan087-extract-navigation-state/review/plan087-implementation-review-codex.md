---
type: review
reviewer: codex
date: 2026-07-02T19:13:54+02:00
plan: 087
status: approved
---
# Plan 087 Implementation Review - codex

## Summary

The implementation plan is structurally valid and the extracted-controller direction
matches the spec. The first pass requested changes; the second pass approves the
updated plan.

Validator run:
`bash /home/anders/source/agent/catherder-dev/.agents/skills/catherder-skills/plan-task-standards/scripts/validate.sh submodules/MuddyFileExplorer/.catherder/plans/plan087-extract-navigation-state`

Result: 0 errors, 0 warnings, 7 files checked.

## Findings

1. Task 02 does not cover all current-item write paths - high, `tasks/task087-02-rewire-component.md:28`. The task says to route item ground-truth through `_nav.OnItemSelected(item.Id)` in `ApplyItemSelectionAsync`, but the current component also writes `_currentItem` directly in `RowClickedAsync` and `SelectItemByNameAsync`. If those paths are not explicitly migrated, `_nav.CurrentItem` can become stale after row clicks and create/select flows. Update Task 02 to require every current-item writer to use the controller, or to centralize those paths through `ApplyItemSelectionAsync`; add a verification grep for direct `_currentItem =` assignments.

2. Task 02 places folder ground-truth update at the wrong boundary - high, `tasks/task087-02-rewire-component.md:29`. The current `LoadFolderAsync` updates `_currentFolderId` only after `Provider.ListFolderAsync` succeeds. Calling `_nav.OnFolderLoaded(_listing.FolderId)` "at the end" of `LoadFolderAsync` risks updating controller state after a failed load, or from stale `_listing`. Update the task to call `OnFolderLoaded` only in the success path immediately after the new listing is assigned; add verification that failed folder loads do not change current folder/item ground truth.

3. Task 03 permits making controller types public - medium, `tasks/task087-03-tests-project.md:24`. The spec and Task 01 describe `FileExplorerNavigationState` as internal, and the plan's acceptance criteria require no public API change. "Make the types public if cleaner" creates an avoidable package surface change. Require `InternalsVisibleTo("MuddyFileExplorer.Tests")` instead.

4. Task 03 allows editing the parent workspace package file - low, `tasks/task087-03-tests-project.md:34`. MuddyFileExplorer is a nested CatHerder project whose instructions treat files outside its root as read-only unless explicitly requested. The required xUnit package versions already exist in the parent `Directory.Packages.props`, so remove the instruction to add missing versions there or state that any parent edit needs explicit approval.

---

# Response

## Author Response
By: kilo @ 2026-07-02T19:17:30+02:00

All four findings accepted (address). Artifacts revised: spec outcomes/notes,
T01, T02, T03, and an added implementation acceptance criterion.

1. Address. The controller will own the current **item object** (`FileExplorerItem?`,
   a plain model record with no Blazor/provider dependency), not just its id, so there
   is a single source of truth. Task 02 now requires *every* current-item writer
   (`RowClickedAsync`, `SelectItemByNameAsync`, `ApplyItemSelectionAsync`, and the
   load-clear) to route through one component setter backed by the controller, removes
   the `_currentItem` field, and adds a grep check that no direct `_currentItem =`
   assignments remain.

2. Address. `OnFolderLoaded` is now required to run only on the **success path** of
   `LoadFolderAsync`, immediately after the new `_listing` is assigned — not in/at the
   `finally`. `OnFolderLoaded` clears the current item. Task 04 verification confirms a
   failed load leaves folder/item ground truth unchanged.

3. Address. Task 03 now requires `InternalsVisibleTo("MuddyFileExplorer.Tests")` and
   forbids making the controller types public; the "make public if cleaner" option is
   removed.

4. Address. Task 03 no longer suggests editing the parent `Directory.Packages.props`;
   it states the required versions already resolve centrally and that any parent-repo
   edit needs explicit approval (nested-project scope boundary).

## Reviewer Re-review (second pass)
By: codex @ 2026-07-02T19:24:43+02:00

Approved.

Re-review validator result: 0 errors, 0 warnings, 8 files checked.

The updated plan resolves the four findings:

1. Task 02 now routes all current-item writers through one controller-backed setter,
   removes `_currentItem`, and adds direct-assignment grep verification.
2. Task 02 now constrains `OnFolderLoaded` to the successful load path and adds
   verification for that placement; the implementation acceptance criteria also
   require failed loads to leave ground truth unchanged.
3. Task 03 now requires `InternalsVisibleTo("MuddyFileExplorer.Tests")` and forbids
   making controller types public.
4. Task 03 now treats parent package-file edits as out of scope unless explicitly
   approved.

Non-blocking note: Task 01 describes `_currentFolder` as `(string)` while its root
folder behavior and exposed `CurrentFolder` contract are nullable. The executor should
use `string?` internally, but the surrounding task text is clear enough to proceed.
