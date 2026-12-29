# Project Progress - SAM_Systems (2026-Q4)

## Q4 release merged into master (SAM_Systems#42) - 2026-12-29

- **PR/status:** [SAM_Systems#42](https://github.com/SAM-BIM/SAM_Systems/pull/42) merged into `master` at `8660fd2348540033d86f452647b61419c9d898c9` on 2026-12-29.
- **Work:** promoted `release/2026-Q4` (`c90e5eea32ac0523d11591eb5c4347b8c613d293`) into `master` with a merge commit. The merge tree equals the release tree.
- **Decisions:** the release branch is `sow/2026-Q4` without the internal agent and continuity files; other internal-looking documentation is retained, and non-essential documentation housekeeping is deferred to Q1 (owner, 2026-12-29).
- **Validation:** push-to-`master` runs on the merge commit: [Build (Windows) success](https://github.com/SAM-BIM/SAM_Systems/actions/runs/52546928923).
- **Remaining gaps:** Not done, as instructed: installer, tags, publication, deployment, quarter freeze, Q1 bootstrap. `sow/2026-Q4` and `release/2026-Q4` are kept.
- **Follow-up:** none for this merge. Installer, tags and publication remain a separate owner decision.

## Q4 Mollier coil limits and Tas export closeout - 2026-12-25

- [#40](https://github.com/SAM-BIM/SAM_Systems/pull/40) merged with owner approval into `sow/2026-Q4` at `51b1121e5b9d58127176153ab535639013598eca`. The merge tree equals approved head `2f85dde4e8f7978f6bfcd84bf2be4fc4389cc156`. Only documentation changed after tested code `bc8d1c0febd06de10321064e0cc5f608936c36b4`.
- The Mollier converter now builds closed plant circuits, links coils and fans to energy groups, assigns room flows and a named zone, and exports both coil duties as fixed capacities. Boiler JSON retains design data. Four Grasshopper nodes moved to 1.1.0. See [the record](docs/Mollier-TasExport-Q4-PR.md) for files, tests, design assumptions and reproduction steps, and [the bridge guide](docs/Mollier-Systems-Bridge.md) for the balanced example.
- Local Release suites passed (137 Mollier and 305 Systems). PR build 51793541631 and SPDX 51793541646 passed. [Post-merge build](https://github.com/SAM-BIM/SAM_Systems/actions/runs/51828585204) passed all 305 Systems tests with SAM and SAM_Mollier from Q4.
- Rebuilt the merged converter with [SAM_Tas #108](https://github.com/SAM-BIM/SAM_Tas/pull/108) at `2d83f800`. All 1,262 TM59 tests passed locally. Both licensed West3 plant routes and the 15 kW cooling test matched all 8,760 pre-merge hourly readings for supply temperature, heating, sensible and latent cooling. Unequal flows and a missing zone each returned false as expected. Local evidence lives in the parent workspace under `_p122_fix/logs` and `_p122_fix/results` (Q40 prefix). Run `node _p122_fix/compare40.cjs` there with the V25 baseline files.
- Limits remain. Summer reheat sizing left supply below 16 °C for 1,125 hours despite zero Tas unmet hours. In the 15 kW sensitivity test, combined cooling peaked at 15,016.3 W. No independent reference model or Rhino UI test. Controllers remain outside scope.
- With explicit owner approval, removed only the merged Systems remote `fix/mollier-tas-export-q4` using a lease on the approved head. Verified the ref was gone before rerunning #108. Preserved the local branch and attached worktree.
- [Tas #108 rerun, attempt 2](https://github.com/SAM-BIM/SAM_Tas/actions/runs/51766530418/job/160232320104) cloned `SAM-BIM/SAM_Systems @ sow/2026-Q4` at 18:26:10 UTC and rebuilt the solution. Q4 pointed to `51b1121` before and after the clone. All 2,241 hosted tests passed. Next step is separate owner approval for #108 at `2d83f80000bd41f64efdab74dd1bef0995aff64f`.

## Q4 agent instructions rollout closeout - 2026-10-12

- SAM-BIM/SAM_Systems#39 merged as `24cafd9fd75593ee7bf0907c25c29373f646767a` (merge commit pinned to approved head `875edf667ceeb7714a3aff94627c49191a30bf4a`; base `sow/2026-Q4` `c0dc4281d87991e2cfc39d7ab4acabe76207f483`; validated content `45f180a73e3b7c4304cc80f34369fc65f27a0fa2`). Owner-authorized 2026-10-12 after an independent review (`AGENT_ROLLOUT_REVIEW_2026-10-12.md`, local to the owner's workspace, not committed).
- Docs only: AGENTS.md, CLAUDE.md, plus the rollout record `documentation/Agent-Continuity-Rollout-Q4.md`. No product code, build, workflow, dependency pin or tool changed; this closeout is the only `PROJECT_PROGRESS.md` change.
- Validation: local documentation checks and commands are in `documentation/Agent-Continuity-Rollout-Q4.md` (`git diff --check`, file scope, UTF-8/LF/no BOM, import). Hosted checks at the approved head: build success (run 38258108243); spdx success (run 38258108307). Dependency selection: dependency clones in the build log: SAM @ sow/2026-Q4, SAM_Mollier @ sow/2026-Q4.
- Cleanup: remote docs/agent-instructions-rollout-q4 deleted with an expected-SHA lease on 875edf667ceeb7714a3aff94627c49191a30bf4a after confirming it is contained in sow/2026-Q4 and no open PR uses it as head or base; the local branch and its worktree are preserved (worktree in use). Other branches, worktrees and the frozen quarters were not touched.
- Remaining gaps: no agent-client behaviour or token benchmark has been run.
- Exact next step: Continue from the shared `AGENTS.md`. Open item carried from the pilots: verify on each installed agent client, in a fresh Q4 session, that it follows the instructions without loading the full progress history, and record the result.

## Icon migration closeout — 2026-10-11

- [SAM_Systems#37](https://github.com/SAM-BIM/SAM_Systems/pull/37) merged as `3d19c3d6ec1de3b55aab234cbc4982cbaf01ec66`; owner authorized merging after green/safe validation. Feature branch preserved.
- Completed frozen SAM#179 glyph/palette/badge migration; component GUIDs, APIs, namespaces, metadata and behavior preserved. Icon resources, manifests/generation kit, token assignments and PR validation record changed; no unrelated production refactor.
- Fresh local `Release` build PASS; source guard 38 token swaps / 0 non-icon C# changes (standard SPDX headers and additive resource properties excepted); 38 resource references / 0 errors. Final-head GitHub checks passed before merge. Available regression test results are recorded in `documentation/Icon-Migration-Validation-2026-10-11.md`; hosted Rhino smoke is not claimed as a fresh pass.
- Revit-family additional builds: 2025/2027 passed where applicable. OCCT native build and native integration cases were not required for resource-only changes; skips remain documented.
- Remaining: no known blocker for this merged icon PR. SAM_Building and separate local test/environment failures elsewhere remain tracked in the organisation audit; unrelated PR9 is not merged by this task. All network operations target SAM-BIM; historical external integration/attribution text is unchanged.
- Exact next step: owner visual review of merged icons in the installed host, then continue other work from current Q4. No installer/submodule repin is included in this closeout.


## Branch

`sow/2026-Q4` - bootstrapped 2026-10-06 from `master` `d5f239e4`. Frozen Q3 record: `sow/2026-Q3` @ `4fe7d8a0` (not modified).

## Last updated

2026-10-06 (Q4 icon-redesign migration).

## Current status

Q4 branch cut from `master` `d5f239e4`, which is the exact commit pinned in SAM_Deploy's frozen Q3 baseline (`v20261006.1`). Bootstrap added only internal docs (this file, `AGENTS.md`). No product source changed. No Q4 product work has started.

## Q4 priorities

Not yet set by the owner. Record them here at the first Q4 planning pass. Known carry-over work is listed below.

## Known carry-over work

- **SAM Grasshopper icon redesign - PR #32** (`feature/sam-gh-icon-redesign` @ `4c32610d`, open, base `sow/2026-Q3`, not merged). Analysed 2026-10-06: the branch carries only its own 6 icon-only commits (`bad9d31`, `5822f5e`, `ca0cc8d`, `028cca0`, `0a15f74`, `4c32610`) on top of Q3 commit `fbef48ff`. Those commits are not reachable from `sow/2026-Q4` (Q4 is built on the promoted `master` line), so a plain retarget would list 91 commits. Replaying exactly those commits onto `sow/2026-Q4` @ `054fade6` is conflict-free (verified commit-by-commit with `git merge-tree`; identical to the net-diff merge). Planned action: rebase-onto Q4 as a new branch + PR, then close this one; owner-approved controlled task, not yet executed. **Update:** migrated; replacement Q4 PR SAM_Systems#37 (see the icon-redesign migration section); this old PR stays open for now.
- Branch `codex/part-o-cooling-control-room` - Q3 complete: all commits already in sow/2026-Q3.

## Repository-specific next steps

- Await Q4 planning. Open PRs for Q4 work against `sow/2026-Q4`.
- Follow the continuity convention in `AGENTS.md` for every PR and closeout.

## Decisions / assumptions

- Q4 base is `master` `d5f239e4`; the internal files were recovered from `sow/2026-Q3` into this branch only, never onto `master`.
- Q4 history intentionally does not contain the Q3 branch history (the maintained `master` is the promoted Q3 line, which is not a descendant of `sow/2026-Q3`); the frozen `sow/2026-Q3` branch is the permanent record.
- Historical Q2/Q3 content below is kept as evidence; its branch names, SHAs and next steps describe Q3 and are not current instructions.

## Validation

- Bootstrap verified 2026-10-06: `sow/2026-Q4` was created at exactly `d5f239e4` and the push was a normal (non-forced) branch creation.

## Issues / blockers

- None at bootstrap.

## Next step

- Owner to set Q4 priorities; then start the first Q4 task from this branch.

## Q4 operational cleanup (2026-10-06)

- Reviewed every active Q2/Q3 reference in this repository on `sow/2026-Q4` (workflow branch filters, dependency-branch resolution, `.gitmodules`/validation, docs). Historical Q2/Q3 mentions (feature documentation records, the frozen Q3 section below) are intentionally unchanged.
- Changed (`054fade`): removed the dead `$candidates += 'sow/2026-Q2'` fallback from the dependency-branch resolution in `.github/workflows/build.yml`. No dependency repository has a `sow/2026-Q2` branch, so the entry never matched and resolution already fell through to the default branch; behaviour is unchanged (PR head ref, current sow ref, then the dependency's default branch) and no per-quarter edit is needed.
- Checked, no action: the `github.repository_owner == 'SAM-BIM'` build guard (intentional; its comment names HoareLea only to explain why the guard exists), CODEOWNERS (SAM-BIM owners), and workflow secrets (no HoareLea-named secret). The local `upstream` (HoareLea) remote is preserved.
- Carry-over: **SAM Grasshopper icon redesign - PR #32** (`feature/sam-gh-icon-redesign` @ `4c32610d`, open, base `sow/2026-Q3`, not merged). Analysed 2026-10-06: the branch carries only its own 6 icon-only commits (`bad9d31`, `5822f5e`, `ca0cc8d`, `028cca0`, `0a15f74`, `4c32610`) on top of Q3 commit `fbef48ff`. Those commits are not reachable from `sow/2026-Q4` (Q4 is built on the promoted `master` line), so a plain retarget would list 91 commits. Replaying exactly those commits onto `sow/2026-Q4` @ `054fade6` is conflict-free (verified commit-by-commit with `git merge-tree`; identical to the net-diff merge). Planned action: rebase-onto Q4 as a new branch + PR, then close this one; owner-approved controlled task, not yet executed.
- Full cross-repository record, migration table and owner decisions: `SAM_Deploy:sow/2026-Q4` `PROJECT_PROGRESS.md`.

## Q4 icon-redesign migration (2026-10-06)

- Old PR: SAM-BIM/SAM_Systems#32 (`feature/sam-gh-icon-redesign` @ `4c32610d`, base `sow/2026-Q3`) - **preserved, open, untouched**.
- New branch `feature/sam-gh-icon-redesign-q4` cut from `sow/2026-Q4` @ `0a7a1b07`; new PR **SAM-BIM/SAM_Systems#37** (base `sow/2026-Q4`), feature head `da912c1a`. **Not merged.**
- Replayed (old -> new, `cherry-pick -x`; commit set taken from the GitHub PR metadata): `bad9d31`->`35b37bf`, `5822f5e`->`ac97f15`, `ca0cc8d`->`41a7dfb`, `028cca0`->`e8a5448`, `0a15f74`->`0869a8b`, `4c32610`->`0c6d418`; replay-only tip `0c6d4187`; plus one new docs commit `da912c1` pointing the PR record at the new PR. No Q3 history imported.
- Verified at the replay-only tip, before the record commit: result tree identical to the net-diff merge of the old feature onto Q4 (`11f3e3984e`); same aggregate and per-commit `git patch-id`, file set (175 files), numstat and blobs as the old PR; no workflow/`.gitmodules`/`AGENTS.md`/`PROJECT_PROGRESS.md`/solution changes. The final PR head is not tree-identical to the old feature by design (extra documentation-only commit).
- Validation: `check_source.py origin/sow/2026-Q4` OK, `check_assemblies.py` OK, local build 0 errors, relevant tests green (see the PR body); PR CI `build` success, `spdx` success; mergeable: mergeable.
- Next: owner decides whether/when to close the old PR; merge remains the maintainer's call.

## Q4 runtime-URL cleanup (2026-10-06)

- **Status:** complete. SAM-BIM/SAM_Systems#38 merged into `sow/2026-Q4` as merge commit `0bda639e050494370d4243c8bb433e8a93ed0314` (PR head `ddce74694e94117a7b547d62a59c66a05ce8683b`, Q4 base `edc8d0d`); merge method: merge commit (repository convention). Remote and local `fix/sam-bim-runtime-urls-q4` removed.
- **Work completed:** The System Results component's "source code" action (`OnSourceCodeClick`) now opens `https://github.com/SAM-BIM/SAM` instead of `https://github.com/HoareLea/SAM`. SAM-BIM is the authoritative ecosystem; HoareLea is no longer the synchronised operational source. Record: the PR's `SAM-BIM-RuntimeUrls-Q4.md` document.
- **Decisions / owner classifications:** Assembly author/contact strings (`Hoare Lea`, `@hoarelea.com` in `Kernel/AssemblyInfo.cs`) are provenance/metadata, not repository ownership: KEEP unchanged.
- **Files changed:** `Grasshopper/SAM.Analytical.Grasshopper.Systems/Component/SAMAnalyticalSystemResults.cs` (1 product line), `docs/SAM-BIM-RuntimeUrls-Q4.md`.
- **Validation:** `msbuild SAM_Systems.sln -p:Configuration=Release` (APPDATA/USERPROFILE redirected): 0 errors; the `.gha` contains the SAM-BIM URL and not the HoareLea one. `SAM.Analytical.Systems.Tests` not run locally (code path untouched). PR CI build and spdx green.
- **Unresolved issues, risks:** None introduced.
- **Next step:** None for this change; the icon PR SAM_Systems#37 is deferred and untouched.

---

# Historical record - 2026-Q3 (frozen)

Source: last revision of the file on `sow/2026-Q3`, commit `5cd9ee1` (the file was removed from the Q3 tip by `7d4d972`; `sow/2026-Q3` tip is `4fe7d8a0`). Preserved verbatim except that heading levels are shifted down one. Everything below describes Q3 and is not a current instruction.

## SAM_Systems Part O PR1 progress

Base: `sow/2026-Q3`. PR1 merged as SAM-BIM/SAM_Systems#35 at `301d0fa9a8b2e8b4a6c40f81c8cf45cfa253cddf` on 2026-10-04. Local base updated.

### Completed
Removed largest-supply room heuristic; guidance settings carry explicit CoolingStatSpaceGuid and reject missing, unserved or unsupplied rooms before graph creation. No airflow or equipment physics changed.

### Files changed
MechanicalVentilationGuidanceSettings, Create.MechanicalVentilationGuidanceCooling, MechanicalVentilationGuidanceCooling, guidance/mixed cooling/system scope tests; this progress file.

### Validation
Focused guidance tests: 11 passed; mixed cooling/scope: 46 passed; broader mechanical ventilation/unit suite: 260 passed; PR Windows build and SPDX passed.

### Next step
No unresolved PR1 issues. Stop after PR1; do not start PR2 without a new request.
