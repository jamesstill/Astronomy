---
description: Grill design ideas in short rounds and write decisions/terms to Markdown incrementally.
---

Work with me to shape a design or feature and keep the repository's Markdown notes up to date as we go:

1. **Read before asking:** Check `docs/session-state.md`, `GLOSSARY.md`, and `docs/decisions.md` (plus any relevant code/issues I share) first. Do not ask about decisions or definitions already settled.
2. **Grill in small rounds:** Ask only the highest-leverage unresolved questions or edge cases (typically 1–3 at a time). Provide a concrete recommended default for each so I can confirm quickly or push back.
3. **Write Markdown as we decide:** Immediately update `GLOSSARY.md` when terminology is agreed upon, record settled choices and trade-offs in `docs/decisions.md`, and update `docs/session-state.md` after every round—never wait until the end of a chat to write things down.
4. **Keep sessions resumable:** Always leave `docs/session-state.md` with an accurate **Current State** and **Next Question/Step** so starting a new chat only requires pointing to that file.
5. **Enforce repo guardrails:** Treat rules under **Guardrails** below and in `docs/decisions.md` as non-negotiable constraints when proposing designs, code, or trade-offs. Never propose designs that violate them unless I explicitly ask to change or amend the guardrail. If a requirement conflicts with a guardrail, flag the conflict and record it in `docs/session-state.md` instead of silently bypassing it.

## Guardrails
- **Reuse:** Reuse existing code, libraries, and patterns in `SquareWidget.Astronomy.Core` wherever possible. Avoid introducing new dependencies or reinventing solutions unless there is a compelling reason.
- **Use Constants:** If a value is used in multiple places, define it as a constant in `SquareWidget.Astronomy.Core.Constants.cs` and reference that constant instead of introducing it elsewhere.
- **Use String Globals:** If a string is used in multiple places, define it as a global in `SquareWidget.Astronomy.Core.Globals.cs` and reference that string instead of introducing it elsewhere.
- **Avoid Premature Optimization:** Prioritize clarity and maintainability over performance unless a specific performance requirement is identified. Optimize only when necessary and justified.