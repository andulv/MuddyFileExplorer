---
type: task
description: "Task 088-02 — Replace Move with clipboard-based Cut/Copy/Paste in the component"
status: reviewed
created: 2026-07-24T01:05:00+02:00
updated: 2026-07-24T02:40:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Replace the Move feature in `MuddyFileExplorer` with a Windows-Explorer-style
cut/copy/paste model driven by an internal clipboard that survives navigation.

## Scope

Included:
- `src/MuddyFileExplorer/MuddyFileExplorer.razor.cs`:
  - **Remove** the `AllowMove` parameter; add `AllowCut` and
    `AllowCopy` (both default `true`). Effective cut permission = `AllowCut`.
  - Add a private clipboard model: an enum `ClipboardMode { Copy, Cut }` and a
    `Clipboard` record holding `Mode` + `IReadOnlyList<FileExplorerItem>`; fields
    `_clipboard` and a `_cutItemIds` set for dimming.
  - Add `CutAsync()`/`CopyAsync()` that capture `_selectedItems` (filtered by the
    effective cut/copy permission and `CanMove`/`CanCopy`) into the clipboard,
    replacing any existing one; cut also records the cut IDs.
  - Add `PasteAsync(string? targetFolderId)`:
    - Skip same-parent items **only in cut mode** (no-op). In copy mode,
      same-parent items still run (they duplicate via auto-rename).
    - Call `Provider.CopyAsync`/`Provider.MoveAsync` per item, obtaining
      **per-item success** (extend `RunBulkOperationAsync` to return the set of
      succeeded item ids, or run a dedicated paste loop).
    - On **cut**: prune succeeded ids from `_clipboard`/`_cutItemIds`; clear when
      none remain; keep failed ids (still dimmed). On **copy**: keep the clipboard.
  - Add `PasteIntoFolderAsync(FileExplorerItem folder)` for the folder-row action.
  - Update `RowClassFunc` to **compose** classes: space-join
    `muddy-file-explorer-row-current` and `muddy-file-explorer-row-cut` (the item
    id is in `_cutItemIds`).
  - Remove `MoveAsync(item)` and `MoveSelectedAsync`.
- `src/MuddyFileExplorer/MuddyFileExplorer.razor`:
  - Row menu: replace "Move" with "Cut" and "Copy" (icons
    `Icons.Material.Filled.ContentCut` / `ContentCopy`), gated by effective cut/copy
    permission and `CanMove`/`CanCopy`.
  - Selection ("checklist") header menu: replace "Move selected" with "Cut
    selected" and "Copy selected".
  - Add a toolbar **Paste** button (icon `Icons.Material.Filled.ContentPaste`),
    disabled when `_clipboard` is null or `_busy`; tooltip shows count + target.
  - Folder rows: add a "Paste into `<name>`" menu item (folder items only,
    disabled when clipboard empty).
  - Status bar: show a clipboard hint (e.g. `N cut` / `N copied`) next to
    `_operationText`.
- `src/MuddyFileExplorer/MuddyFileExplorer.razor.css`: add a **`::deep`** selector
  for `.muddy-file-explorer-row-cut { opacity: 0.5; }` (CSS isolation requires
  `::deep` to reach the MudDataGrid row markup).
- Delete `src/MuddyFileExplorer/FileExplorerMoveDialog.razor`.

Excluded:
- Keyboard input including Esc-cancel (deferred follow-up). No `@onkeydown`/JS key
  listener in this task.
- Provider changes (T01) and tests (T03).
- Removing or obsoleting `AllowMove`/`ListMoveTargetsAsync` is done in T01; the
  external consumer is migrated in plan 089.

## Steps

1. Remove `AllowMove`; add `AllowCut` and `AllowCopy`.
2. Add the clipboard model + `_clipboard`/`_cutItemIds` fields.
3. Implement `CutAsync`/`CopyAsync` (capture selection; replace existing clipboard).
4. Extend `RunBulkOperationAsync` (or add a paste loop) to expose per-item success.
5. Implement `PasteAsync`: cut-only same-parent skip; choose
   `Provider.CopyAsync`/`Provider.MoveAsync` by mode; prune/retain/clear the
   clipboard per the policy.
6. Implement `PasteIntoFolderAsync`.
7. Update `RowMenu` and the selection header menu: remove Move entries, add
   Cut/Copy entries and the folder "Paste into" entry.
8. Add the toolbar Paste button and the status-bar hint in the markup.
9. Update `RowClassFunc` to compose classes; add the `::deep` cut CSS.
10. Delete `FileExplorerMoveDialog.razor`; remove `MoveAsync`/`MoveSelectedAsync`
    and all dialog references.
11. Build the library and sample.

