# 0.3.1 release checks

The release source for `v0.3.1` is `5895eebcbca9da5bcb17604154017ddb19c80520`: 0.3.0 (`122db58e`), the repair of walking in turns (#150 at `d51626a7`), two corrections in the offline
plan suite, and the version and documents. The mod's change is the place of two hooks in one constructor ([cause](../../TURN-WALK-HOOK.md)). The assembly version stays at 0.1.0.0 and the
save format at schema 4.

The owner ordered it on 2026-12-26: "Yes, finish the walking repair and release it as 0.3.1".

Budget `cavalier-sprint08-20261220`; logs in `analysis-cache/cavalier-r5-claude-20261223`.

- **Independent review** (Astra) of the whole difference from 0.3.0: no fault in the repair, no hook of 0.3.0 depends on the former order, and a failure is rolled back as before. It
  corrected one line of the notes. Recorded without a repair: the engine of the test plans, given a step with both `refuse` and `step` past the script that refuses it, would ignore `refuse`.
- **Candidate** (`Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker`), with the new `Test-PatchOrder.ps1`: passed 45/45 in 16.56 min. A first start stopped at that check, because the tier had been
  started under PowerShell 7: the build receipt sorts file names, which PowerShell 5.1 does differently. Nothing in the check was changed.
- **The other offline suites**, side by side on the same DLL bytes: 57 of 58 passed, among them the shared plan suite in six parts (1102 cases, each run once, none failed).
  `Test-TierSelection` **failed**, because its sample repository did not hold the new check. The commit after the release source adds it; the test then passed 30 of 30.
  `Test-PackageAdmissionAndReuse`, which uses the same tier script, passed 67 of 67 on that commit.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1` 13/13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.
- **Games on OLD LAPTOP, of this release source** (the laptop builds its own DLL from it, so its bytes differ from the packaged file):

  | Run | Mods | Result | The mount's walks |
  |---|---|---|---|
  | `cav08-plan-turnwalk-alone-04`, 51961666651 | Mounted Combat alone | PASS, 2.2 min | in turns 4.0 m, 4.0 m on the next turn, and a step of 2.0 m after both had attacked |
  | `cav08-plan-turnwalk-controls-04`, 51964785471 | Mounted Combat alone | PASS, 2.2 min | real time 6.0 m and 5.9 m, on foot as before; in turns a step of 2.3 m, then the order is refused with nobody moved, and 3.7 m on the next turn |
  | `cav08-plan-turnwalk-tabletop-04`, 51965861451 | with Tabletop Expansion | PASS, 2.1 min | in turns 4.0 m, 4.0 m and a step of 2.0 m |

  All three used one DLL, `c0f69ca3b2e5ae81829be2abdf9ea3223a97679d3f767f9e570d53414526e72d`.
- The packaged file itself was not started in a game. The 60-minute dry run of `mod-load-smoke` was left out.

Not in the selection, as before: `Test-OrdinaryAttackControls.ps1` is blocked by a missing policy script;
`chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` does not compile. Not run in the game: switching the mod off and on in one session.

## KingmakerMountedCombat-0.3.1-release-diagnostic.zip

- ZIP SHA-256 `c8a5520004cf946c9623721e7ab20aaba811dab10f0f73ef713c733253c6d342`
- DLL SHA-256 `a5d97f37ae1a6a54e6be0ddfc9d65a162e6ab7ea9ff28bd1ee8fc90f45e1bc62`
- DLL MVID `7b8bf518-9cc0-43b3-b0a3-401e90d6895d`
- Original manifest SHA-256 `eaa15f971e9044e819b79f26a4feb1f6142afaf80b98f71bc325e669822da808`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
