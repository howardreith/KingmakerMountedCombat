# 0.3.2 release checks

The release source for `v0.3.2` is `97b2255e743d94698935185438911e4a36dac082`: 0.3.1 (`20f92e96`), the repair of the Ranger's companion list (#154, [cause, rule and limits](../../RANGER-LIST-OTHER-MODS.md)), and the version and documents. The
assembly version stays at 0.1.0.0 and the save format at schema 4.

The owner ordered it on 27 December 2026, after the question whether `small-saddles` and `turnwalk-alone` may run on DATA: "Run those, and if it goes well, merge and cut a new release."

Budget and logs: `evocationplus-20261226`.

- **Independent review** (Astra, read-only): six rounds in all, three of them on the release source. No fault in the mod in the last four. They corrected the evidence reader of one in-game scenario, the
  rollback text and the name of the log in the notes. The last correction, one line of that reader, was not reviewed again.
- **Candidate** with the selection of 0.3.1 and the two Ranger list checks: 47/47 in 27.87 min on `95b74d8e`, beside the other suites. On the release source itself: 11/11 in 5.2 min. Between the two commits only the
  evidence reader, its test and two documents differ.
- **The other offline suites**, side by side on the same DLL bytes: 58 of 58 passed, among them the plan suite in six parts (1102 cases, each run once, none failed).
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1` 13/13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.
- **Games on DATA, with this packaged file** (Kingmaker 2.1.7b, Unity Mod Manager 0.33.0), each after a development-scoped dry run:

  | Run | Mods | Result | What the log and the run show |
  |---|---|---|---|
  | `cav08-plan-small-saddles-04` | the 16 installed mods, Call of the Wild among them | PASS, 3.4 min | Ranger list `base=7`, no addition; the Cavalier registered; Halfling Cavaliers rode the Riding Dog, the Horse and a grown Horse |
  | `cav08-plan-turnwalk-alone-04` | Mounted Combat alone | PASS, 2.8 min | Ranger list `base=12`, no addition; the Cavalier registered; the mount walked 4.4 m, 4.0 m and 2.0 m in turns |

  After each run the Mods folder, the saves and the mod manager's settings were the same as before.
- **Games on OLD LAPTOP, of this release source** (the laptop builds its own DLL): `small-saddles` 52120513639 and `turnwalk-alone` 52123095782, both PASS.

**Not run in the game: Evocation Plus itself.** Neither PC has it, and its GitHub page offers no build. Its list was checked offline with the compiled mod and the game's own blueprint types.

Not in the selection, as before: `Test-OrdinaryAttackControls.ps1` is blocked by a missing policy script; `chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` and
`chunk7/Test-Chunk7ObservationLifetime.ps1` do not compile. The 60-minute dry run of `mod-load-smoke` was left out, because the packaged file itself ran in both games.

## KingmakerMountedCombat-0.3.2-release-diagnostic.zip

- ZIP SHA-256 `70f999a98f32e4bc9e971c84570fe8ebaba0d43eb72de860ead902de45fb3129`
- DLL SHA-256 `0df73da11f0d3701ff603f766b53e831a3a92c8c102020a95e324250a5e3038c`
- DLL MVID `8ebb961f-1167-4680-8a49-3b3726f0ebd2`
- Original manifest SHA-256 `d434ce247aad40dd6eec39b310cadbeda20c2c9f897d301e9e43c56b8cc1d0ab`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
