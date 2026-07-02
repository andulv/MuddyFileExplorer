---
created: 2026-07-02T19:06:03+02:00
updated: 2026-07-02T19:06:03+02:00
---
# Plan 087 Prompt

## Original prompt

Now take a critical look at how we handles state change, refreshtoken and _lastapplied stuff. I think there is room for refactor and simplification
Can we split the logic out into its own class for keeping? Analyze and suggest solution

## Interpreted prompt

The navigation/state logic in `MuddyFileExplorer` (the `RefreshToken`, `_initialized`,
`_appliedRefreshToken`, `_lastAppliedFolder`, `_lastAppliedItemId` fields and the
branchy `OnParametersSetAsync` diffing) has grown hard to reason about and has
already caused two bugs (initial-load skip; create-folder root jump on
uncontrolled hosts). Extract this logic into its own pure, unit-testable class that
owns navigation state and the controlled-vs-uncontrolled diffing, so the component
becomes a thin executor. Analyze, then implement (class + component rewire + tests).
