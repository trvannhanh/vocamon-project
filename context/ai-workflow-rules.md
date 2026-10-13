# Developer Workflow

Follow the user's requested work through completion: read the relevant code, implement in dependency order, run appropriate checks, record a short task result, and commit when verified.

- Make routine implementation decisions and continue within the requested scope. Ask only for missing information that affects the result, a significant scope change, or an action the user must perform.
- Preserve the user's existing changes. Stage only files for the current work; keep secrets and personal data out of Git and logs.
- Choose checks for the changed behavior. Expand or repeat them only when a failure or specific technical concern warrants it. State what has not been verified.
- No mandatory reviewer, agent review, approval board, signature, Evidence ID, REL/CT checklist, handoff register, alias branch, worktree, or separate acceptance report.
- Older planning documents and skills are references; their process requirements do not block ordinary development or add approval steps to authorized work.
- `WordSoulApi/docs/TASKS.md` holds task state and short results; Git is the work log. Update `DECISIONS.md` only for durable decisions and `PROJECT.md` only for common project guidance.
- Runtime permissions, product behavior, and real data changes remain part of the implementation scope. Report actual technical blockers directly rather than creating administrative gates.

Current project guidance: [PROJECT.md](../WordSoulApi/docs/PROJECT.md), [TASKS.md](../WordSoulApi/docs/TASKS.md), and [AGENTS.md](../WordSoulApi/AGENTS.md).
