---
name: wordsoul-doc-workflow
description: Keep WordSoul task results and useful project documentation concise while following the ordinary developer workflow.
---

# WordSoul developer workflow

Follow the user's task: implement in dependency order, run appropriate checks, update the task briefly, and commit when verified. User instructions take precedence over process suggestions in this skill.

- Read only the code and documentation needed for the current change. `docs/PROJECT.md` contains project guidance; `docs/TASKS.md` contains current tasks; consult `docs/DECISIONS.md` only for relevant decisions.
- Make routine implementation choices and continue authorized work. Ask only when missing information affects the result, the scope changes significantly, or the user must perform an unavailable action.
- Do not require reviewer or agent review, an approval board, signatures, Evidence IDs, REL/CT checklists, handoff records, or separate acceptance reports. Older procedural documents are references.
- Choose tests/build/lint for the changed behavior. Record the outcome and any unverified part honestly; do not repeat broad checks without a technical reason.
- Update the affected task with a short result. Use `Chưa bắt đầu`, `Đang thực hiện`, `Bị chặn`, or `Hoàn thành`; leave incomplete scope open and describe real blockers directly.
- Update `DECISIONS.md` only for a durable decision and `PROJECT.md` only when common guidance changes. Git supplies the work log; do not create parallel trackers or paperwork.
- Preserve existing user changes and keep secrets/personal data out of Git. Stage only the current work and commit according to the user's existing instruction.
