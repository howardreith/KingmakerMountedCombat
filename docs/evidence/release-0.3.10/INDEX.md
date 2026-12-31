# 0.3.10 release checks

The release source for `v0.3.10` is `2e5f8e20e744274ce9ecb95995f708d65e87942b`: main at `c24da019bf86d30ce720c542eb220b54a1e83ce2`, that is [0.3.9](../release-0.3.9/INDEX.md), its record and [mounted Pounce](../../CHARGE-INTERACTIONS-SURPRISE.md#mounted-pounce) (#179), with the version and documents.
The assembly version stays at 0.1.0.0 and the save format at schema 4. Not part of it: companion recovery (#174), barding (#176, #177, #181 to #191).

The owner ordered it on 30 December 2026, with the outside review of #179: "This is approved for merge. Either cut your own release or make your release part of the other thread's release if that is still convenient."

**Two old scripts still fail** (named below). They were put to the owner before publishing, with the question "May I publish release 0.3.10 on GitHub with `Test-Chunk6aEligibilityEvidence` and `Test-CityToolbarProneFocused` still failing?" Answer, 31 December 2026: "Yes, publish 0.3.10 if only those two fail but make a note that they're failing so we circle back and fix them."

Budgets and logs: `release-0.3.10`; the change itself ran on `mounted-pounce-20261230`.

## Reviews

Codex reviewed the whole of #179 in six rounds and passed `88257867` as ready for the owner ([its reports](../../agent-reviews/pr-179/)). An outside review then approved the merge, with two remarks that do not block it. Both concern test and diagnostic code and are left open: the reader of the test plans would refuse a lawful single attack by a mount that lost its move action on a turn, and the controller keeps the last finished command only for a diagnostic number.
0.3.9 was merged in afterwards. Its five conflicts were in test plans, their reader, diagnostics and one document, never in the code of play, and this merge had no review of its own. Between main and the release source only the version number and documents differ.

## Offline, on DATA

**The release source, all on the DLL of the package:**

- **Candidate** with the seat, ownership, action bar, Paw, Sword and Pounce scripts: 14 of 14 steps in 15.19 minutes; no Kingmaker ran on the PC meanwhile.
- **Plan suite** in six parts: 1,355 cases, each run once; 6,287 different checks, none failed.
- **Crowded attack plans:** 4,804 passed, 0 failed.
- **Further scripts:** 133: the release selection of 0.3.9 and those that read the changed code. 131 passed; the others are named below. Among them is the interaction suite: 629 scenarios, none failed, and 848 with every scenario also played on foot as the measure.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.

### Scripts that fail, as in 0.3.9

They fail in the same place as in 0.3.9 and earlier; neither shows a fault of the mod.

| Script | First failure |
|---|---|
| `Test-Chunk6aEligibilityEvidence.ps1` | an archived game record, `phase3d-horse-scenario-evidence.json` of the run `c6a-envelope-a-obstruction`, is not on this PC; no assertion was reached |
| `Test-CityToolbarProneFocused.ps1` | one of its children, `Test-CityAreaAdapterBaseline.ps1`, compiles a test facade that never compiled |

**To be fixed,** by the owner's order. What each needs:

- `Test-CityToolbarProneFocused.ps1`: its broken child has to compile or go. The open draft #209 removes the child and calls the repaired area-restore harness instead; not merged and not checked here.
- `Test-Chunk6aEligibilityEvidence.ps1`: five recorded game runs that are not on this PC. #209 only makes it say so (`MISSING INPUT`, no pass). To pass, it needs the old recordings back or new ones; otherwise the owner decides whether to retire it.

The standing note is in [current known issues](../../CURRENT-KNOWN-ISSUES.md).

## In the game

On OLD LAPTOP, Mounted Combat alone, on commit `7da62d79`: 0.3.9 and #179 together, still under the version number 0.3.9. The release source has the same code but for the version number.

| Plan | Run | Result |
|---|---|---|
| `chosen-pounce` | 52971001492 | **pass**, recovered from the laptop; the primary verdict is `unknown`, because GitHub kept no copy. |
| `pounce-cases` | 52974620419 | **pass**, recovered from the laptop; the primary verdict is `unknown`, for the same reason. |

The game and the reader both passed in both. In the first the Smilodon charges on its turn: one bite, four claws, one sword blow of the rider. The second plays the 14 special cases with the Smilodon in real time and on turns. Mods and saves were restored. DLL built there `f86000b0...`, MVID `a1c2babd...`.

The games of #179 before 0.3.9 was merged in, failed ones included, are in [the record of the change](../../CHARGE-INTERACTIONS-SURPRISE.md#mounted-pounce).

## Not run in the game

- **The packaged file itself.**
- A blow of the Pounce that an effect turns to another creature.
- What [0.3.9](../release-0.3.9/INDEX.md#not-run-in-the-game) left open.

## KingmakerMountedCombat-0.3.10-release-diagnostic.zip

- ZIP SHA-256 `702e93b529d0b5423684cc2c46db5bae43b35679d2c7b3de9c302b9672605afc`
- DLL SHA-256 `3e99f992fcca2d1b72fd782d259b4a1ebd88eb818c95708dddf55bbc603ca84d`
- DLL MVID `1818c324-8af9-42a8-b1a5-7166d63fc6d9`
- Original manifest SHA-256 `839e6de872d6c2af27a575067958ce41bd8ddfa810f5a2dc1d55f24f32c7cd92`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
