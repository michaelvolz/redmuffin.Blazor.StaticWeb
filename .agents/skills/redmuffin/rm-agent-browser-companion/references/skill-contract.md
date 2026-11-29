# rm-agent-browser-companion skill contract

**Audience:** maintainers and agents who edit this skill; agents on the default runtime path do not need it.

## Purpose

This contract covers live browser QA, snapshots, screenshots, and navigation, and it wraps the upstream agent-browser.

## Family

`agent`

## Owns

- Browser automation for live-site QA
- The snapshot, screenshot, and navigation procedures for agent browser work
- The co-load rules for the upstream agent-browser skill

## Never owns

- bUnit and in-process component tests, which belong to rm-coding-test-mechanics
- Package installs, which belong to rm-sysadmin

## Co-loads (triggers, not ownership)

The upstream agent-browser skill, whenever this skill drives the browser.

## Discriminates from

rm-coding-test-mechanics covers component tests; this skill covers the live browser.

## Drift rule

If `SKILL.md` and this file disagree, either restore the spine to this contract or revise this file explicitly with a dated note. Do not let the two files diverge without a record.

### Revision log

| Date       | Change                                                                                         |
| ---------- | ---------------------------------------------------------------------------------------------- |
| 2026-10-09 | Added §2.8: silent daemon death root cause (#1993) + manual-daemon attach workaround.          |
| 2026-08-03 | Frontmatter triggers expanded for instant load (QA, HAR, 5233, browser errors).                |
| 2026-08-03 | Default local path = frontend-only `:5233` synthetic (99%); production/full stack opt-in only. |
| 2026-08-03 | State the current browser path only; no retired-tool footnotes.                                |
| 2026-07-27 | Initial skill contract (Phase 3 library reconstruction).                                       |
