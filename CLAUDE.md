# CLAUDE.md

All instructions start in **[AGENTS.md](AGENTS.md)**: read it first, in full, every session, then
`Project Specific Guidelines/README.md` and [CONTRIBUTING.md](CONTRIBUTING.md).

Then read, in order:
1. [docs/ROADMAP.md](docs/ROADMAP.md): what works and what is planned.
2. The active plan in `docs/implementation_plans/`, if your task has one.
3. The matching Blu-ray guideline in `docs/guidelines/` and relevant ADRs in `docs/decisions/`.

Claude Code notes:
- When delegating to subagents, give each an explicit scope and record the delegation in the active implementation
  plan.
- Never pass secrets on a command line (they end up in transcripts and shell history). Write a script file or let the
  tool prompt, for example `secret-tool store` on Linux.
- WSL from Git Bash: prefix `MSYS_NO_PATHCONV=1` so Linux paths are not rewritten.
- Disc productions live in their own repositories and use released builds; tool work happens here, production work
  there.
- Hard rules: source media are read-only; no secrets in git or logs; tests never touch a non-loopback database; never
  invent test results or history.
