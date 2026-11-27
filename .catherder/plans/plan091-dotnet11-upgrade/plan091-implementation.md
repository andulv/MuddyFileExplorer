---
type: plan-implementation
description: "Plan 091 - execute the MuddyFileExplorer .NET 11 upgrade"
status: active
created: 2026-11-27T01:54:58+01:00
updated: 2026-11-27T02:52:00+01:00
---
# Plan 091 Implementation — .NET 11 Upgrade

## 0. Required Context

- Spec: `plan091-spec.md`
- `plan-task-standards`
- `nuget-manager`

## 1. Tasks

Allowed task statuses: not-started, in-progress, blocked, implemented, reviewed, completed.

| Status | Task |
|---|---|
| `implemented` | [Task P091-T01: upgrade framework and compatibility](tasks/task091-01-upgrade-net11.md) |

## 2. Task Parallelism

Single task, coordinated with Parent Plan 246.

## 3. Acceptance Criteria

- [ ] All active projects target `net11.0`.
- [ ] Solution build and tests pass under SDK 11.0.100.
