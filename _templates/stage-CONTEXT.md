# {NN}_{stage-name} - {the job in five words}

One job: {state the single task this stage performs}.

## Inputs

- Working (this run): `../{prev-stage-folder}/output/{file}` (Use the real folder name. Update this path if you renumber the pipeline.)
- Reference (every run): `../../_shared/{rules-file}.md`
- Reference (every run): `references/{stage-specific-guide}.md`
- Example (optional): `examples/` (one real input and one good output to match)

Do not load other stages' references, prior runs, or the full `_shared/` folder.

## Process

1. If an input is missing or empty, stop and report which input failed.
2. {Transform the input and follow the reference rules. Name any command to run from the workspace root, such as `python _tools/{script}.py {args}`.}
3. {Restate hard limits: length, count, and format.}

## Outputs

- `{artifact}.md` -> `output/`

{For a note shelf instead of a stage, list the notes in this folder and the required sections from `_meta/schema.md`.}

## Check

{Name who or what checks the output as one concrete action: a person reads it aloud, `_tools/{script}.py` verifies totals, or a small model answers {question}. If a tool or agent checks it, write `check.md` beside the output with `pass` or `fail: <why>` on line 1. Edit the output in place because the next stage reads what is here.}
