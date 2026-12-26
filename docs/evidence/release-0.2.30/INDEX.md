# 0.2.30 release checks on DATA

The release source for `v0.2.30` is `a1fa0c25171fe3dda9a29c06fd293aebb0735735`. It contains #135, #130, #137, #138 and #144 at their reviewed heads
(`f8285a1f`, `8f4f8a44`, `7bc57236`, `22d8f87c`, `0c9070a6`). After #144 it changes the product version strings and documentation only; scripts and tests are
identical. The assembly version stays at 0.1.0.0 and the save format at schema 4.

The owner ordered the merge and the release on 2026-12-25 after playing Bear and Boar alpha 2: "The riders look good. I accept the saddle appearance." Pro had
reviewed the stack and found no release blocker. **This accepts the look. The exact file of this release has not been started in the game.**

Before the first merge the five heads were merged in order on top of main `fb8b0732` without touching a branch: no conflict, and the result is #144's tree
(`7a4d7855`).

Budget `release-0.2.30`, 90 minutes, extended once to 150 for the repeated dry run and recorded there (the release session's decision, not a number the owner named); logs in `analysis-cache/kmc-release-0.2.30`, scope declared there in `SCOPE.txt` before the first check.

- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 42/42 in 18.12 min on `a1fa0c25` (`candidate.log`): the 28 scripts of the 0.2.29 release and,
  for this work, `Test-MmrHorseSeatFocused`, `Test-SaddleChecks`, `Test-LeftHandSeatReader`, `Test-SteamLogRollover`, `Test-MountedAlpha2SeatAttachment`,
  `Test-Chunk7AttachmentSlotRuntime`, `Test-Finalize5CompanionReaders` and `Test-Finalize6Readers`. `Validate-Source.ps1`, part of it, checks both seat records against
  their hashes. The log also holds results of test scripts about themselves; they are not this gate's.
- `Test-CavalierPlan.ps1`, the shared plan suite, passed 1175/1175 on the same commit in another checkout, in 11.6 minutes with its build, outside the budget (`plan-suite.log`).
- `Package.ps1 -ArtifactQualifier release` passed on the same clean commit, and `Validate-Package.ps1` passed 12/12. The packaged DLL matches Candidate byte
  for byte; the archive holds `Info.json` (0.2.30) and the DLL, nothing else.
- The guarded `mod-load-smoke` **dry run** (`-WhatIf`) **failed once** and then passed in 59.8 min. Run `release-0230-smoke-01` ended after 63.6 min with "an external tree
  changed: runtime-evidence (files 6745->6704)": test suites of another session on this PC made and removed temporary folders there while it ran. Nothing in the
  release was at fault, and nothing in the check was changed. Run `release-0230-smoke-02` repeated it on the same package with those suites stopped. Neither launched or installed anything.
- No other check failed. No game was started for this release: **0 game minutes**.
- Not in the selection and failing before this release too: `chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` does not compile (see the 0.2.25 index).

## What earlier builds showed in the game

These results belong to their own builds, not to this package. The mod's own code is the same from `72287062` on, except for the version string.

- **OLD LAPTOP, Mounted Combat alone, that code:** nine plans passed, four on `72287062` and five on `67df9538`, among them a mounted Bear pair saved and loaded in a fresh
  process. `small-saddles` failed once on `72287062`, on two limits that measured the dog's bark; its reader was corrected and it passed on `67df9538`. All 33 saddle jobs took
  at least 100 game minutes, the nine passed ones 26 ([runs](../../MOUNT-SADDLES.md#in-the-game)). For the two reload jobs only the second of two launches is counted.
- **The owner** played alpha 2 (`6aeb6692`) and accepted the appearance.
- **Not run with saddles:** turn-based fights, area changes, Call of the Wild, Low and Medium texture quality, and the changed companion-names scenario.
- **Open from #138:** single runs of left-handed riders over the depth limits, both plans on the last build measured (`7ac10357`) included, and a left-handed human's shin deeper in the Mammoth in a
  sword strike ([measurements](../../LEFT-HANDED-RIDERS.md)).

## KingmakerMountedCombat-0.2.30-release-diagnostic.zip

- ZIP SHA-256 `d0616877a32d7242fd0d6664348b692bf7489599ddcc95622f6ef2457226e315`
- DLL SHA-256 `0476006a9c70ab555278b880af0057006f323c151d94b13a71d53fe16d966483`
- DLL MVID `c1f75a6e-4e34-4aa9-a70d-d6dd57594118`
- Original manifest SHA-256 `df975b328edaaff432379d1892bf2c150083dcf2a5929413f5c7b191eabfd87b`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
