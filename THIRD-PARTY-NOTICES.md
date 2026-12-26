# Third-party notices and provenance

Kingmaker Mounted Combat currently contains no copied third-party source code, binary, asset, model, texture, animation, or game assembly.

## Rules texts: Open Game License 1.0a

The class, feat and companion texts follow published rules, which are Open Game Content. `OPEN-GAME-LICENSE.txt` holds the full license, says
which texts of the mod are Open Game Content and names every rulebook used. The license asks for a copy with every copy of the texts, so the
package holds that file beside the DLL, and `scripts/Validate-Package.ps1` compares it byte for byte. A text from another rulebook needs that
book's own copyright line in section 15 of the file first.

## Design references

Read-only design references inspected during Phase 1:

- TabletopTweaks-Base, MIT, Sean Petrie, exact commit `221decc02265c780685650ea987bca0a9eeaf49a`.
- AutoMount, MIT-form license with placeholder copyright fields, exact commit `59bd24fd49d9e4868e2b88d8d0019f21e6f69cf3`.
- DragonFixes, MIT, CasDragon, exact commit `cf74881ebc2e3762bdab720275fc903d44377764`.
- pathfinder-wotr-multiplayer, exact commit `6402b9ba9dd503dfb6054e595919fbd8992c4a21`; no local license was found, so its source is not reused.
- A non-Git Kingmaker Buff Planner harness snapshot from exact source commit `c06793d2238577093b96a2dc3172839070e7d69a`; no license was included, so concepts only are studied and KMC tooling is original.

Exact provenance and reuse posture are maintained in `planning/REFERENCE-PROVENANCE.md`. If a future commit adapts a licensed fragment, this notice must identify repository, exact commit, path, license, whether it was adapted, purpose, and notice obligation.
