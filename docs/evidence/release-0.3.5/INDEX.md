# 0.3.5 release checks

The release source for `v0.3.5` is `ea05e77a84e16ea99302a91632ff987c55fc6669`: 0.3.4 (`ab990e1f`) and its record, the repair for [a scene that ends a fight whose enemies attack again at once](../../ENCOUNTER-RESTART.md) (#163), and the
version and documents. The assembly version stays at 0.1.0.0 and the save format at schema 4. The interaction service (#161) is not part of it.

The owner ordered it on 28 December 2026: "This is accepted. Please merge this work and cut a new release."

Budget and logs: `release-0.3.5`.

## Offline

- **Independent review** (Codex, read-only): six rounds on #163 before its last corrections. All remarks were corrected. The corrections after the sixth round touch test readers, scenarios and texts only, and were not reviewed again.
- **Candidate** on the release source, on DATA: 13 of 13 steps, among them the restart scenarios and their reader, the mounted attack path, the charge ownership and the harness.
- **The other offline suites of the usual release selection**, on the DLL of the package: 102 jobs, all passed, among them the plan suite in six parts (1115 cases, each run once, none failed).
  Two of them, `Test-CavalierDisplay.ps1` and `Test-CavalierProfileRecoveryEntry.ps1`, refuse to start while a Kingmaker is open. They passed while none was; in the joint run, with another session's game open, they refused.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.

## Games on OLD LAPTOP

The laptop builds its own DLL of the release source. The packaged file itself was not started in a game: the installed game on DATA holds the owner's own playthrough.

| Run | Plan | Result | What the run shows |
|---|---|---|---|
| 52410003113 | `restart-tb` | PASS | A scene ends the fight in the rider's own turn and the next one begins at once: the rider strikes from the saddle in the first shared turn, rides up and strikes again in the next round |
| 52418958286 | `bearboar-bear-charges` | PASS | Eight mounted charges of an armoured dwarf on the Bear, in real time |
| 52415120180 | `turnwalk-controls` | **test-failed** (game PASS, reader FAIL) | One check failed, see below. The reader reported nothing against the other three cases |

After each game the laptop's mods, saves and settings were restored and checked.

### The failed check

After a full attack the Horse has one step left, up to 2.286 m. The next order to ride should be refused with "The mount has no movement available in this paired activation." In run 52415120180 it was admitted and ended at once with
"Mounted ground movement ended: Interrupt." Neither the rider nor the Horse moved, neither paid anything, and in the next turn they rode 3.68 m as usual.

- **Likely cause:** `MountedMovementState.Remaining` counts a step as used up only at exactly zero. The recorded step was 2.2859936 m long, 0.0064 mm short. The four earlier runs of this plan that were compared ended between 0.0003 mm beyond the
  limit and 0.0011 mm short of it, and were all refused properly.
- **Not from the repair of this release, as far as the code shows:** the movement state and its adapter are unchanged since 0.3.1, and the repair acts only when a fight starts or ends. The class, run by itself with varied frame lengths, left a
  small remnant in about 18% of the steps. That is a rough model; the fault was not reproduced in the game on an older version, and this run was not repeated.
- **Decision:** the owner was told of the failure and ordered the publication with it listed as a known issue, on 28 December 2026. It is to be corrected in the next version.

## Not run in the game

The fight against Irovetti itself, a Mounted Charge right after such a scene, the packaged file, and the mod together with the Tabletop Rules Expansion.

## KingmakerMountedCombat-0.3.5-release-diagnostic.zip

- ZIP SHA-256 `c1d67bafbca99fc0d123a28b01f13f2d6546f0ff7a40589490fe8931c8385962`
- DLL SHA-256 `a2c37d7b505557f748b350dc10b583e602da591b971d2eacfd20cf078e0a2897`
- DLL MVID `e3e11b87-e418-480f-b21f-9e88f2ec8868`
- Original manifest SHA-256 `3e1a31a3bc409a7a7708aee88f3d3c0df7171aaa6318ea41dd264331d2644f92`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
