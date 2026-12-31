# 0.3.9 release checks

The release source for `v0.3.9` is `4d9242b8cf5010f3b374ea56ffe32b3ef579611a`: the head of [riders of another size](../../../CURRENT.md) (#164), `e581d5e19c6f470e4b9fdc3caf746c746daced66`, with the version and documents. That head contains main at `39284f46`: 0.3.8 (`0f597283`) and its record. All checks below ran before #164 was merged.
The assembly version stays at 0.1.0.0 and the save format at schema 4. Not part of it: companion recovery (#174), Mounted Pounce (#179), barding (#176, #177, #181 to #191).

The owner ordered it on 30 December 2026, with the outside review of #164: "Address any items here then merge and cut a release. If there are problems I will circle back."

**One named check failed, and the owner released with it as an exception.** The repeated Riding Dog game (`small-enlarged`, 52913095104, `b00dcb08`) is **test-failed**: the game passed, the reader refused the left boot, covered to 0.337 where 0.25 are allowed. On 31 December 2026, with a second outside review, the owner wrote: "I authorize merging #164 and publishing 0.3.9 provided the remaining checks identified in the attached review pass, along with the release checks and final game run. Accept the left-boot clipping as a documented cosmetic exception. Preserve the failed result and existing threshold. Correct the PR description accordingly. Stop and report any other failure. Defer the boot repair to a separate PR." The checks the refusal had skipped pass on the original record ([details](../../../CURRENT.md)). The verdict and the limit stay.

**Two old scripts still fail** (named below). They were put to the owner before the merge, with the question "May I merge #164 and publish 0.3.9 with these two old test scripts still failing, as they did for 0.3.8?" Answer, 31 December 2026: "Yes, merge #164 and publish 0.3.9".

Budgets and logs: `release-0.3.9`; the change itself ran on `resized-riders-20261229`.

## Reviews

The outside review of `15da605e` found one P3 and made one remark, neither in the way of a playtest. Both are corrected (`8a0d89a1` to `ec5c8906`; [what and where](../../../CURRENT.md)).
Codex reviewed only these corrections in rounds 30 to 36. It found faults in the first four versions, all in poses of riders far too small, and passed `b00dcb08` in round 35. Round 36 read the account of the failed Riding Dog game: cause confirmed, four statements worded more narrowly afterwards. A second outside review of `5df3db7c` followed. The earlier approval archived in `docs/agent-reviews/pr-164` is of `6b0c3158` and does not cover the corrections.
Between the head of #164 and the release source only the version number and documents differ.

## Offline, on DATA

**The release source, all on the DLL of the package:**

- **Candidate** with the seat, ownership, action bar, Paw and Sword scripts: 13 of 13 steps in 7.38 minutes; no Kingmaker ran on the PC meanwhile.
- **Plan suite** in six parts: 1,125 cases, each run once; 6,225 different checks, none failed.
- **Crowded attack plans:** 4,744 passed, 0 failed.
- **Further scripts:** 131: the release selection of 0.3.8 and those that read the changed code. 129 passed; the others are named below. Among them is the interaction suite: 629 scenarios, none failed, and 848 with every scenario also played on foot as the measure.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.

### Scripts that fail, as in 0.3.8

They fail in the same place as in 0.3.8 and earlier; neither shows a fault of the mod.

| Script | First failure |
|---|---|
| `Test-Chunk6aEligibilityEvidence.ps1` | an archived game record, `phase3d-horse-scenario-evidence.json` of the run `c6a-envelope-a-obstruction`, is not on this PC; no assertion was reached |
| `Test-CityToolbarProneFocused.ps1` | one of its children, `Test-CityAreaAdapterBaseline.ps1`, compiles a test facade that never compiled |


## In the game, on OLD LAPTOP

| Plan | Run | Commit | Result |
|---|---|---|---|
| `horse-fades` | 52962290097 | `4d9242b8`, the release source, version 0.3.9 | **pass**, recovered from the laptop; the primary verdict is `unknown`, because GitHub kept no copy. |

The game and the reader both passed: a rider walks 10 m to a Huge Horse as Medium, with Enlarge Person lasting, with Animal Growth ending on the way (refused for the size, and a new order works), and with **Enlarge Person ending on the way** (mounts). Mods, settings and saves were verified as before. DLL built there `e702a62b...`, MVID `1074b700...`.
This game does not use the Riding Dog; the failed `small-enlarged` was not repeated until it happened to pass.

The 45 games of #164 before the correction, failed ones included, are in [CURRENT.md](../../../CURRENT.md).

## Not run in the game

- **The packaged file itself.** The laptop builds its own copy from the same source.
- A Gargantuan rider on a Colossal mount, riders several sizes too small for the Riding Dog, and spells cast by hand.
- What [0.3.8](../release-0.3.8/INDEX.md#not-run-in-the-game) and [0.3.7](../release-0.3.7/INDEX.md#not-run-in-the-game) left open.

## KingmakerMountedCombat-0.3.9-release-diagnostic.zip

- ZIP SHA-256 `2d49f5a4327900a83647bd78bcc5b1d70e084e4196186ed9c4b43a7d602c33bc`
- DLL SHA-256 `b55ab5a3fdf0ca0711f129518c7936c46d0932fc490f03d23ba4c3a9945c7121`
- DLL MVID `0d266475-84ba-48e1-8a33-a41b5964b6e2`
- Original manifest SHA-256 `4031d2f72571bcb1c444535f1fa290ae6c1c07437cfc3c2c0e6caa1673f45d24`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
