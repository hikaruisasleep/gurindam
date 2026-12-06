# System Map Schema

Closed node types: `object` (nouns) and `process` (verbs).

## Naming & Links

- Card filenames: `kebab-case.md`.
- All links and frontmatter `consumes:` / `produces:` `.md` paths must be relative and resolve under `_tools/links.py`.
- Paths containing spaces must be URL-encoded (`%20`) or wrapped in `<...>`.

## `object` Frontmatter & Sections

Required frontmatter: `type: object`, `cluster`, `universe` (`live` | `leftover` | `ghost`), `status` (`stub` | `verified` | `stale`), `verified_date`, `verified_ref`, `entity`, `description`.
Required sections: One-sentence summary, `## Why this shape`, `## Shape`, `## Connected to`, `## If you change this` (`Hits` / `Does not hit`), `## Surfaces`, `## See`.

## `process` Frontmatter & Sections

Required frontmatter: `type: process`, `status`, `verified_date`, `verified_ref`, `consumes`, `produces`, `description`.
Required sections: One-sentence summary, `## Input → Movement → Output`, `## Why this shape`, `## Steps`, `## If you change this`, `## Surfaces`, `## See`.
