# Handoff: Bear and Boar, the dwarf's seat, the Steam check and left-handed riders, 25 December 2026

Four pull requests, one stack, one package. **Nothing is merged, released or installed. Nobody has played any of it:** every run used the test fixture.
Main's release 0.2.28 was merged into the stack on 25 December.

| PR | What | Head | Base |
| --- | --- | --- | --- |
| #130, draft | Riding the stock Bear and Boar | `cf5a545b` (code and tests: `530394cc`) | main |
| #135 | The Steam check also reads the rolled-over logs | `f8285a1f` | main |
| #137, draft | A dwarf's seat on the Horse and the Mammoth | `efb6d9f1` (code and tests: `4d980bc9`) | #130 |
| #138, draft | Left-handed riders on the Horse and the Mammoth | this branch's last commit (the mod's code: `fa89b8ef`) | #137 |

Order: #135, #130, #137, #138. #137 already contains #135. #141 (the First World, whole party placement) is **not** in the stack or the package. Git merges the two
without a conflict today, but both change how riders are placed after a load, so the merged version needs its own Candidate.

## Package

`C:\Dev\KingmakerMountedCombatLab\artifacts\KingmakerMountedCombat-0.2.28-seats-fa89b8ef-diagnostic.zip`

- SHA-256 `84ba2a4d3f00c9d738141592feb7023030b6a1052b1cbea5a033351704b054c7`
- DLL `a0274cd830b68f122db52d72ee96fc47430d8bc2a5171fdf62c8ed7213777c6b`, MVID `d8b89599-456b-4621-ba7b-2953e7ebaa6b`
- Bear and Boar, the dwarf's seat, left-handed riders and 0.2.28. It says 0.2.28 like the released mod: tell them apart by the hash, and do not publish it.
- DATA's three passed dwarf runs on `fa89b8ef` used exactly this file.

## Per pull request

Every run with machine, commit, mods and result: [left-handed riders, "Runs on the final build"](LEFT-HANDED-RIDERS.md#runs-on-the-final-build), which lists the runs of the
whole stack; [Bear and Boar](BEAR-BOAR-MOUNTS.md); [the dwarf's seat](DWARF-SEAT.md).

### #130, Bear and Boar

- Pro's four points are done. The seat record is main's again and Fast now hashes both records; the three Halfling cases pass; the records are corrected; Candidate 10 of 10 on
  `530394cc`.
- That Candidate first failed: a test which compiles the real loading code had not compiled since the size rule was added. The mod was not at fault. The test is repaired,
  with seven new cases.
- On the 0.2.28 base, OLD LAPTOP, Mounted Combat alone, `ca1d0736`: seven bodies on the Bear, the ride on the Boar, and the Bear saved, loaded in a fresh game and carried to another area: pass.
- **Open:** a queued Mount order that loses eligibility, a renamed pet, both initiative orders and Rend, prone, a random encounter, someone else's pet, an unsupported
  large creature, a companion raised by playing.

### #135, the Steam check

- Fast 4 of 4 on `f8285a1f`. `connection_log.previous.txt` is read first, and the result names the file that decided. Every later laptop run started through it.
- **Open:** nothing known. No independent review came before its first live use; Pro's came after.

### #137, the dwarf's seat

- Pro found no behaviour defect. Plan suite 1159 of 1159 on `4d980bc9`.
- Both dwarf plans pass on OLD LAPTOP and on DATA with Mounted Combat alone, and on DATA with the owner's 17 mods.
- **Open:** a mounted dwarf on the Horse through a save, a fresh load and an area change. The reload plans are authorised by their Bear and Boar names; carrying a dwarf
  would widen what a test may save.

### #138, left-handed riders

- Reviewed by an independent Claude reviewer before the first run. Candidate 13 of 13 on `fa89b8ef`.
- The mirror image holds within 1 cm in every case that was judged, and right-handed riders are unchanged.
- **Not cleanly closed: "boots no deeper than right-handed".** Over four runs per animal it holds within the limits (0.3 cm deeper at rest, 1.5 cm in a strike). One run alone
  goes either way: on the 0.2.28 build `left-mammoth` passed twice and failed once, and `left-horse` failed three times, once on these depths, twice on watches I had made too
  long and then too short. The seat's code was the same in all of them, and the limits were never changed.
- **Open:** whether that check should compare several runs; the Horse plan with its present watch has not run; aasimar, tiefling, half-elf and half-orc were not seated
  left-handed in the game; no "before" picture for the Mammoth.

## Found on the way, not changed

- The **released** seat leaves a human's boot about 13 cm in the Horse at rest and about 20 cm in the Mammoth at the end of a sword strike, with either hand.
- Retraining a Cavalier at character level 1 to another mount lost the new animal. The Cavalier session repaired that on its own branch.
- 17 older test scripts that name files of this stack fail on main in the same way: stale stand-ins, or evidence and arguments they need.

## Time

- Game runs for this assignment, launch to end: OLD LAPTOP about 126 minutes in 26 launches, DATA about 17 minutes in 4 launches and one that started no game.
- Budgets of the repository's ledger, which meters DATA's checks and games and not the laptop: `bear-boar-20261224` 24.7 of 310 minutes left; `dwarf-seat-20261225`
  about 21 of 90 left.

# Owner playtest

Use the package above, on a save you can lose. Mount each time with the ordinary Mount control. Look from both sides.

**Bear and Boar**

1. An armoured dwarf on the Large Bear: turn, run, charge, full attack. Both legs outside the animal, the rider upright.
2. Save while mounted, restart the game, load. Same seat? Change area. Dismount and walk.
3. A dwarf and a Medium Boar: the control refuses and names the sizes. Once the Boar is Large it mounts. Watch the boots during a gore.
4. Let a growth spell run out while riding. The rider stands beside the animal, unhurt, and has lost no action.
5. A Halfling or Gnome through a growth of the animal: the rider keeps its own size.

**The dwarf on the Horse and the Mammoth**

6. A male and a female dwarf on the Horse: hips over the saddle, one leg on each side, nothing inside the animal.
7. The same on the Mammoth. The dwarf sits lower than a human; say if that looks wrong to you.
8. Save on the Horse, restart, load, change area. **This was never tested.**

**Left-handed riders**

9. A left-handed human or elf on the Horse: over the middle, one leg on each side. In the released mod both legs hang on the right.
10. The same on the Mammoth: legs not crossed.
11. A right-handed human on both: exactly as you know it.

For each problem: animal, race, sex, hand, what the character was doing, a picture from the bad side, and the save if there is one.
