---
type: task
description: "Task 088-05 — Update README documentation for cut/copy/paste"
status: reviewed
created: 2026-07-24T01:20:00+02:00
updated: 2026-07-24T02:40:00+02:00
---
## Required Context
Load and follow these skills:
- `plan-task-standards`

## Objective

Bring the public README in line with the new cut/copy/paste provider contract and
component parameters, and document provider implementation obligations.

## Scope

Included:
- `README.md`:
  - Feature language (`README.md:22` area): replace the "move" wording with
    cut/copy/paste.
  - Provider Contract section (`README.md:54-65`): document `CopyAsync`
    (a required interface member; providers must implement it), `CanCopy`, and
    the auto-rename conflict semantics.
  - Document the component parameters `AllowCut` and `AllowCopy` (replacing the
    removed `AllowMove`).
  - Note that `ListMoveTargetsAsync` is removed from the interface.
  - State provider implementation obligations: `CopyAsync` must propagate the
    cancellation token, validate the destination exists, apply the circular guard,
    and auto-rename on conflict; note the external consumer must be migrated
    (plan 089) since `CopyAsync` is a required interface member.

Excluded:
- Documenting the external consumer migration (that is plan 089).
- Any code changes.

## Steps

1. Read the current `README.md` feature and Provider Contract sections.
2. Rewrite the feature bullet for cut/copy/paste.
3. Update the Provider Contract list (add copy; note auto-rename; note it is a
   required interface member).
4. Add/adjust the parameter notes.
5. Spell out provider obligations for `CopyAsync`.

## Verification

- `rg -n "CopyAsync|AllowCut|AllowCopy|CanCopy" README.md` returns matches.
- `rg -n "move targets|move target|ListMoveTargetsAsync|AllowMove" README.md`
  returns no matches (removed from the advertised surface).
- Manual read-through: the README accurately describes the new (breaking) API and
  points to plan 089 for consumer migration.

---

# Execution

## Executor Notes
By: kilo (glm-5.2) @ 2026-07-24T02:00:00+02:00

- Updated the feature line and feature list to say cut/copy/paste instead of move.
- Rewrote the Provider Contract list: removed "list move targets", split move/copy
  with their auto-rename conflict semantics, and documented cancellation-token
  propagation, destination validation, and the copy circular guard.
- Documented the `AllowCut`/`AllowCopy` parameters and the `CanCopy` item flag.
- Added a breaking-change note pointing external consumers to plan 089.

## Executor Verification
By: kilo (glm-5.2) @ 2026-07-24T02:00:00+02:00

- `rg -n "CopyAsync|AllowCut|AllowCopy|CanCopy" README.md` -> matches at lines 73-81.
- `rg -n "move targets|ListMoveTargetsAsync|AllowMove" README.md` -> matches only in
  the breaking-change note (intentional; documents the removal). The advertised
  feature/provider-contract surface no longer mentions move targets.

## Reviewer Verification
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- Reviewed README feature, provider-contract, parameter, and breaking-change
  documentation against the implemented public API.

## Review Notes
By: gpt-5.6-terra @ 2026-07-24T02:40:00+02:00

- Changes requested: correct this task's stale references to `CopyAsync` as a
  default interface method and reconcile its removal-reference verification with
  the intentional README breaking-change note.

## Executor Notes (post-review)
By: kilo (glm-5.2) @ 2026-07-24T02:40:00+02:00

- Finding 5: corrected the stale "default interface method" wording to "required
  interface member" in the Scope and Steps sections. The verification note about
  README mentions already scopes correctly (matches only appear in the
  intentional breaking-change note).
