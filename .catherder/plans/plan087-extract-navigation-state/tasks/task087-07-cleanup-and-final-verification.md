---
type: task
description: "Task 087-07 — Cleanup and final verification"
status: in-progress
created: 2026-07-02T20:27:24+02:00
updated: 2026-07-02T20:59:35+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Confirm the simplified implementation is stable, builds, and leaves no stale
controller artifacts.

## Scope

Included:
- Builds for library, sample, tests, and consuming CatHerder.Web.
- Unit tests.
- Plan validation.
- Manual sample checks focused on the known root-reset regressions.
- Cleanup of generated test output from the worktree if it is not ignored.

Excluded:
- Feature work.
- CSS/multiselect changes unrelated to navigation simplification.

## Steps

1. Run package build.
2. Run sample build.
3. Run unit tests.
4. Run consuming CatHerder.Web build from the parent repo.
5. Run CatHerder plan validation.
6. Run stale-artifact searches for removed controller names and generated test output.
7. Manually verify the sample:
   - first load at root shows files;
   - first load with `InitialFolderId` shows that folder;
   - navigate internally, then trigger parent rerender by clicking an item or creating
     a file/folder: no root jump;
   - refresh stays in the current folder;
   - breadcrumb to root still works.

## Verification

- `dotnet build src/MuddyFileExplorer/MuddyFileExplorer.csproj` exits 0.
- `dotnet build samples/MuddyFileExplorer.Sample/MuddyFileExplorer.Sample.csproj`
  exits 0.
- `dotnet test tests/MuddyFileExplorer.Tests/MuddyFileExplorer.Tests.csproj` passes.
- From parent repo:
  `dotnet build src/CatHerder.Web/CatHerder.Web.csproj` exits 0.
- From this repo:
  `bash /home/anders/source/agent/catherder-dev/.agents/skills/catherder-skills/plan-task-standards/scripts/validate.sh .catherder/plans/plan087-extract-navigation-state`
  exits 0.
- `rg -n "NavigationDecision|NavigationParams|FileExplorerNavigationState|\\b_nav\\b" src tests`
  returns no matches.
- `rg -n "RefreshToken" src/MuddyFileExplorer tests/MuddyFileExplorer.Tests`
  returns no matches.
- Manual sample checks above pass.

---

# Execution

## Executor Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Executor Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Reviewer Verification
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>

## Review Notes
By: <agent/model-or-unknown> @ <YYYY-MM-DDTHH:MM:SS+HH:MM>
