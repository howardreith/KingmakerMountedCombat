# 0.3.7 release checks

The release source for `v0.3.7` is `42275382c1833d3a27ad1aece3377e24ac8cafa9`: main at `d057cb62`, that is 0.3.6 (`b818dca5`), its record and [the Cavalier's eleven companions](../../CAVALIER-MOUNT-INVENTORY.md) (#169), with the version and documents.
The assembly version stays at 0.1.0.0 and the save format at schema 4. Not part of it: resized riders (#164), lower overhead (#172).

The owner ordered it on 29 December 2026: "This is accepted. Merge and cut a release."

Budget and logs: `release-0.3.7`.

## Reviews

#169 had eight read-only Codex reviews and outside reviews. The last Codex review accepted it with findings; those were corrected and not reviewed again. Before the merge four kept games were read again with the final readers ([record](../cavalier-companions/INDEX.md)). The merge into main (`d057cb62`) has exactly the tree of the reviewed branch with its corrected records.
Between that tree and the release source only the version number and documents differ.

## Offline, on DATA, all on the DLL of the package

- **Candidate** on the release source: 14 of 14 steps in 5.3 minutes. A first attempt failed: four checks of `Test-Harness.ps1` found a process named "Kingmaker" on the PC and refused, as they must. Steam's log has no game at that time, three other sessions that worked on the PC did not start one, and it was gone when it was looked for. Where it came from is not known. The second attempt ran with a watch for such a process, and none appeared.
- **Plan suite** in six parts: 1,125 cases, each run once; 5,970 different checks, none failed.
- **Crowded attack plans:** 4,476 passed, 0 failed.
- **Further scripts:** 118, being the usual release selection and the scripts that read the changed code. 115 passed; the three others are named below. Among those that passed is the interaction suite: 608 scenarios, none failed, and 827 with every scenario also played on foot as the measure. `Test-CavalierDisplay.ps1` (57 checks) and `Test-CavalierProfileRecoveryEntry.ps1` (6 checks) ran while no Kingmaker was open, and passed.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.

### Three scripts that fail, as in 0.3.6

They fail in the same place as in 0.3.6, 0.3.5 and earlier; none of them shows a fault of the mod.

| Script | First failure |
|---|---|
| `Test-Chunk6aEligibilityEvidence.ps1` | an archived game record, `phase3d-horse-scenario-evidence.json` of the run `c6a-envelope-a-obstruction`, is not on this PC; no assertion was reached |
| `Test-CityToolbarProneFocused.ps1` | one of its children, `Test-CityAreaAdapterBaseline.ps1`, compiles a test facade that never compiled: 77 errors against 63 on its old base, 22 of them new, the same counts as in 0.3.6 |
| `Test-WorldOwnershipContracts.ps1` | `MissingFieldException: pairSaveReady`; the probe looks for a member that has had another shape since the 0.2.15 work |

## Games on OLD LAPTOP

The laptop builds its own DLL of the release source, and the game showed it as 0.3.7. The packaged file itself was not started in a game: the installed game on DATA holds the owner's own playthrough. GitHub's storage for results was full, so its official verdict for each run is `unknown`; the verdict below was recovered from the laptop's own copy.

| Run | Plan | GitHub | Laptop | What the run shows |
|---|---|---|---|---|
| 52548760104 | `elk-savechosen` | `unknown` | pass | A Cavalier who chose the Elk saves while riding it; the save is loaded in a newly started game; the same pair rides again, the rider well in the saddle in the pictures looked at |
| 52555555490 | `chosen-turns` | `unknown` | pass | A Bear chosen by a human of the Order of the Lion, in turn-based combat: mounted, a ride in one turn, one ordinary attack from the saddle in the next for one standard action, dismounted |
| 52560067528 | `world-use` | `unknown` | pass | A real loot bag, on foot and from the saddle, also called off by a ride, by Hold and by Stop |

After each game the laptop's mods and settings were restored and checked. The games of the companion work itself, on earlier commits, are in [their own record](../cavalier-companions/INDEX.md#games).

## Not run in the game

- Boar, Mammoth, Leopard and Monitor Lizard as a Cavalier's own choice, a Mounted Charge on a newly chosen animal, and the list in the creation of a new character or for the Order of the Paw on the screen.
- The packaged file, and the mod together with the Tabletop Rules Expansion.
- What 0.3.6 left open: doors, chests, traps, skill checks, people and corpses from the saddle.

## KingmakerMountedCombat-0.3.7-release-diagnostic.zip

- ZIP SHA-256 `04face8e8df10792b40d5d4accad92507e37b16f07f325078bc3f46ebf1cc049`
- DLL SHA-256 `364d3035bed539d09468fa538cf1c676ce7b7ef4d2fd8e6d35f6cb0800dbc6a8`
- DLL MVID `888cb898-b625-4053-8c71-2bd18a27c025`
- Original manifest SHA-256 `07d0d95f1435b69801ffd754c781bd3cc2af9e808b1819246a72156196865c2d`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
