# Release 0.2.16-alpha.8 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, a byte-order mark dropped, nothing else
edited. Hash the Git blob, not a Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.16-alpha.8/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.16-alpha.8-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `cf10af4d` (clean worktree, local alias branch `codex/mounted-combat-alpha8-native`), written beside the mod ZIP | `07d8ac453f7f3159f026fc065f3ccb59ce1f0869b6dea37b3a5729d7362ed2ae` | `9dc05e476b5d738fbf84dde7c31bb83810aecc42329ad8c522841caead194b02` |
| `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip.manifest.json` | the 0.2.16-alpha.2 packaging run at `7a9861a5`, reused unchanged (the observer source is unchanged since then) | `539dfa99ae93db2dfaa4d9e26b854d4bf47fa63d780c53e2f6f77502aeec0940` | `da0a77aa00e0bb7c6a26a3ddbaf7f0c092317b52bb388376a6a270bc9ba096bd` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` (this checkout at `cf10af4d`) on the frozen mod ZIP `d59535f8…` | `214f73cc7c10610d21db9dfdff44819dbb2ab513fcbbdd645869d535c5253069` | `a07549249a453851ad8b5ade537e07a94614553779f3337e6e5c3d9999b6d3b4` |
| `validate-observer-frozen.txt` | `scripts/Validate-ObserverPackage.ps1` on the frozen observer ZIP `2c0fe382…` | `c2f3081d00c329af5ce368619576f42a0f7ce63176d08861947d3e1d86a19138` | `150abb82730c486f203daf8b994bbb6bb9ae84cdcc7cd2a6c32b38760701cbdb` |
| `smoke-alpha8-smoke-1-runtime-game-result.json` | the game side of guarded run `alpha8-smoke-1` (`scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke`) | `086bc82d04112d56e3ca1ccfe25f5889cf65cfdc4ad4992a9c4663102299e1c1` | `d964c1c6eeef7abcb6a3021125ed391868998b97f9032c7ad79f11fa4bf77113` |
| `smoke-alpha8-smoke-1-runtime-result.json` | the launcher's verdict for that run | `46f030ea5dd13bfa724a0257cf61b15bb64b39be9d8b4d24db5f4333153c55ad` | `8db0c268745c7379b517315cadbba4c45a5da35d481c02ed909c6aa998d2c9f9` |
| `smoke-alpha8-smoke-1-orchestration.json` | the launcher's orchestration record for that run | `9274d36f6f97c29c9b09638b22356aab216a3531a8d9077133e08a1e25226c5a` | `10d6551a349c2f332d6e8b5a513f3382b0d3dc768df074bb5db83d077c67ab82` |
| `smoke-alpha8-smoke-1-transaction-state.json` | the run's durable transaction state after the guarded recovery attempt | `fc4a19c7b877e903e6b48720a1b6305ca6a69e3c5cb39e9293f4e3bb1d6ff72b` | `aeeb80be639a390ebf872d55c6bd80815947324303da936dd799e147abaf4bdd` |

**Startup smoke `alpha8-smoke-1`.** Game side PASS: Kingmaker 2.1.7b (Assembly-CSharp MVID `07fa1e4d…`), UMM 0.33.0,
Harmony12 1.2.0.1, mod `KingmakerMountedCombat` 0.2.16-alpha.8 with DLL `7dea9eea…b442` (MVID `97bd8439…`), no errors.
Launcher verdict FAIL, solely `restoration-blocked`: one runtime write by another mod, ZFavoredClass's own
`loaded_blueprints.txt` (the run's copy lacks three Gunslinger archetype lines), was quarantined and the live Mods tree
returned to its pre-run snapshot. Mods digest `d3ba94b1…` and save inventory digest `6a8a8ad1…` were identical before and
after, and an independent recomputation after the guarded recovery attempt matched both. The owner reviewed the write and
authorized clearing the run's lab lock. Startup only: no save, area, unit or combat was exercised.

Validators: mod 12/0, observer 8/0. The observer manifest and validator output are byte-identical to those recorded for
0.2.16-alpha.2 and 0.2.16-alpha.7.
