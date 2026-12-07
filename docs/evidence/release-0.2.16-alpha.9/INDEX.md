# Release 0.2.16-alpha.9 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, a byte-order mark dropped, nothing else
edited. Hash the Git blob, not a Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.16-alpha.9/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.16-alpha.9-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `94eddd80` (clean worktree, local alias branch `codex/mounted-combat-alpha9-native`), written beside the mod ZIP | `d8bdfde7a6e44cb46be8e452f284f248b512ce9d6332ecad2e303cccf4e96044` | `acd18fd501165766635b76be71516ee4c991f3566190c784ba07b7a8c0924057` |
| `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip.manifest.json` | the 0.2.16-alpha.2 packaging run at `7a9861a5`, reused unchanged (the observer source is unchanged since then) | `539dfa99ae93db2dfaa4d9e26b854d4bf47fa63d780c53e2f6f77502aeec0940` | `da0a77aa00e0bb7c6a26a3ddbaf7f0c092317b52bb388376a6a270bc9ba096bd` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` (this checkout at `94eddd80`) on the frozen mod ZIP `cf226621…` | `7a5cfb5eb13b630ccdddcc83d5893637479941deb0120f111ddb0ae1bc0eed34` | `941d13b13ac2722a7f1405cedd026f5bbd12db0e1984f282d03da9834ad6910d` |
| `validate-observer-frozen.txt` | `scripts/Validate-ObserverPackage.ps1` on the frozen observer ZIP `2c0fe382…` | `c2f3081d00c329af5ce368619576f42a0f7ce63176d08861947d3e1d86a19138` | `150abb82730c486f203daf8b994bbb6bb9ae84cdcc7cd2a6c32b38760701cbdb` |
| `smoke-alpha9-smoke-1-runtime-game-result.json` | the game side of guarded run `alpha9-smoke-1` (`scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke`) | `18725a71c04baf5802fff5439b89c3884ea20a57ede53cf081fedf0d5ebae5b0` | `11a04326dab63bcca12458479c304633cde887c2685cc36fecfe34cefeca1f87` |
| `smoke-alpha9-smoke-1-runtime-result.json` | the launcher's verdict for that run | `9ada4163ee6b229c18def04a0e3168089282b0b5d4b1f71ffb1a448f982219b5` | `19376082363d2628fbb8a41ab34f920e757ecb9065a060ee428c9f7845a22d60` |
| `smoke-alpha9-smoke-1-orchestration.json` | the launcher's orchestration record for that run | `91749a45a17e5825b8ccb36ce25c0ebd15f6c13cfaf0a75521e97f81ff6baf71` | `3104541babb6aa2231bd38bd823e3d5188fd95e6196784acf1f0e88ff10d17ef` |
| `smoke-alpha9-smoke-1-transaction-state.json` | the run's durable transaction state after the guarded recovery attempt | `504e9271e7db73162a259552f28fbf72c0e16de77bb88301c4d0b6f3af2dd267` | `114677cf1d86d32af15544b9cf9f3fa2098cec75fc8970e8f392ae6981b07167` |

**Startup smoke `alpha9-smoke-1`.** Game side PASS: Kingmaker 2.1.7b (Assembly-CSharp MVID `07fa1e4d…`), UMM 0.33.0,
Harmony12 1.2.0.1, mod `KingmakerMountedCombat` 0.2.16-alpha.9 with DLL `42623807…a132aea` (MVID `cf9acd0c…`), no errors.
Launcher verdict FAIL, solely the Mods restoration: one runtime write by another mod, ZFavoredClass's own
`loaded_blueprints.txt` (the run's copy `8d4e3fbd…` lacks the same three Gunslinger archetype lines as in alpha8-smoke-1),
was quarantined and the live Mods tree returned to its pre-run snapshot (the live file is the pre-run `590ca0e2…`). Mods
digest `d3ba94b1…` and save inventory digest `6a8a8ad1…` were identical before and after, and an independent recomputation
after the guarded recovery attempt matched both. This is exactly the result the owner allowed in advance ("Yes, if exactly
that"). The owner separately authorized clearing the run's lab lock ("Clear it (Recommended)"). Startup only: no save,
area, unit or combat was exercised.

Validators: mod 12/0, observer 8/0. The observer manifest and validator output are byte-identical to those recorded for
0.2.16-alpha.2, 0.2.16-alpha.7 and 0.2.16-alpha.8.
