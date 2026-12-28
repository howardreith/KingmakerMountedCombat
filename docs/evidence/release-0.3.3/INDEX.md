# 0.3.3 release checks

The release source for `v0.3.3` is `1f26a68609d2994d1225f074f7b2a90c4ebb7547`: 0.3.2 (`97b2255e`), the mount's attack in a Mounted Charge (#153), the Mammoth's seat (#156, [cause and numbers](../../MAMMOTH-SEAT-PLACE.md)), and the version and
documents. Nothing of the companion work (#147, #148, #149). The assembly version stays at 0.1.0.0 and the save format at schema 4.

The owner ordered it on 27 and 28 December 2026: "I authorize the recommended merges", and "Yes, publish" to the question whether #153, #156 and #157 may be merged and 0.3.3 published if every check passes.

Budget and logs: `release-0.3.3`.

- **Independent review** (Codex, read-only) of the release source: no blocker and no fault in the mod. One major and three minor remarks concerned the reader of the charge test and two sentences; all are corrected in the
  last commit, which was not reviewed again. It changes no file of the mod, and the DLL is byte for byte the same.
- **Candidate** on the release source: PASS, with the seat, saddle, charge and Ranger list checks beside the ordinary ones. The installed game's contracts: 851 of 851.
- **The other offline suites of the usual release selection**, side by side on the same DLL bytes: 92 of 92 passed on `86d3f0d1`, among them the plan suite in six parts (1102 cases, each run once, none failed). After the last commit the cases of
  the changed charge test ran again and passed.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`. Its DLL is, byte for byte, the DLL of Candidate and of the suites.
- **Games on DATA, with this packaged file** (Kingmaker 2.1.7b, Unity Mod Manager 0.33.0), each after a development-scoped dry run:

  | Run | Mods | Result | What the run shows |
  |---|---|---|---|
  | `cav08-plan-bearboar-bear-charges-04` | Mounted Combat alone | PASS | Eight Mounted Charges; the Bear struck in each. Three ended beyond its ordinary reach of 2.370 m, at 2.381, 2.408 and 2.410 m, and it struck there too: the case of the repair |
  | `cav08-plan-dwarf-mammoth-04` | Mounted Combat alone | PASS | Dwarf and Human riders on the Mammoth, among them a left-handed one, one through a ride and one through an attack: every seat at the declared place |
  | `cav08-plan-saddle-legs-04` | Mounted Combat beside the 16 other installed mods, among them Call of the Wild, Favored Class and Gunslinger 0.0.140 | PASS | Women of two races and a man on the Horse and on the Mammoth, both legs on their own bones |

  After each game the installed mods, the saves, the game's settings and the mod manager's file were read again and were the same as before. The three games took 12 minutes. One earlier dry run was refused because the PC's screen was in a Remote Desktop session; no game started.
- **Games on OLD LAPTOP**, Mounted Combat alone (the laptop builds its own DLL of the same source):

  | Run | Commit | Result |
  |---|---|---|
  | `bearboar-bear-charges` 52207607460 | `93981459` | PASS: eight charges, the Bear struck in each, once from 2.375 m, 5 mm beyond its ordinary 2.370 m |
  | `dwarf-mammoth` 52207637519, `saddle-legs` 52209061020 | `93981459` | PASS, PASS |
  | `bearboar-bear-charges` 52227742791 | `86d3f0d1` | **Not a pass.** The Bear struck in all eight charges, but every run ended inside its ordinary reach (2.181 to 2.360 m), so the repair was not exercised. Where a run ends is chance |
  | `dwarf-mammoth` 52227764752, `saddle-legs` 52229432809 | `86d3f0d1` | PASS, PASS |

  Between `93981459`, `86d3f0d1` and the release source no file of the mod differs.

**Not run in the game:** the charge in turn-based combat and with a Boar (both covered offline), and the mod together with the current Tabletop Rules Expansion (0.0.221) or with Evocation Plus.

**Not everything.** The selection leaves out more than 400 test scripts, mostly of the finished persistence and turn-order campaigns; they belong to a Full qualification. After the
release five of them that touch combat ran on the release source and passed: `Test-MmrAttackOrdersFocused.ps1`, `Test-MmrHorseBiteFocused.ps1`, `Test-MmrHorseTripFocused.ps1`,
`Test-MountedShieldFocused.ps1` and `Test-MountedArcheryPlan.ps1`. In a sixth, `Test-MmrTbApproachFocused.ps1`, one check fails:
`chunk7/Test-Chunk7SmallManualWiring.ps1` loads the request validator without its folder. The fault is in that test and not in the mod; a repair waits in the roof draft.

Known not to run, as before: `Test-OrdinaryAttackControls.ps1` is blocked by a missing policy script; `chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` and `chunk7/Test-Chunk7ObservationLifetime.ps1` do not compile.

## KingmakerMountedCombat-0.3.3-release-diagnostic.zip

- ZIP SHA-256 `48880b12a2f8c94bf66c3c98d878c3ea746efdd6a82712c996d27c2cb05ba952`
- DLL SHA-256 `1be22eb61e8fd71dd9667af04e09b33aada5e9561c2b8e9bb9b9807bec0a1800`
- DLL MVID `7c658da5-1ecf-407d-9c89-1431b86fb611`
- Original manifest SHA-256 `ecbe6b704887f1a845c9ba3c02fc1680ad55767b0625cd9b95771c22cd9cbbe6`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
