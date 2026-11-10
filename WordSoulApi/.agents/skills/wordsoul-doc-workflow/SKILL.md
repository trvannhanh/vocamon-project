---
name: wordsoul-doc-workflow
description: Keep WordSoul task results and useful project documentation concise while following the ordinary developer workflow.
---

# WordSoul Developer Workflow

Follow the user's task: plan technically, implement in Clean Architecture dependency order, run appropriate checks, update the task in `docs/TASKS.md`, and commit when verified.

- **Developer First**: Focus on executable code, automated tests, and real runtime behavior. Do not require approval boards, reviewer sign-offs, Evidence IDs, REL/CT checklists, or duplicate trackers.
- **Documentation Map**:
  - `docs/README.md`: Entry point and quick start.
  - `docs/ARCHITECTURE.md`: Clean Architecture, Storage, SignalR, Auth, and Invariants.
  - `docs/DEVELOPMENT_GUIDE.md`: Local setup, migrations, tests, and conventions.
  - `docs/ROADMAP.md`: Realistic product roadmap.
  - `docs/TASKS.md`: Active feature backlog and task status.
  - `docs/DECISIONS.md`: Living Architecture Decision Records (ADRs).
  - `docs/specs/`: Detailed module specifications (M01 to M12).
  - `docs/archive/`: Historical records and archived phase deliverables.
- **Workflow Steps**:
  1. Pick or confirm the task in `docs/TASKS.md`.
  2. Implement cleanly across `Domain` ➔ `Application` ➔ `Infrastructure` ➔ `Api` / `Frontend`.
  3. Run relevant unit/integration tests and verify builds.
  4. Record a concise result in `docs/TASKS.md` (`Chưa bắt đầu`, `Đang thực hiện`, `Bị chặn`, `Hoàn thành`).
  5. Stage relevant files and create clean Conventional Commits (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`).
