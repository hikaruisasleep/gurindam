# Git Workflow & Session Reporting

## Branching

Start every coding session on a new branch created from `dev` (`https://github.com/hikaruisasleep/gurindam.git`, no branch protection).

1. Run `git status` to inspect the working tree.
2. Keep all existing user changes intact.
3. If you are on `main` with a clean working tree after pulling, automatically move to `dev` and sync it before branching:

```powershell
git fetch origin
git switch dev
git merge --ff-only origin/dev
```

   (If local `dev` does not exist yet, run `git switch --track origin/dev`.)
4. Create a new branch from the latest `dev` baseline:

```powershell
git switch -c <type>/<short-description>
```

Examples: `feat/dungeon-teleporter`, `fix/hurtbox-multihit`, `chore/gitignore-2026`, `docs/agents-git-workflow`, `assets/cindaku-animation`.

- Never work directly on `main` or `dev`.
- Merge to `main` only on explicit user request.
- Do not reuse a previous session's branch without explicit permission.
- Do not switch branches when unrelated uncommitted changes exist.
- **Sandbox note:** If the sandbox blocks `.git/` writes (for example, `fatal: cannot lock ref ...`), re-run that single Git write command (`git switch -c`, `git commit`, etc.) with `BypassSandbox: true`.

## Commit Discipline

Commit each coherent, reviewable unit of work separately (for example: gameplay scripts, scene or prefab edits, new assets with `.meta` files, project config, documentation, or test suites).

- Keep each commit focused on one concern; do not mix unrelated edits.
- Write imperative commit subjects; add a commit body when the reason is not obvious.
- Keep scripts, `.meta` files, and dependent assets in the same commit.
- Run relevant checks before you commit when practical.
- Never claim a build or test passed unless you ran it.
- Do not leave unfinished edits uncommitted at the end of a completed session unless the user asks for it.

## Commit Hygiene

Never commit:

- `Library/`, `Temp/`, `obj/`, `Logs/`, `UserSettings/`, `MemoryCaptures/`, `Recordings/`
- `.vs/`, `.vscode/`, `.idea/`
- `*.csproj`, `*.sln`, `*.slnx`, `*.suo`, `*.user`
- Blender backups (`*.blend1`, `*.blend2`)
- Build outputs
- Secrets, credentials, tokens, or local machine configuration

Before you commit:

- Inspect the staged diff.
- Confirm no unrelated user edits are staged.
- Confirm `.meta` files accompany new or modified assets.
- Run `git lfs status` for applicable binary assets.

## Destructive Operation Restrictions

Never run these commands without explicit user authorization:

```bash
git reset --hard
git clean -fd
git checkout --
git branch -D
git stash drop
```

Also ask for authorization before you rewrite published history, amend published commits, force-push, delete branches or stashes, or overwrite user edits. When in doubt, report the conflict and ask.

## Synchronization

Fetch remote changes explicitly:

```bash
git fetch origin
```

Fast-forward only when the working tree is clean and the target branch is compatible:

```bash
git merge --ff-only origin/dev
```

Fast-forward `main` from `origin/main` only when explicitly syncing or releasing `main`. Never run an implicit merge on a dirty working tree.

When conflicts occur:

1. Inspect the conflicted files.
2. Resolve code and documentation conflicts carefully.
3. Resolve scene and prefab conflicts inside Unity.
4. Preserve both intended changes.
5. Check for remaining conflict markers: `git grep -nE '^(<<<<<<<|>>>>>>>)' -- .`
6. Verify the project before you complete the merge.

## Pushing and Pull Requests

- Push `dev` (`git push origin dev`) as the active integration branch; merge working branches into `dev` locally before pushing.
- Merge into `main` and push `main` (`git push origin main`) only on explicit user request.
- Do not push working or feature branches to `origin` unless the user explicitly asks for it. Only `main` and `dev` belong on `origin`.
- If the user requests a pull request workflow:
  - Keep pull requests focused.
  - Use `gh pr create` and `gh pr merge` when appropriate.
  - Document gameplay impact and manual verification steps.
  - Delete the merged remote branch afterwards so only `main` and `dev` remain on `origin`.
- Never force-push a branch that others may depend on.
- Delete merged local branches when safe and authorized.

## End-of-Session Report

Report these items for every completed milestone:

1. Branch name and commits created.
2. Files created or modified.
3. Architectural decisions.
4. Tests and builds actually executed, with results.
5. Known limitations and open issues.
6. Manual verification required in Unity.
7. Local files or artifacts left behind.
