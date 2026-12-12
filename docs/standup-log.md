# Daily stand-up log

One entry per day. Three lines: done, blockers, decisions.

## 2026-12-13 (Sprint 1)
- **Done:** SRS, Jira backlog import file, Docker Compose skeleton, Identity service (register, login, roles, profile) with unit tests.
- **Blockers:** none yet.
- **Decisions:** 4 services with one Postgres each; JWT claims are `sub`, `email`, `role`; EF `EnsureCreated` for now, migrations later; events are logged until Kafka arrives in Sprint 3.

<!-- Copy the block above for each new day. -->
