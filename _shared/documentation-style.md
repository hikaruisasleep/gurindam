# Documentation & Agent Language Standard

Use ASD-STE100-compatible English for all agent-related and documentation-related work.

## Target Balance

- **~80% ASD-STE100-approved** structure and vocabulary.
- **~20% modern English** feel for natural technical readability.
- This standard is a practical guideline, not a strict compliance gate.

## Scope

Apply this standard to:

- Workspace governance (`AGENTS.md`, `CONTEXT.md`, `_shared/`)
- Production and user-story documents (`docs/production/`, `docs/userstories/`)
- System map cards and indexes (`map/`)
- Card and contract templates (`_templates/`)
- Commit messages, pull request descriptions, agent plans, and session reports

## Exclusions

Do not rewrite or restrict:

- In-game Malay cultural and literary text (Gurindam verses, character dialogue, lore)
- C# and Unity identifiers, file paths, and command syntax
- Verbatim quotes and historical drafts in `docs/drafts/`

## Core STE Guidelines (~80%)

- **Active voice:** Write procedures and rules in the active voice.
- **Short sentences:** Keep instructions at 20 words or fewer, and descriptions at 25 words or fewer. Put one instruction in each sentence.
- **Simple tenses:** Use present, simple past, or simple future tense. Avoid complex tenses and unnecessary `-ing` forms.
- **Consistent terms:** Use one word for each meaning. Match the project vocabulary in [PROJECT.md](../docs/PROJECT.md) and the name-collision terms in [map/AGENTS.md](../map/AGENTS.md).
- **Direct modal verbs:** Use imperative verbs for steps, `must` for hard rules, and `can` for optional actions.
- **Short noun phrases:** Avoid noun strings with more than three stacked nouns.

## Modern English Allowance (~20%)

- Keep standard software, Unity, and Git terms (such as `prefab`, `coroutine`, `refactor`, and `fast-forward`).
- Choose clear, natural developer phrasing when strict STE wording sounds stiff or unclear.
