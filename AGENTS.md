## Agent skills

## Handoff and mandatory test safety

- Read `docs/HANDOFF.md`, `CONTEXT.md`, `docs/PLAN.md`, and the current issue. Commands live in `docs/DEVELOPMENT.md`.
- Product: **edremy's Pic Sorter**; C# name: `Edremy.PicSorter`. Keep the confirmed full scope.
- SDK/caches/builds/releases go under `.artifacts/`; no global environment changes.
- User authorized computer-use tests on 2026-12-12. Record actual results and pending cases in `docs/MANUAL-TESTS.md`; synthetic-file safety remains mandatory.
- **File-operation tests must only touch newly generated synthetic fixtures inside marked isolated directories. Never modify this computer's existing pictures. Never empty the Recycle Bin.**
- Validate absolute boundaries and reject reparse points before cleanup. Protect all `data/` directories.
- Update HANDOFF and current issue each stage. Distinguish implemented, verified, pending.
- Record product changes in `CHANGELOG.md` under Unreleased until an actual release; keep Git/push/release status accurate in HANDOFF.
- For a new computer or checkout, follow `docs/TRANSFER.md`; rebuild local artifacts and never infer that this machine passed the previous machine's manual tests.

### Issue tracker

Issues and specs are tracked as Local Markdown under `.scratch/<feature-slug>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Use the default canonical triage labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, and `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

This is a single-context repo: domain context lives in `CONTEXT.md`, with architectural decisions under `docs/adr/`. See `docs/agents/domain.md`.
