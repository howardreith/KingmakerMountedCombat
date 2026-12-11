# Release 0.2.19 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, nothing else edited. Hash the Git blob, not a
Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.19/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.19-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `d89f2e24` (clean worktree, local alias branch `codex/mounted-combat-release-0219-native`), written beside the mod ZIP | `6734d5ebd90ded7cb31673ce376fb552f9a615904e51a99786f323570013bc18` | `7bb45680e5a6d66a8f527225beab98de88a6c94f8dc1e2543fff2baefc663a3e` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` at `d89f2e24` on the frozen mod ZIP `5c76ee37...` | `2a57af86a7f28d746142efba700c6287fa7e6ffda52e9b3e2fd44d1c04fd58a4` | `97cb2fc5ba1b6b7b60f3d8314a9c016489324fc9b87853ee26bbab59dce77f80` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `a30e7fa7161951f90400bf75094625f0c71a1106f3e5e41934ad41ab1aebe8c6` | `05210a83f7b80fa8a34e06f89b00f8b504ce07493a4107aeb505e30fc4fde7d5` |

**Startup smoke: not run.** The owner decided on 2026-12-11 to publish without a live run on the installed game, which holds
the owner's playthrough. No game process was started for this release and nothing was staged into the Mods folder.
The launcher's `-WhatIf` qualification of `mod-load-smoke` on the exact ZIP passed on its second start (`Runtime WhatIf
purity PASS`: no evidence, lock, transaction, Mods, process, game or save mutation; lab log `release-smoke-dryrun-2.log`,
SHA-256 `9b6e534136bfd4958f89e27f575bc3e7ec3c16f9d23b0f0d7a4be34add947e1d`). Its first start refused with `Runtime state is
ambiguous: Kingmaker=1` while another lab's private game copy was running (lab log `release-smoke-dryrun.log`, SHA-256
`86bd5bd0f9625b741eb3125040201d6b6e1d02174e28e8242ff812bf1d443911`); nothing was launched, staged or written by either.

Validator: mod 12/0. No observer ships with 0.2.19 (as for 0.2.16 to 0.2.18).
