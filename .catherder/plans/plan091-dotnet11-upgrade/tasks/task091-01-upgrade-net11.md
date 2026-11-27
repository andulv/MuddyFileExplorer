---
type: task
description: "Task 091-01 — target .NET 11 and adapt MuddyFileExplorer to current packages"
status: not-started
created: 2026-11-27T01:54:58+01:00
updated: 2026-11-27T01:54:58+01:00
---
## Required Context
- `nuget-manager`
- `plan-task-standards`
- `.agents/project.instructions.md`

## Objective

Move the component, sample, and tests to .NET 11 and resolve current ASP.NET/MudBlazor compatibility issues.

## Scope

Target framework and active .NET output paths in this repository, plus source/test changes required by the package update.

## Steps

1. Use SDK 11.0.100 on the upgrade branch.
2. Change active `net10.0` targets/paths to `net11.0`.
3. Restore with current package pins and adapt verified build/test breaks.
4. Build the complete solution and run tests, then commit with this task ID.

## Verification

- `dotnet build MuddyFileExplorer.slnx` exits 0.
- `dotnet test MuddyFileExplorer.slnx` exits 0.
- Active search finds no `net10.0` target/path hits.
- `git diff --check` exits 0.

---

# Execution

## Executor Notes

## Executor Verification

## Reviewer Verification

## Review Notes
