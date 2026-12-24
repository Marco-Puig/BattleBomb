# The OpenCode lanes

**Art** (GPT) runs in OpenCode. The **Builder** is a Claude session for now, with the same job files; DeepSeek can take it back,
and the Unity section below is for that. Read `CLAUDE.md` first, then this, then the docs your job names.

## Jobs

- Each lane has a folder, `.opencode/builder/` or `.opencode/art/`. The orchestrator writes `inbox.md`. You write
  `outbox.md`, newest message on top, each starting with `JOB <number>` on its own line.
- If your outbox already has a DONE or BLOCKED for the inbox's number, stop: nothing is new.
- Do that job and no other. If it can be read two ways, ask under "Questions" rather than guess.
- **The orchestrator holds git.** You change files and never run a git command that writes. Leave changes you did not make alone.
- **Builder:** run `editor_status` first. If play mode is on and you did not start it, Michael is playing: answer
  `WAITING: Unity is in use` and stop. **Art** never touches Unity or `Assets/`.
- Finish with both test suites green (Builder), Unity out of play mode with `Gameplay` open and clean, and no temporary files
  (`Screenshots/`, `scripts/__pycache__/`, `Assets/InitTestScene*`).

A finished job reads:

```
JOB <number>
DONE
What changed: a few lines
Paths: every file, exactly
Checks: what ran and what it said
Net lines: per folder, from git diff --numstat
Reused, merged, deleted:
For Michael to judge:
Questions:
```

## Unity from OpenCode

`.opencode/opencode.jsonc` starts the official server: `unity mcp --project-path <repo>`. Its tools are in
`tools["unity"]`; call them inside `execute` and return only what you need, because replies are huge.

```js
const r = await tools["unity"].test_run({ mode: "editor", timeout: 600 });
return { total: r.length, failed: r.filter(t => t.status !== "Passed").map(t => t.fullName) };
```

| Need | Call |
|---|---|
| Is it alive, compiling, playing | `editor_status({})` |
| Compile | `script_recompile({})`; `codeLoadCount` rises when it really did |
| EditMode | `test_run({ mode: "editor", filter, timeout: 180 })`, an array |
| PlayMode | `test_run({ mode: "playmode", filter, "async-tests": true, timeout: 300 })`, then `test_status({ detail: "failures" })`. The full run takes about four minutes |
| Run C# in the editor | `script_eval({ code, "auto-import": true })`. For settled values, never for fast motion |
| Errors | `console_get({ tail: 15, level: "warn" })` |
| A picture | `capture_game_view({ "output-path": "Screenshots/x.png", width: 1280, height: 720 })` |
| Find things | `scene_list_open({})`, `gameobject_find({ type })`, `component_get_fields({ target, component, field })` |

- Entering play mode returns `null` and the next call fails while Unity reloads. Call `editor_status` again.
- `unity mcp` silent? Use the CLI, `docs/ARCHITECTURE.md` §5. That section also has the traps that jam Unity.
- PowerShell's `Get-Content` garbles UTF-8: read files with the read tool.
- Line endings are mixed. Edit files in place; never rewrite a CRLF source file whole.
- `line_budget.py` counts what is staged, so it will not see your change. Report net lines instead.
