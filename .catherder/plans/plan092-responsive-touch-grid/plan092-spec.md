---
type: plan-spec
description: "Plan 092 - Opt-in touch layout for the existing explorer grid"
status: ready
created: 2026-12-05T18:14:40+01:00
updated: 2026-12-05T18:14:40+01:00
---
# Plan 092 Spec — Responsive Touch Grid

## 0. Required Context

- [Request](plan092-prompt.md)
- [Component styling](../../../doc/styling.md)

## 1. Goal

Make the grid usable on phones without forcing the change on library consumers.

## 2. Context / Why

The desktop action strip, dense rows and compact breadcrumbs carry over to
phone widths, leaving small targets and little room for content.

## 3. What We Want To Achieve (Outcomes)

- An opt-in responsive mode retains the existing grid and provider. On narrow
  screens, show a roomy search field and a labelled menu for secondary actions.
- Give filenames priority and provide larger targets for folder links, row
  actions and multi-select. A parent-folder control remains reachable for deep
  paths, independent of breadcrumb scrolling.
- Desktop and consumers that do not opt in keep their current layout and behavior.

## 4. Key Principles / Constraints

Keep actions behind the same provider and respect the same capability flags.
Keep one upload queue and one listing, clipboard and selection state.

## 5. Out of Scope

A new mobile list, separate storage behavior, or CatHerder routing in the library.

## 6. Implementation Notes

Reuse action handlers and the existing file and folder navigation events.
Document the opt-in and test it through CatHerder plan 255.

## 7. Open Questions

1. Replace the grid? (resolved: keep and improve it.)
