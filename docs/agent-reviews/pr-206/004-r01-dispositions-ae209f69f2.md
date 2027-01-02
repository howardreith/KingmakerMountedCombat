<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-09-lion-20261231180107-e51d key=r01-dispositions-ae209f69f2 part=1/1 sha256=ae209f69f27e560726502c9cc51c9c1ad4d62a132445bd1d9c5117c5f3ecd082 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `8ec4edf5d3336af7e26863930c3cb11e6b983731`

- **R1-F1** — `fixed` — commits: `8ec4edf5d3`
  The stand-ins are gone. CavalierLionWild.cs loads CallOfTheWild 1.14.4c-2.1 by its SHA-256 (4ebf8e1e...) and runs its own RemoveShieldACBonus, RemoveShieldACIfHasShield, SuppressBuffsCorrect, UnitPartBuffSuppressSaved and its own patch of Buff.Activate. Five saves (a fear that frightens, one that does not, a fright without the descriptor, an unrelated and an ambiguous one) are crossed with the mod present and absent, with no Heart, the game's Heart, that mod's Heart and its Intellect Fortress, and with another reroll present; dice, Charisma and the resulting condition are printed for each. Finding: that mod rewrites Unbreakable Heart so that it holds down nothing, and the ally then rightly rolls twice. The production code reads the suppression itself and needed no change; the texts are corrected. What was read from that mod's code and not run is named.
- **R1-F2** — `fixed` — commits: `8ec4edf5d3`
  Right, a fault of the whole case and not only of the Lion's part. For the overlap of a recognized shield-stripping penalty and Brilliant Energy the shield is now given back once, for the larger of what the two really took. The absolute armor class is checked: 10 + shield 1 improved to 2, stripped and bypassed, gives 10 (9 before). Also with +5 shields, with a late shield that stacks and one that does not; single removals, an independent modifier and a penalty of an unknown name stay as the game has them.
- **R1-F3** — `fixed` — commits: `8ec4edf5d3`
  The feedback is settled when the armor class is finished. The printed lines come from the game's own StatModifiersBreakdown, which makes the log's text: +2 for a full bonus, +1 beside a +1 shield, no Lion line when a stronger late shield displaces it or the attack bypasses it. A missing, double or wrong line fails, over the same 224 cases. The ally's sheet and icons are read before and after: unchanged, no lasting bonus, no icon, because the bonus exists only within that one attack; the document says so. Not seen: the log window on a screen.
- **R1-F4** — `fixed` — commits: `8ec4edf5d3`
  The extract is in the repository, made by a script from the run's own files: hashes of request, game result, runner result and transactions; commit, DLL, loader, package, plan and manifest; every attack, target, hit points, swift action, debt and next turn; the general checks and the four cases; and the restoration with the digests of mods and saves before and after, which are equal. It shows the debt owed in the enemy's turn and taken by the next native turn. GitHub's verdict 'unknown' stays beside the recovered pass, and the run was not repeated.
- **R1-F5** — `fixed` — commits: `8ec4edf5d3`
  Test-CavalierPlanReader.ps1 runs this one reader with its offline worlds: 4 sound ones and 19 that must be refused, in about half a minute, with the helpers and the case file of the large script, which it does not change. It is part of this candidate's checks. Both deviations stay written down: the large script ran 4244 s against the ceiling of 30 minutes, and the run on the laptop came before an independent review. Nothing has been run in a game since.
- **R1-F6** — `fixed` — commits: `8ec4edf5d3`
  The warning now names Redirect Attack and the missing method, once per loss. The removal probe checks the text, the +2 that stays and that nothing is spent.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CavalierLion.ps1 | yes | pass | 496 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 f9b1c5ebe504fa6e6773cd6af1ef77e49eaec48537daa6bb6a36cbc6e28af007. 52 checks, 151 in the Lion's probe and 84 in the redirect's. The log prints armor class, log lines, sheet, dice and Charisma of every case. |
| powershell.exe 5.1, one after another: scripts/Test-CavalierPlanReader.ps1, scripts/Test-MountedShieldNativeContract.ps1, scripts/Test-CavalierCotw.ps1 | yes | pass | 25 s, 6 s, 65 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CavalierLion.ps1 on the version of round 1 (0a0fe9a41) | no | fail | about 15 s | Expected failure of the reviewed version: 17 checks of the probe; with the real classes 110 of 224 armor classes and 98 log cases were wrong. |
| scripts/Test-CavalierLion.ps1 on released main c24da019 | no | fail | about 15 s | Expected failure of the unrepaired build: 23 checks of the Lion's probe and 3 of the redirect's. Every number is in docs/evidence/known-issues-2/lion-checks.txt. |
| scripts/Validate-Source.ps1 | no | pass | half a minute | 167 checks, 0 failed. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
