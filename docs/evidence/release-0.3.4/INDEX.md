# 0.3.4 release checks

The release source for `v0.3.4` is `ab990e1fd919ae0cb071899e09a2a4177cc12dbc`: 0.3.3 (`1f26a686`) and its records, the six companions (#147), the matched evidence for left-handed riders (#148), the dwarf's reload route (#149), the
dismount under a roof (#159), the Horse's place for the rules (#160), the repair for [growing mounts](../../GROWING-MOUNTS.md), and the version and documents. The assembly version stays at 0.1.0.0 and the save format at schema 4.
The interaction service (#161) is not part of it.

The owner ordered it on 28 December 2026, with Pro's second review: "This is accepted by me. Please go beyond a playtest and merge all of this work and cut a release incrementing the version number."

Budget and logs: `release-0.3.4`.

## What Pro's second review asked for

| Point | Done | Shown by |
|---|---|---|
| The simulated roof only as an explicitly chosen test variant; the ordinary area change without one | Yes | 52355102489 with the roof, 52358565686 without; `Test-RoofDismountReader.ps1`, 28 checks |
| The dwarf's reload test refuses the shift from 47 to 23 cm; a new run | Yes. It refuses it in the drawn place, between the two units, after the pictures and between two loaded seats | 52350021024: 0.468 m after the load, after the area change and after the second mounting; `Test-DwarfHorseReload.ps1`, 164 cases |
| Mounted while Huge and still mounted as the growth ends; both directions, repeated cycles, saddle, on foot again | Yes | `horse-held` and `mammoth-held` on OLD LAPTOP, `horse-held` on DATA |
| Attacks at the edge of reach behind a Huge Horse, without raising the 75 cm | Yes. The fault was real: the old code refused the strike and the Horse had to step | 52342411189 (old code), `horse-rear` on both PCs |

## Offline

- **Independent review** (Codex, read-only), three rounds: the growth repair (seven remarks), the joined code (no fault in the mod; four gaps in tests, three sentences) and the answers (five remarks, two of them new checks that would have
  refused sound runs). All were corrected but these, which are accepted and documented: effects that cling to a rider on the Mammoth are now sized as on foot; the rider's place can lag by one frame while the size changes; in real time a
  Horse that left its place and came back within one unchanged moment of an order would not be seen. The commits after `947fa805` (readers, their tests and texts, no file of the mod) were not reviewed again.
- **Candidate** on the release source: 16 of 16, with the seat, saddle, charge, Ranger list, roof, reload and growth checks beside the ordinary ones.
- **The other offline suites of the usual release selection**, on the DLL of the package: 94 jobs, all passed, among them the plan suite in six parts (1115 cases, each run once, none failed). Two of them refuse to start while a Kingmaker
  is open, as it was in another session; both were repeated and passed. Seven more suites that touch combat passed too, among them `Test-MmrTbApproachFocused.ps1`, which failed for 0.3.3 through a fault of its own.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites; two further builds gave the same bytes.

## Games on DATA, with the packaged file

Kingmaker 2.1.7b, Unity Mod Manager 0.33.0, each after a development-scoped dry run:

| Run | Mods | Result | What the run shows |
|---|---|---|---|
| `cav08-plan-horse-rear-01` | beside the 16 other installed mods, among them Call of the Wild | PASS | An enemy straight behind a Huge Horse, 2.718 m away at a reach of 2.673 m: struck in real time and in the rider's turn with the Horse unmoved and no movement spent |
| `cav08-plan-horse-held-01` | the same | PASS | Mounted on the Huge Horse, still mounted as the growth ended, grown and shrunk once more, on foot: own size at every step, one seat, one place for the rules |
| `cav08-plan-bearboar-wolf-01` | Mounted Combat alone | PASS | A dwarf on the Large Wolf: standing, walking, running, turning, mounted again |

After each game the installed mods, the saves and the mod manager's file were read again and were the same as before. An earlier dry run was refused because the run list named the wrong set of mods; no game started.

## Games on OLD LAPTOP

The laptop builds its own DLL of the same source. No file of the mod differs between the commits named here and the release source, except in the two marked runs of the old code.

| Run | Commit | Result | What the run shows |
|---|---|---|---|
| `horse-rear` 52342411189 | `f3fcde30`, **old code** | FAIL, as expected | Rider's place 0.709 m ahead; the strike was refused from where the pair stood, and the Horse stepped 28 cm in real time and 18 cm in the turn |
| `horse-held` 52342444995 | `f3fcde30`, **old code** | FAIL, as expected | After the growth the rider is drawn at 0.66 of their size; a knee 5 cm in the coat |
| `horse-rear` 52345458490, 52372568774 | `6a4f032f`, `ab990e1f` | PASS, PASS | As on DATA |
| `horse-held` 52345637020 | `6a4f032f` | PASS | As on DATA |
| `mammoth-held` 52347267013 | `6a4f032f` | game PASS, **reader FAIL** | The reader took a number for text. Read again with the corrected reader it passes |
| `mammoth-held` 52360071314 | `ab990e1f` | PASS | Own size at every step; the place keeps its distance from the back, 37 cm behind the Mammoth's point when Huge, 23 when Large |
| `horse-grows` 52365909284 | `ab990e1f` | PASS | Grown and shrunk during the ride, mounted once more while Huge |
| `mammoth-grows` 52368786330 | `ab990e1f` | game PASS, **reader FAIL** | The Huge Mammoth trumpeted, its back sank by 19 cm, and the reader measured the rider against the coat. The rider was where they belong, 3.51 m over the ground |
| `mammoth-grows` 52381988692 | `389a0199` | PASS | The repeat with the corrected reader, which asks the hips' own height to 3 cm and refuses both old faults. This commit is in the record's pull request and not in the package; it changes test files only |
| `horse-point` 52370149023 | `ab990e1f` | PASS | One place for the rules after every mounting |
| dwarf's reload 52350021024 | `947fa805` | PASS | Saved, loaded in a fresh game, carried to another area, on foot, mounted again: 0.468 m each time, hips 13.0 cm over the coat |
| Bear, area change under a roof 52355102489 | `44a3eb48` | PASS | The game proposed the roof at 17.56 m; the rider was set down at 13.79 m on the ground and walked on |
| Bear, area change without a roof 52358565686 | `44a3eb48` | PASS | The ordinary transfer |
| `bearboar-dog` 52375223544 | `ab990e1f` | PASS | A dwarf on the Large Dog |
| `bearboar-wolf-small` 52377351955 | `ab990e1f` | PASS | Small riders on the Wolf |
| `bearboar-bear-charges` 52379594325 | `ab990e1f` | PASS | Mounted Charges from the Bear |

## Not run in the game

Ekundayo, a random encounter on one of the six animals, Half-Orcs on them, tall riders on the Wolf and the Leopard, a real roof, a Halfling, Gnome or dwarf on a growing Horse, a save while the mount is Huge, and the mod together with the
current Tabletop Rules Expansion (0.0.221), which is not installed on DATA. What each of the six animals went through is in [its own list](../../COMPANION-MOUNTS.md); most of those runs were made before the release source.

## KingmakerMountedCombat-0.3.4-release-diagnostic.zip

- ZIP SHA-256 `d2da59934c97b9bfdc511d0b03def7a23e6cfe9c7d61d7ae2fe3c310ff9c7df2`
- DLL SHA-256 `18442cd96c365ca1ecf54759e3299a0544f84d86b38e76440cb68c6f1173f16d`
- DLL MVID `1b21dd42-150c-45d9-94f0-978420d13b4b`
- Original manifest SHA-256 `e271250da04c394e8186891351808f1edb64890e734210cd9ce1062516203f25`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
