---
status: accepted
recorded: 2026-11-29
---
# Establish a pre-v1 migration baseline

Before the first release, replace the prototype migration sequences with one `Init` migration
per owning DbContext. The release owner explicitly selected a current-model baseline over
preserving upgrades from disposable pre-release schemas. Module ownership, separate Access
availability/operations histories and setup/runtime credential separation remain intact.

The baseline requires an empty database. Existing developer databases and volumes are preserved;
there is no automatic reset, history rewrite or compatibility bridge. Prototype conversion
tests retire with their migrations; fresh setup, current business behavior, restricted grants
and model consistency remain acceptance obligations. Subsequent model changes use retained
forward migrations under the [migration lifecycle](../03-coding-conventions.md#migration-lifecycle).