## Verification

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exits 0.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` exits 0.
- `rg -n "MoveSelected|FileExplorerMoveDialog|ListMoveTargetsAsync" src/MuddyFileExplorer`
  returns no matches (the provider is called as `Provider.MoveAsync`/`Provider.CopyAsync`,
  which is expected and not a removed method).
- `rg -n "AllowCut|AllowCopy" src/MuddyFileExplorer/MuddyFileExplorer.razor.cs` returns matches.
- `rg -n "AllowMove" src/MuddyFileExplorer/MuddyFileExplorer.razor.cs` returns no matches (removed).
- `rg -n "muddy-file-explorer-row-cut" src/MuddyFileExplorer` returns matches in
  `.razor.cs`, `.razor`, and `.razor.css` (with `::deep`).
- Manual code check: copy-paste keeps `_clipboard`; cut-paste prunes succeeded ids
  and retains failed; same-parent items are skipped **only** in cut mode.
- Manual code check: `FileExplorerMoveDialog.razor` no longer exists.

---

# Execution

## Executor Notes
By: kilo (glm-5.2) @ 2026-07-24T01:46:00+02:00

- Removed the `AllowMove` parameter; added `AllowCut` and `AllowCopy` (defaults true).
- Added clipboard model: `ClipboardMode` enum, `Clipboard` record, `_clipboard` and
  `_cutItemIds` fields.
- Implemented `CutAsync`/`CopyAsync` (per-item), `CutSelectedAsync`/`CopySelectedAsync`
  (selection), and a shared `CaptureClipboardAsync` (filters by `AllowCut`/`CanMove`
  or `AllowCopy`/`CanCopy`; replaces the clipboard).
- Implemented `PasteAsync()` (into current folder) and `PasteAsync(string? target)`
  (for the folder-row "Paste into"). Reuses `RunBulkOperationAsync`; captures
  per-item success. Cut-only same-parent skip. Cut prunes succeeded ids, retains
  failed ids (still dimmed), clears the clipboard when none remain; copy keeps the
  clipboard.
- Row menu: Cut/Copy + a directory-only "Paste into <name>" when the clipboard is
  non-empty. Selection menu: Cut/Copy selected (replaced Move selected). Toolbar:
  Paste button (disabled when no clipboard/busy). Status bar: clipboard hint.
- `RowClassFunc` now composes `muddy-file-explorer-row-current` + `muddy-file-explorer-row-cut`.
- Added `::deep .muddy-file-explorer-row-cut { opacity: 0.5; }`.
- Deleted `FileExplorerMoveDialog.razor`; removed `MoveAsync(item)` and `MoveSelectedAsync`.
- Esc-cancel left out (deferred to the keyboard-shortcuts follow-up), per spec.

## Executor Verification
By: kilo (glm-5.2) @ 2026-07-24T01:46:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` -> 0 errors, 0 warnings.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` -> 0 errors, 0 warnings.
- `rg -n "MoveSelected|FileExplorerMoveDialog" src/MuddyFileExplorer` -> no matches (exit 1).
- `rg -n "AllowCut|AllowCopy" src/MuddyFileExplorer/MuddyFileExplorer.razor.cs` -> matches (lines 69, 72, ...).
- `rg -n "AllowMove" src/MuddyFileExplorer/MuddyFileExplorer.razor.cs` -> no matches (exit 1).
- `rg -n "muddy-file-explorer-row-cut" src/MuddyFileExplorer` -> matches in `.razor.cs:395` and `.razor.css:149` (`::deep`).
- `dotnet test ... -p:TreatWarningsAsErrors=false` -> 8 passed, 0 failed (existing navigation tests intact; new tests are T03).

## Reviewer Verification
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- Reviewed cut/copy capture, paste dispatch, partial-failure pruning, row styling,
  and the rendered sample toolbar/menu state.

## Review Notes
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- Changes requested: paste does not re-check the clipboard mode against the
  current `AllowCut`/`AllowCopy` permission, an empty ineligible capture leaves
  the old clipboard active, and the required Paste tooltip is missing. See the
  implementation re-review.

## Executor Notes (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

Addressed re-review findings 1, 3, 4 plus the user's UI requests:
- Finding 1 (paste permission bypass): added `CanPaste` (mode-aware
  `AllowCut`/`AllowCopy`); toolbar Paste and the folder-row "Paste into" are gated
  on it; `PasteAsync` revalidates the mode allow-flag and per-item
  `CanMove`/`CanCopy` before dispatching.
- Finding 3 (empty cut/copy kept the old clipboard): `CaptureClipboardAsync` now
  clears `_clipboard`/`_cutItemIds`/`_clipboardItemIds` when no items are eligible.
- Finding 4 + user UI: Paste button shows a count `MudBadge` and is wrapped in a
  `MudTooltip` ("Paste N item(s) into <folder>" / "Clipboard is empty").
- User UI (visual indicators): added `_clipboardItemIds`; `RowClassFunc` emits
  `muddy-file-explorer-row-clipboard` (italic + secondary color) for any clipboard
  item and `muddy-file-explorer-row-cut` (strikethrough + dim) for cut items.

## Executor Verification (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` -> 0 errors, 0 warnings.
- `dotnet test ... -p:TreatWarningsAsErrors=false` -> 27 passed, 0 failed
  (includes new permission-bypass and empty-replace regression tests).
- Browser DOM check: a copied row carries only `muddy-file-explorer-row-clipboard`;
  a cut row carries both `...-clipboard` and `...-cut`; the Paste badge shows the
  count; non-clipboard rows carry neither class.
