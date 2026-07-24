---
type: task
description: "Task 088-03 — Add clipboard, partial-failure, and copy/auto-rename tests"
status: reviewed
created: 2026-07-24T01:05:00+02:00
updated: 2026-07-24T02:40:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Add automated coverage for the new cut/copy/paste behavior: component clipboard
transitions and provider-call wiring (including partial-failure pruning and
same-folder semantics), plus sandbox provider copy recursion, auto-rename
numbering, and the circular guard.

## Scope

Included:
- Make `SandboxFileExplorerProvider` reachable from the test project: add a
  **ProjectReference from `tests/MuddyFileExplorer.Tests` to the sample project**
  (`samples/MuddyFileExplorer.Sample`). Documented fallback: an in-test fake
  provider that mimics the auto-rename contract if that reference pulls
  incompatible deps.
- Extend `tests/MuddyFileExplorer.Tests/` with a new test file (e.g.
  `MuddyFileExplorerClipboardTests.cs`) using the existing bUnit setup and a
  recording provider, covering:
  - Copy captures the current selection into the clipboard in copy mode.
  - Cut captures the selection in cut mode.
  - Toolbar paste into the current folder calls `Provider.CopyAsync` (copy mode)
    or `Provider.MoveAsync` (cut mode) with the current folder id and the item id(s).
  - "Paste into folder" passes that folder's id as the target.
  - Copy-paste keeps the clipboard (second paste calls the provider again); cut
    paste prunes succeeded ids and clears the clipboard only when none remain.
  - **Multi-item partial failure:** when one cut item fails, it stays in the
    clipboard (still dimmed) while succeeded items are removed.
  - **Same-folder semantics:** cut into the item's own folder is skipped (no
    provider call); copy into the same folder still calls `Provider.CopyAsync`.
  - A new cut/copy replaces the clipboard.
- Add sandbox-provider tests (xUnit, temp directory per test) for
  `SandboxFileExplorerProvider.CopyAsync`:
  - Copying a file duplicates it; source intact.
  - Copying a folder recursively copies nested files/subfolders.
  - Conflict auto-rename: copying `x.txt` into a folder containing `x.txt` yields
    `x (2).txt`; a second copy yields `x (3).txt`.
  - Circular guard: copying a folder into its own descendant fails with a
    non-success result and changes nothing.
  - `MoveAsync` now auto-renames on conflict instead of failing.

Excluded:
- Component UI markup/CSS assertions beyond what's needed to drive the actions.
- Keyboard-shortcut tests (shortcuts deferred).

## Steps

1. Add the sample ProjectReference to the test project; confirm it restores/builds
   (subject to the pre-existing `NU1902` blocker — verify with
   `-p:TreatWarningsAsErrors=false` if needed).
2. Add/extend a recording provider that records `CopyAsync`/`MoveAsync`
   (itemId, destinationFolderId) calls and lets tests assert them; include folders
   in the listing so paste-into-folder is testable.
3. Write the component clipboard tests listed above, invoking the paste entry
   points and asserting recorded provider calls and clipboard state.
4. Create a temp directory helper for provider tests; seed it with files/folders.
5. Write the sandbox `CopyAsync`/`MoveAsync` behavior tests.
6. Run the test project.

## Verification

- The test project restores/builds with the new sample ProjectReference (interim
  `-p:TreatWarningsAsErrors=false` acceptable due to the pre-existing `NU1902`).
- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj`
  exits 0 (interim `-p:TreatWarningsAsErrors=false` acceptable) with the new tests
  passing.
- The suite includes at least: copy-captures, cut-captures, paste-calls-copy,
  paste-calls-move, paste-into-folder-target, copy-keeps-clipboard,
  cut-prunes-and-clears, cut-partial-failure-retains-failed, same-folder-cut-skip,
  same-folder-copy-runs, new-cut-replaces-clipboard, provider-copy-recursion,
  provider-auto-rename-numbering, provider-copy-circular-guard, move-auto-renames.

---

# Execution

## Executor Notes
By: kilo (glm-5.2) @ 2026-07-24T01:55:00+02:00

- Added a ProjectReference from the test project to the sample project; added
  `Microsoft.Extensions.Logging.Abstractions` (centrally pinned) so the provider
  logger type resolves.
- Added `MuddyFileExplorerClipboardTests.cs` (10 tests) using a configurable
  recording provider (records Move/Copy calls; can mark items as failing). Covers
  copy/cut capture, paste→copy, paste→move (into root), paste-into-folder target,
  copy-keeps-clipboard, cut-prunes-and-clears, cut partial-failure retains the
  failed item, cut-into-own-folder no-op+clear, copy-into-own-folder still runs,
  and new-cut-replaces-clipboard.
- Added `SandboxFileExplorerProviderCopyTests.cs` (6 tests) using a temp sandbox
  root via a fake `IWebHostEnvironment` (sandbox root = ContentRoot/App_Data/
  FileExplorerSandbox, matching `SandboxSeedDataService`). Covers file copy +
  source retained, recursive folder copy, auto-rename numbering, copy-into-
  descendant circular rejection, copy-to-missing-destination failure, and move
  auto-rename on conflict.
- Exposed internal component hooks for testability: `ClipboardMode` enum,
  `CutAsync`/`CopyAsync`/`CutSelectedAsync`/`CopySelectedAsync`/`PasteAsync`,
  `CaptureClipboardForTestAsync`, `ClipboardItemCount`, `CurrentClipboardMode`,
  `IsCutItem`, `Items`; added `InternalsVisibleTo("MuddyFileExplorer.Tests")`.
- Found and fixed a real bug while testing: cut items skipped as same-folder
  no-ops were never marked succeeded, so they stayed in the clipboard forever.
  Fixed in T02's `PasteAsync` (skipped ids seed the succeeded set and are pruned).
- Note: the cut-into-current-folder paste is inherently same-folder-skipped, so
  the "paste→move" test pastes into root instead.

## Executor Verification
By: kilo (glm-5.2) @ 2026-07-24T01:55:00+02:00

- `dotnet test ... -p:TreatWarningsAsErrors=false` -> Failed: 0, Passed: 24, Total: 24
  (8 navigation + 10 clipboard + 6 provider).
- Only the pre-existing `NU1902` warning remains (documented blocker).

## Reviewer Verification
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj
  -p:TreatWarningsAsErrors=false` passed: 24 passed, 0 failed. `NU1902` remains
  the documented pre-existing warning.
- Reviewed clipboard and sandbox provider test coverage.

## Review Notes
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- Changes requested: add regressions for permission changes after clipboard
  capture and for a zero-eligible cut/copy replacing an existing clipboard.

## Executor Notes (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

- Added `Paste_respects_current_allow_flag_after_rerender` (cut captured, host
  re-renders with `AllowCut=false`, paste does not call the provider) and
  `Cut_with_no_eligible_items_clears_existing_clipboard`.
- Added the provider test `Moved_seed_file_is_not_resurrected_on_refresh`.

## Executor Verification (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

- `dotnet test ... -p:TreatWarningsAsErrors=false` -> 27 passed, 0 failed.
