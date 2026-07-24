---
type: task
description: "Task 088-01 — Add CopyAsync + CanCopy, auto-rename sandbox move, remove ListMoveTargetsAsync"
status: reviewed
created: 2026-07-24T01:05:00+02:00
updated: 2026-07-24T02:40:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Add a real copy capability to the provider contract, make the sandbox move
auto-rename on conflict (so cut-paste can auto-rename), and remove the now-dead
`ListMoveTargetsAsync` — keeping the submodule building. The API change is
breaking for the external consumer, which is accepted (migrated in plan 089).

## Scope

Included:
- `src/MuddyFileExplorer/IFileExplorerProvider.cs`:
  - Add `CopyAsync` as a **normal interface member** (signature with `CancellationToken`).
  - **Remove** `ListMoveTargetsAsync`.
- `src/MuddyFileExplorer/FileExplorerItem.cs`: add `public bool CanCopy { get; init; } = true;`.
- `samples/.../SandboxFileExplorerProvider.cs`:
  - Implement `CopyAsync`: resolve source + destination, **validate the destination
    resolves to an existing directory** (clear failure otherwise), apply the
    `IsSameOrChild` circular guard (a folder cannot be copied into its own
    descendant), then copy a file (chunked stream copy) or recursively copy a
    directory. **Propagate the CancellationToken** through traversal and stream I/O.
  - Change `MoveAsync` so a name conflict auto-renames instead of failing.
  - Add a private shared helper `ResolveUniqueName(string parent, string fileName)`
    that returns the first free name using the `x (N)` scheme (`x (2).txt`,
    `x (3).txt`; no extension → `x (2)`), probing **both** `File.Exists` and
    `Directory.Exists`; used by both `MoveAsync` and `CopyAsync`.
  - Remove `ListMoveTargetsAsync`.
- `tests/MuddyFileExplorer.Tests/MuddyFileExplorerNavigationTests.cs`: update
  `RecordingFileExplorerProvider` to the new interface — add `CopyAsync` (recording
  inputs for later tests); remove `ListMoveTargetsAsync`.

Excluded:
- Component UI changes (T02).
- Copy/auto-rename unit tests (T03).
- Migrating the external consumer (plan 089).
- Any change to `FileExplorerFolder` (still used by breadcrumbs).

## Steps

1. Edit `IFileExplorerProvider.cs`: add `CopyAsync` as a normal interface member
   (with `CancellationToken`); remove `ListMoveTargetsAsync`.
2. Edit `FileExplorerItem.cs`: add `CanCopy` (default true).
3. In `SandboxFileExplorerProvider.cs`, add `ResolveUniqueName(parent, fileName)`:
   split base name and extension; starting at N=2, probe `"{base} ({N}){ext}"`
   until neither `File.Exists` nor `Directory.Exists` is true.
4. Update `MoveAsync`: on conflict, compute a unique name via the helper and move
   to it (keep the circular rejection and not-found failure).
5. Implement `CopyAsync` mirroring `MoveAsync`'s shape: validate the destination
   directory exists; circular guard via `IsSameOrChild`; if the resolved target
   name already exists, rename via `ResolveUniqueName`; then copy (file: chunked
   stream copy honoring the token like `UploadAsync`; directory: recursive copy of
   files and subdirectories, honoring the token).
6. Remove `ListMoveTargetsAsync` from the sandbox provider.
7. Update `RecordingFileExplorerProvider`: add `CopyAsync` (recording inputs);
   remove `ListMoveTargetsAsync`.
8. Build library, sample, and tests (tests build is subject to the pre-existing
   `NU1902` blocker — see T04).

## Verification

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exits 0.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` exits 0.
- `rg -n "ListMoveTargetsAsync" src samples tests` returns no matches.
- `rg -n "CanCopy" src/MuddyFileExplorer/FileExplorerItem.cs` returns a match.
- `rg -n "Task<FileExplorerOperationResult> CopyAsync" src/MuddyFileExplorer/IFileExplorerProvider.cs` returns a match.
- Manual code check: `MoveAsync` no longer returns the "Destination already
  contains an item with that name" failure; it auto-renames.
- Manual code check: `CopyAsync` checks destination-directory existence, calls
  `IsSameOrChild`, uses `ResolveUniqueName` on conflict, and passes the
  `CancellationToken` into traversal/stream I/O.

---

# Execution

## Executor Notes
By: kilo (glm-5.2) @ 2026-07-24T01:46:00+02:00

- Added `CopyAsync` to `IFileExplorerProvider` as a normal interface member and
  removed `ListMoveTargetsAsync`.
- Normalized `MoveAsync`/`CopyAsync` `destinationFolderId` to `string?` (consistent
  with the other folder-id params; needed because paste targets `_currentFolderId`,
  which is null at root — otherwise a nullability error under `TreatWarningsAsErrors`).
- Added `CanCopy` (default true) to `FileExplorerItem`.
- Sandbox: implemented `CopyAsync` (recursive directory copy via
  `CopyDirectoryAsync`, chunked `CopyFileAsync` honoring the CancellationToken,
  destination-directory validation, `IsSameOrChild` circular guard); changed
  `MoveAsync` to auto-rename on conflict; added `ResolveUniqueName` (probes both
  `File.Exists`/`Directory.Exists`) used by both; removed `ListMoveTargetsAsync`.
  Added a same-folder no-op guard to `MoveAsync` (`source == target`).
- Test stub: added `CopyAsync`/`MoveAsync` recording (`CopyCalls`/`MoveCalls`),
  removed `ListMoveTargetsAsync`.
- Note: the library did not build after this task alone — the component
  (`MuddyFileExplorer.razor.cs`) still referenced the removed member. That was
  resolved by T02 (which removed `MoveAsync`/`MoveSelectedAsync`); the combined
  build is green.

## Executor Verification
By: kilo (glm-5.2) @ 2026-07-24T01:46:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` -> 0 errors, 0 warnings.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` -> 0 errors, 0 warnings.
- `rg -n "ListMoveTargetsAsync" src samples tests` -> no matches (exit 1).
- `rg -n "CanCopy" src/MuddyFileExplorer/FileExplorerItem.cs` -> match at line 27.
- `rg -n "CopyAsync" src/MuddyFileExplorer/IFileExplorerProvider.cs` -> match at line 17.
- `MoveAsync` no longer returns the "Destination already contains…" failure; it
  auto-renames via `ResolveUniqueName` (manual code check).
- `CopyAsync` checks destination-directory existence, calls `IsSameOrChild`, uses
  `ResolveUniqueName` on conflict, and propagates the `CancellationToken`
  (manual code check).

## Reviewer Verification
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exited 0.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` exited 0.
- Reviewed the provider contract, sandbox copy/move behavior, and provider tests.

## Review Notes
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- Changes requested: default sample content is recreated after a cut/move during
  refresh because `EnsureSeedData` runs for each provider resolution/listing. See
  the implementation re-review for the required disposition.

## Executor Notes (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

- Finding 2: `SandboxSeedDataService.EnsureSeedData` now seeds only initial state
  via a marker file (`App_Data/.muddy-fileexplorer-seeded`, kept outside the
  sandbox so it never appears in listings). Later resolutions/listings skip
  seeding, so moved/deleted seed files are no longer resurrected. Deleting the
  sandbox folder clears the marker (treated as a reset) so seeding re-runs.
- Added provider test `Moved_seed_file_is_not_resurrected_on_refresh`.

## Executor Verification (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

- `dotnet test ... -p:TreatWarningsAsErrors=false` -> 27 passed, 0 failed
  (includes the new no-resurrect test).
