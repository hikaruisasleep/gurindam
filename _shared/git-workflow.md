# Git Workflow & Session Reporting

## Branching

Every coding session begins with a new branch off `main` (`https://github.com/hikaruisasleep/gurindam.git`, no branch protection).

1. Inspect `git status`.
2. Preserve all existing user modifications.
3. Create a branch from the latest appropriate `main` baseline:

```bash
git switch -c <type>/<short-description>
```

Examples: `feat/dungeon-teleporter`, `fix/hurtbox-multihit`, `chore/gitignore-2026`, `docs/agents-git-workflow`, `assets/cindaku-animation`.

- Never work directly on `main`.
- Do not reuse a previous session's branch without explicit permission.
- Do not switch branches with unrelated uncommitted changes.
- **Sandbox note:** If the terminal sandbox blocks `.git/` writes (e.g. `fatal: cannot lock ref ... unable to create directory for .git/refs/heads/...`), re-run the Git write command (`git switch -c`, `git commit`, etc.) with `BypassSandbox: true`.

## Commit Discipline

Commit each coherent, independently reviewable unit of work (e.g. gameplay script changes, scene/prefab modifications, new assets + `.meta` files, project configuration, documentation, test assemblies/cases).

- Keep commits focused on one concern; do not batch unrelated modifications.
- Use imperative commit subjects; include a commit body when reasoning is not obvious.
- Keep scripts, `.meta` files, and dependent assets together.
- Run relevant verification before committing when practical.
- Never claim a successful build or test without executing it.
- Do not leave unfinished changes uncommitted at the end of a completed session unless the user explicitly requests otherwise.

## Commit Hygiene

Never commit:

- `Library/`, `Temp/`, `obj/`, `Logs/`, `UserSettings/`, `MemoryCaptures/`, `Recordings/`
- `.vs/`, `.vscode/`, `.idea/`
- `*.csproj`, `*.sln`, `*.slnx`, `*.suo`, `*.user`
- Blender backups (`*.blend1`, `*.blend2`)
- Build outputs
- Secrets, credentials, tokens, or local machine configuration

Before committing:

- Inspect the staged diff.
- Confirm no unrelated user changes are included.
- Verify `.meta` files accompany new or modified assets.
- Run `git lfs status` for applicable binary assets.

## Destructive Operation Restrictions

Never execute the following without explicit user authorization:

```bash
git reset --hard
git clean -fd
git checkout --
git branch -D
git stash drop
```

Also require authorization before: rewriting published history, amending published commits, force-pushing, deleting branches or stashes, or overwriting user modifications. When in doubt, report the conflict and ask.

## Synchronization

Fetch remote changes explicitly:

```bash
git fetch origin
```

Fast-forward only when the working tree is clean and the target branch is compatible:

```bash
git merge --ff-only origin/main
```

Never perform an implicit merge on a dirty working tree.

When conflicts occur:

1. Inspect conflicted files.
2. Resolve code and documentation conflicts carefully.
3. Resolve scenes and prefabs inside Unity.
4. Preserve both intended changes.
5. Check for remaining conflict markers: `git grep -nE '^(<<<<<<<|>>>>>>>)' -- .`
6. Verify the resulting project before completing the merge.

## Pushing and Pull Requests

- Only push the `main` branch (`git push origin main`).
- Merge all working branches into `main` locally before pushing.
- Do not push working or feature branches to the remote—no branches aside from `main` are to exist on `origin`, unless explicitly asked for by the user.
- If a pull request workflow is explicitly requested:
  - Keep pull requests focused.
  - Use `gh pr create` and `gh pr merge` when appropriate.
  - Document gameplay impact and manual verification requirements.
  - Delete the merged remote branch afterwards so only `main` remains on `origin`.
- Never force-push a branch others may depend on.
- Delete merged local branches when safe and authorized.

## End-of-Session Report

Every completed milestone must report:

1. Branch name and commits created.
2. Files created or modified.
3. Architectural decisions.
4. Tests and builds actually executed, with results.
5. Known limitations and outstanding issues.
6. Manual verification required in Unity.
7. Local files or artifacts left behind.
