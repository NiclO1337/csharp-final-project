# Diagrams

System design diagrams for Orbit, written in [Mermaid](https://mermaid.js.org/) so they render
directly on GitHub and can be edited as text. They follow `docs/PROJECT_CONTEXT.md`:
§5 (rules), §6 (data model) and §7 (structure).

| File | Kind | Shows |
|------|------|-------|
| [erd.md](erd.md) | ER diagram | Tables, keys and relations (§6) |
| [architecture.md](architecture.md) | Component + deployment diagram | Layers, classes and hosting (§7, §13) |
| [answer-flow.md](answer-flow.md) | UML sequence diagram | What happens when a user answers a card (R20, R21) |
| [card-lifecycle.md](card-lifecycle.md) | UML state diagram | How a card moves between the waiting room, orbits and the Constellation (R2–R16) |

**Keep them in sync:** when a migration changes the data model, or a new service or
controller is added, update the matching diagram in the same commit.
