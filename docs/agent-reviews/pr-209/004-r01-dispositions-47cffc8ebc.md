<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r01-dispositions-47cffc8ebc part=1/1 sha256=47cffc8ebca81cbeb52878e252cac8fb849710cddab60a3bf49d12adb1327f28 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `69ee6300257fdb0910bf90a7d28a05cc7b5e0c8d`

- **R1-F1** — `fixed` — commits: `69ee630025`
  The exercise no longer puts Use Native back by hand. The run's own settlement refuses and writes nothing under its lock; the transaction of Mods and saves is completed and its lock released; a check before recovery refuses without a lock. Then a review bound to the run, the snapshot's hash and the hash of the values found admits exactly this change of Use Native, for this function only. Another run, another snapshot, another token, values that changed after the review and a fresh hash without a fresh review are all refused and write nothing. The preview writes nothing. The recovery restores every value and kind, Use Native among them, and the lock ends as the recovery procedure leaves it. Everything uses a throwaway registry key and folder. The repository's own list of reviewed runs is not touched.
- **R1-F2** — `fixed` — commits: `69ee630025`
  Right on both. The text makes no statement about the lock; the caller that holds one says so itself. The three values that change at every start go unnamed only as the validator admits them, Binary before and after; of another kind they are named, and then the text speaks of no remote desktop. Checked with a held lock, without any lock, and with a session counter of kind DWord beside a screen change. What is refused did not change.
- **R1-F3** — `fixed` — commits: `69ee630025`
  Right: the two checks I had named were those of the save request's parameters. Test-Chunk7OwnedAreaAutosaveBoundary.ps1 is now in the list itself: 46 checks, among them a first save, a staged overwrite, and the refusal of a foreign slot, a foreign seed, a slot never saved and a staged copy in a wrong place. The page lists the two scripts apart.
- **R1-F4** — `fixed` — commits: `69ee630025`
  The names and logs of the older survey were found on this PC. The page now keeps the two populations apart and sorts all 62 by name: 31 run and pass now, 1 removed, 21 ask for a recorded run that is not here, 2 for a helper of an earlier lab, 6 for an argument (AssemblyContracts for its target, as you say), 1 is the collection script. Two of the 62 were callers that failed through others. The base line is corrected too: of 26, 23 stopped early, 1 ended with one check fewer, 2 lacked a recording.
- **R1-F5** — `fixed` — commits: `69ee630025`
  Every row now has its script's own closing line, with its count and its failures; an exit code alone never passes. The wrapper first tries its rules on 26 made-up closing lines: empty output, a reduced count, a failure or a missing input behind exit code 0 are refused, full runs accepted. The loader script may differ by machine above the 17 checks that need no loader. The short and the full way of the r05 script have their own counts.
- **R1-F6** — `fixed` — commits: `69ee630025`
  The wrapper takes -Configuration and gives it to each script that declares it. Three rules check that Debug and Release both arrive, and a real Debug run without and with a Debug build showed that bin/Debug is what they read.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 | yes | pass | 670 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 1c9b8997436aec4f01ff4d2e43d98e2d5a17c9c878929a77c783a6fd59a66b78. Closing line: 48 pass, 0 fail, 2 not run because their recordings are not on this machine. |
| powershell.exe 5.1, one after another: scripts/Test-CityToolbarProneFocused.ps1, scripts/Test-CavalierDisplay.ps1 | yes | pass | 43 s, 14 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-RepairedHarnesses.ps1 -Configuration Debug | no | pass | about 2 min | Before the gate. Without a Debug build the scripts that read the built mod failed and named bin/Debug; with it they passed. |
| scripts/chunk7/Test-Chunk7OwnedPairsEvidence.ps1 | no | pass | 339 s | 1481 checks, 0 failed. Run alone, because it is too long for the list. |
| scripts/Validate-Source.ps1 | no | pass | a few seconds | 163 checks, 0 failed. |
| scripts/chunk7/Test-Chunk7NativeDiagnostics.ps1 | no | not_run | stopped by hand | Begun, and stopped by me at its tenth child. It calls 102 scripts and is no check for an ordinary change. It is not counted; the 15 of its children that were stale were each run by themselves. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
