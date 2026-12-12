# Project Specific Guidelines (Blu Ray Maker Pro 9000)

Code and architecture conventions for this solution, together with the engineering rules in
[AGENTS.md](../AGENTS.md) and [CONTRIBUTING.md](../CONTRIBUTING.md).

| File | Covers |
|---|---|
| `SOLUTION_ARCHITECTURE_GUIDELINES.md` | Projects, layering, pipeline stages, caching, external tools, CLI and GUI conventions. |
| `STUDIO_DATABASE_GUIDELINES.md` | The project databases: environments, roles, credentials, schema rules, actor identity. |
| `MEDIA_AND_SOURCE_GUIDELINES.md` | Read-only sources, workspaces, fingerprints, what may be stored where. |

Blu-ray engineering rules (format compliance, capacity, encoding, menus, compatibility, QA, release) are product
knowledge rather than code conventions. They live in `docs/guidelines/` and apply to any work that produces disc
content.
