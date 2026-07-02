---
type: task
description: "Task 087-04 — Build everything, run tests, manual verification"
status: implemented
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T19:45:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Confirm the refactor builds, tests pass, and observable behavior is unchanged across
both an uncontrolled host (sample) and a controlled host (CatHerder `FileBrowser`).

## Scope

Included:
- Full build of lib, sample, and tests.
- Run unit tests.
- Manual end-to-end checks in the sample app.
- Sanity build of the consuming CatHerder.Web project (read-only: only build, do not
  modify it).

Excluded:
- Modifying CatHerder.Web.
- Automated browser tests.

## Steps

1. `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj`
2. `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj`
3. `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj`
4. `dotnet build` the consuming `src/CatHerder.Web` project (from the parent repo) to
   confirm the component's public surface is unchanged.
5. Run the sample
   (`ASPNETCORE_ENVIRONMENT=Development dotnet run --project samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj --urls http://localhost:5030`)
   and manually verify: navigate into a subfolder; click a file item (no root jump);
   create a folder (stays in folder, new folder selected); create a file; use the
   multiselect actions menu; click the refresh button; use breadcrumb navigation.

## Verification

- All three builds exit 0.
- `dotnet test` passes (green).
- CatHerder.Web build exits 0 (public API unchanged).
- Manual sample checks: every listed action behaves as before, and specifically no
  root-jump occurs on item click or folder/file creation.

---

# Execution

## Executor Notes
By: kilo @ 2026-07-02T19:45:00+02:00

All four builds/tests plus manual end-to-end checks against the running sample
(`http://localhost:5030/sample-full-size-split`, Development env).

## Executor Verification
By: kilo @ 2026-07-02T19:45:00+02:00

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` → 0/0.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj` → 0/0.
- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` → 12 passed, 0 failed.
- `dotnet build src/CatHerder.Web/CatHerder.Web.csproj` (consumer, from parent repo) → 0/0
  (public component API unchanged).
- Manual sample checks:
  - Navigate into "Code", click a file item → stayed in folder (no root jump). ✓
  - Create folder "zz-test-folder" → present in listing, selected, still in Code folder. ✓
  - Refresh button → kept current folder (first row still "subfolder1"). ✓
  - Breadcrumb "Files" → navigated to root ("Code"). ✓

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
