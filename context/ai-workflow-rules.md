# Developer Workflow

Follow the user's requested work through completion: understand requirements, plan technically, implement in Clean Architecture dependency order, run appropriate checks, record a short task result in `WordSoulApi/docs/TASKS.md`, and commit when verified.

- **Routine Execution**: Make routine implementation decisions and continue within the requested scope. Ask only for missing information that affects the result, a significant scope change, or an action the user must perform.
- **Clean Git Hygiene**: Preserve the user's existing changes. Stage only files for the current work; keep secrets, keys, and personal data out of Git and logs.
- **Appropriate Verification**: Choose checks for the changed behavior. Expand or repeat them only when a failure or specific technical concern warrants it. State what has not been verified.
- **Zero Administrative Bloat**: No mandatory reviewer, agent review, approval board, signature, Evidence ID, REL/CT checklist, handoff register, or separate acceptance report. Older planning documents in `archive/` are historical references only.
- **Living Documentation**:
  - `WordSoulApi/docs/TASKS.md`: Holds active task state and short results.
  - `WordSoulApi/docs/DECISIONS.md`: Records durable Architecture Decision Records (ADRs).
  - `WordSoulApi/docs/PROJECT.md` & `docs/ARCHITECTURE.md`: Technical and architectural orientation.
