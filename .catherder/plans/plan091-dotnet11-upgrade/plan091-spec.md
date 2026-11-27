---
type: plan-spec
description: "Plan 091 - upgrade MuddyFileExplorer to .NET 11 and current MudBlazor packages"
status: ready
created: 2026-11-27T01:54:58+01:00
updated: 2026-11-27T01:54:58+01:00
---
# Plan 091 Spec — .NET 11 Upgrade

## 0. Required Context

- `plan-task-standards`
- `nuget-manager`
- `AGENTS.md`
- `.agents/project.instructions.md`
- `.agents/catherder.project.instructions.md`
- Parent Plan 246 feasibility record.

## 1. Goal

Target .NET 11 and current compatible ASP.NET/MudBlazor packages while preserving the provider-driven reusable component API and opaque item identifiers.

## 2. Context / Why

MuddyFileExplorer is directly referenced by CatHerder Web and is part of the parent solution graph.

## 3. What We Want To Achieve (Outcomes)

- Package, sample, and tests target `net11.0`.
- Current MudBlazor/ASP.NET APIs compile and tests pass.
- File-provider and opaque-ID boundaries remain intact.

## 4. Key Principles / Constraints

- Do not couple the component to CatHerder.
- Preserve provider-driven operations and documented CSS behavior.

## 5. Out of Scope

- Parent source integration, package publication, or branch merge.

## 6. Implementation Notes

Update target framework pins and active output paths; consume refreshed parent package versions; adapt Blazor/MudBlazor compatibility failures only after build evidence.

## 7. Open Questions

1. Is MudBlazor compatible with .NET 11? (resolved: current MudBlazor 9.14 advertises .NET 11 support.)
