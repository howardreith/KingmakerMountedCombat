# Riding the stock Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard

**Released in 0.3.4 (#147); accepted by the owner on 28 December 2026.** Seat numbers and
their sources: [COMPANION-SEATS.json](COMPANION-SEATS.json). The saddle itself: [MOUNT-SADDLES.md](MOUNT-SADDLES.md). The size rule and
everything a pair does in play are those of the Bear and Boar: [BEAR-BOAR-MOUNTS.md](BEAR-BOAR-MOUNTS.md).

## State

"Passed" in the last three columns means seen in the game by a native run listed under [Runs](#runs). Nothing here has been played.

| | Implementation (offline tests) | Behaviour in the game | Visual fit | Save and transfer |
|---|---|---|---|---|
| Dog | passed | riding, bites, trip, Mounted Charge and turn-based combat passed | passed for Halflings, Gnomes, dwarfs and humans; a tall Elf passed but for one brush of a mail skirt; half-orcs not tried | passed, also with a given name |
| Wolf | passed | riding, bites, trip, Mounted Charge and turn-based combat passed | passed for Halflings, Gnomes, dwarfs and humans; elves, half-orcs and other tall races not tried | passed |
| Ekundayo's own companion | passed | pending with Ekundayo: no permitted save holds them. As a plain companion: refusal by size, riding and remounting passed | pending with Ekundayo; as a plain companion passed for a dwarf | passed as a plain companion |
| Elk | passed | riding, gore and hooves, Mounted Charge and turn-based combat passed | passed for Halflings, Gnomes, dwarfs and humans; a tall Elf in plate passed; half-orcs not tried | passed |
| Smilodon | passed | riding, bite and claws, Pounce on foot, Mounted Charge and turn-based combat passed | passed for Halflings, Gnomes, dwarfs and humans; a tall Elf passed; half-orcs not tried | passed |
| Leopard | passed | riding, bite and claws, Mounted Charge and turn-based combat passed | passed for Halflings, Gnomes, dwarfs and humans; elves, half-orcs and other tall races not tried | passed |
| Monitor Lizard | passed | riding, bite with trip and poison, Mounted Charge and turn-based combat passed | passed for Halflings, Gnomes, dwarfs and humans; a tall Elf passed; half-orcs not tried | passed |

## What the player gets

- A character whose own active animal companion is one of these gets the ordinary **Mount / Dismount** control and the fitted saddle, as
  for the Bear and Boar. No new companion, class choice, feat or setting.
- **The size rule is unchanged.** The mount must be larger than its rider *now*. Only the two creatures' current sizes decide, never the
  species, the class level or which mods are installed.

  | Base game | At first | With its lasting upgrade |
  |---|---|---|
  | Dog, Wolf, Elk, Smilodon, Monitor Lizard | Medium: Halflings and Gnomes | Large: everyone |
  | Leopard | Small: nobody | **Medium: Halflings and Gnomes only** |

  | Call of the Wild 1.14.4c-2.1 (read from its code) | At first | With its lasting upgrade |
  |---|---|---|
  | Wolf, Elk, Smilodon | Medium: Halflings and Gnomes | Large at 7: everyone |
  | Dog | Small: nobody | **Medium at 4: Halflings and Gnomes only** |
  | Monitor Lizard | Medium: Halflings and Gnomes | **Medium for good: Halflings and Gnomes only** |
  | Leopard | Small: nobody | **Medium at 4: Halflings and Gnomes only** |

  So with that mod a human, elf or dwarf rides a Dog, Leopard or Monitor Lizard only while an extra growth lasts. That is the other mod's
  size, not a fault of this one, and no exception is made for it. Measured in the game with that mod: Bear, Boar, Smilodon, Dog, Leopard and Monitor
  Lizard (rows below). The Wolf's and the Elk's sizes there are read from its code only.

  A timed growth counts while it lasts. The base game keeps only one size change at a time, counted from the animal's own size; Call of
  the Wild lets them add up. So in the base game a growth spell does not help a Medium rider on a Leopard, before its upgrade or after it.
- **When that is.** The upgrade comes at companion rank 7 (Leopard 4). The rank equals a Druid's level; a Ranger's companion is three
  behind. So a Medium Druid can ride a Dog from level 7, a Medium Ranger from level 10. All classes that offer stock companions offer the
  same animals: [CAVALIER-MOUNT-INVENTORY.md](CAVALIER-MOUNT-INVENTORY.md).
- **Dog and Riding Dog stay two different animals.** The Dog is the game's own companion. The Riding Dog is this mod's, with its own body,
  numbers and saddle. Neither replaces the other in a save.
- **The Giant Centipede cannot be ridden** at any size (owner's decision).

## Ekundayo's companion

It is a creature of its own (`ef4e6551044872b4cb99dff10f707971`) with the Wolf's body and the Wolf's upgrade. It is recognised by that exact
identity and wears the Wolf's seat. Its name is not used: the game calls it *Dog* first and renames it later. The mod reads the creature
and changes nothing of the quest, the dialogue, its joining or its leaving. Its rider is Ekundayo, who is Medium, so there are no Small
rider profiles for it.

## Identity

The pet unit decides, not the feature that grants it: a Ranger's and a Druid's Wolf are one creature.

| | Pet unit | Granting feature | Upgrade | Seat bone |
|---|---|---|---|---|
| Dog | `918939943bf32ba4a95470ea696c2ba5` | `f894e003d31461f48a02f5caec4e3359` | `9763e77bfdcd32541848a9095ac53455` | `LowerTorso` |
| Wolf | `eab864d9ca3415644a792792fd81bf87` | `67a9dc42b15d0954ca4689b13e8dedea` | `fb27e69b4ca4e904bac8e97833c4a12c` | `spine_0` |
| Ekundayo's | `ef4e6551044872b4cb99dff10f707971` | `e992949eba096644784592dc7f51a5c7` | the Wolf's | `spine_0` |
| Elk | `8e43d402ca1a2ad44ac9d2c9fe99f32c` | `aa92fea676be33d4dafd176d699d7996` | `70206f918cecc9440925dad944760928` | `cent_back1_jnt` |
| Smilodon | `8a6986e17799d7d4b90f0c158b31c5b9` | `126712ef923ab204983d6f107629c895` | `f1e949c3d93fc234da255b94629c5b3a` | `LowerTorso` |
| Leopard | `54cf380dee486ff42b803174d1b9da1b` | `2ee2ba60850dd064e8b98bf5c2c946ba` | `b8c98af302ee334499d30a926306327d` | `UpperTorso` |
| Monitor Lizard | `57381165c3f4b4740a872e54f62c3a14` | `ece6bde3dfc76ba4791376428e70621a` | `beb608c45bb2aef42802e2afdf018a32` | `cent_spine1_jnt` |

Code: one table, `Domain/StockCompanionMounts.cs`. Everything else asks for a mount with a measured back and does not know the species.

## Offline

- Every seat was measured on the installed 2.1.7b model through its idle, walk, run and attack clips. The shipped leg solver was then run
  over the same clips for the measured rider bodies.
- By that measure all six stay within what the accepted Bear and Boar show, with two exceptions: a human's (0.5 cm) and an elf's (5.9 cm)
  leg on a Large Dog while it scratches itself in one rare idle, and an elf's leg (0.9 cm) in the Smilodon's claw swing. The limits in the
  game are 8 cm observed and 10 cm in motion.
- Narrow backs (Elk, Leopard) leave little for the saddle to spread; the test for that asks for a natural spread there instead of a gain.

## Plans

Names are `bearboar-<animal>[-kind]` in `scripts/runtime/cavalier-plans`. "All mods" means Call of the Wild is on.

| Kind | What it shows | Which |
|---|---|---|
| (none) | equal sizes refused, growth, mounting, seat, ride, fight, dismount | all seven |
| `small`, `rigs`, `bodies` | Small riders through growth; the Small rigs beside those two (the Leopard has all twelve in `rigs`); Medium men and women, dwarf presets, both hands | all but Ekundayo's; Leopard has no `small`, its `bodies` need all mods |
| `arms` | the animal's own attacks on foot against its real weapons, then ridden; one free trip for each bite that lands (Dog, Wolf, Leopard, Monitor Lizard) | all but Ekundayo's |
| `charge`, `turns`, `falls`, `sizes` | mounted charge; turn-based attacks on foot and ridden; wound and collapse; every size | all but Ekundayo's |
| `save` | mounted save, loaded in a fresh game, carried to another area | all seven; the Dog also with a timed growth |
| `party` | two pairs at once | Dog beside a Riding Dog, Elk beside a Horse |
| `textures` | the saddle first made at one texture quality and drawn at the others | Bear and Riding Dog from Low, the Boar from Medium, each through all three |
| `ranged` | bow and spell from the saddle | Wolf |
| `stands` | a dwarf, then a Gnome, each a minute on the animal while it only stands, until its watchful animation has come (the game never plays the Smilodon's) | Elk, Dog, Wolf, Smilodon |
| `strikes` | base game, real time, on foot: every weapon beside the enemy, the same after walking up (an ordinary walk restricts nothing in real time), and every weapon once more in its own charge: the grown Smilodon and Leopard have Pounce. In a Mounted Charge of 0.3.0 rider and mount strike once each. The mount's Pounce did not count there up to 0.3.8. On the development branch it does: [Mounted Pounce](CHARGE-INTERACTIONS-SURPRISE.md#mounted-pounce) | Smilodon |
| `walks` | rides by a ground order inside the pair's own turns; `turnwalk-horse` is the same on the Horse. The clear-ground control for Black Tentacles | Elk |
| `late` | the Mount order is given from six metres while it is legal, and the animal loses its growth on the way: nobody is mounted, the reason is the size, and the order works again once the growth is back | Dog |
| `forms` | the owner enlarged for a while, the owner in a wolf's body, the animal in a leopard's: each ends the ride at once and costs nothing, the control says why, and the same pair rides again in the same seat | Bear |
| `prone` | a stock Wolf's bite trips the ridden animal in combat: one fall of the rider with one landing check, the game's own recovery, and the same pair riding again | Bear, Boar |
| `bearboar-dog-savenamed`, `bearboar-bear-savenamed`, each with its `bearboar-cold` | the player names the Dog Biscuit and the Bear Ébène l'Ancien through the service behind the sheet's Rename button, mounts and saves; a fresh game loads, changes the area and dismounts. Name, owner, saddle, seat and profile are compared with the save. They stand in for the older case `companion-names-tack-manual`, which needs a qualified save pair that no longer exists on DATA or OLD LAPTOP; its Mammoth, its Riding Dog and the rename dialog itself stay unrun |
| `taken-druid-smilodon`, `taken-ranger-smilodon` | the way a player goes: a real Druid 6 and a real Ranger 9 take the Smilodon from their own class's list, are refused, take one more ordinary level, and the grown animal is mounted. The plan gives neither the animal nor its growth; the whole list on offer is recorded. The Ranger's plan runs with Mounted Combat alone, because Call of the Wild's Ranger list has no Smilodon | Smilodon |
| `huge`, `stacked` | the sizes only Call of the Wild reaches | Smilodon, Leopard |

## Runs

`kmtest` numbers; OLD LAPTOP unless another machine is named. The combined candidate is `68474265`: `a6842861` plus the Mammoth's
seat (#156). `a6842861` was `8a950778` plus the released 0.3.2, whose only play change is the Ranger's companion list. A run counts for the commit it names, not for a later one.

| Plan | Commit | Mods | Run | Result |
|---|---|---|---|---|
| `bearboar-dog` | `07054a43` | KMC alone | 51915161844 | passed: a dwarf on the Large Dog at rest, walking, running, turning and mounted again; refused at Medium. Deepest boot 4.4 cm, on the way out; hips 0.23 to 0.24 m over the coat |
| `bearboar-smilodon` | `07054a43` | KMC alone | 51918631526 | passed: the same with a dwarf on the Large Smilodon. Hips 0.23 m over the coat, boots never in it |
| `bearboar-leopard` | `07054a43` | KMC alone | 51917627835 | passed, but the pictures showed the saddle too far back, on the loins. Moved 15 cm forward since, see the next row. A Halfling, refused while both are Small |
| `bearboar-leopard` | `4a4d130a` | KMC alone | 51944339817 | **passed at the new place.** Hips 0.12 to 0.14 above the back, shins and boots 0 in rest, walk, run and turn; both mountings within 1 mm. In the pictures the saddle lies in the hollow of the back |
| `bearboar-elk` | `379eba63` | KMC alone | 51921504239 | passed: a dwarf on the Large Elk. Hips 0.23 m over the coat, shins never in it, boots at most 3.9 cm |
| `bearboar-wolf` | `26b146bc` | KMC alone | 51923570009 | passed: a dwarf on the Large Wolf. Hips 0.21 to 0.24 m over the coat, no leg in it |
| `bearboar-monitorlizard` | `26b146bc` | KMC alone | 51924489203 | **failed: no saddle.** The rider sat well on the bare back, boots at most 3.5 cm in it, but the saddle never came. Changed since: see the last row |
| `bearboar-monitorlizard` | `cb8816b8` | KMC alone | 51930865509 | **failed: a fault of the test code**, before the first picture. It says nothing about the saddle. Repaired in `c4a20068` |
| `bearboar-monitorlizard` | `c4a20068` | KMC alone | 51935896947 | passed: a dwarf on the Large Monitor Lizard, now with a saddle, at rest, walking, running, turning and mounted again; refused at Medium. Hips 0.20 to 0.23 m over the coat, shins never in it, boots at most 5.1 cm (while turning). From the front the plain pad under the raised saddle shows, as on the Bear and Boar |
| `bearboar-elk-walks` | `95468443` | KMC alone | 51940871902 | **failed: a fault of the released mod.** The mounted pair could not walk at all in its own turn, though nothing had been spent. Not the Elk's fault: [TURN-WALK-HOOK.md](TURN-WALK-HOOK.md). The repair is merged into this branch since |
| `bearboar-elk-walks` | `cdfe146d` | KMC alone | 51952023618 | **PASS**, with the repair of [the walk in turns](TURN-WALK-HOOK.md): the pair walked 4.0 and 4.0 m in its own turns, and 2.0 m after the Elk's own full attack |
| `cav08-bearboar-cold-dog-save-04b-wait0-restored-carry` | `b5abc903` | KMC alone | 51954300269 | **PASS**, both parts. The mounted Dog was saved, the save loaded in a fresh game and carried into another area with the same pair |
| `taken-druid-smilodon` | `4a4d130a` | all mods | 51948761308 | **game PASS, reader FAIL.** A real Druid was offered eleven animals (the game's ten and the Riding Dog), took the Smilodon at level 1, was refused at level 6, took level 7, and rode and fought from the grown animal: hips 0.26 above the back, shins and boots 0. The reader counted a later level twice, and refused a paw that touched the point under the belly by 4 mm. Both corrected; every case of this run passes with them |
| `bearboar-smilodon-strikes` | `4a4d130a` | KMC alone | 51949595644 | **game PASS, reader FAIL.** On foot the grown Smilodon bit once and clawed four times beside its enemy, after walking up, and in its own charge. My reader wanted one attack in the charge: wrong, the stock upgrade gives it Pounce (the Leopard's too). The action was paid once, by the charge. Corrected; to be run again |
| `bearboar-smilodon-charge` | `75828c6f` | KMC alone | 51957461180 | **PASS.** Mounted Charge in real time: rider and Smilodon struck once each and together, both on their own standard action. The Smilodon bit once; its Pounce brought nothing more. Shins and boots 0 |
| `cav08-bearboar-cold-smilodon-save-04b-wait0-restored-carry` | `12dd87a8` | KMC alone | 51966708014 | **PASS**, both parts: saved, loaded in a fresh game, carried into another area. Same pair, hips 0.226 and 0.228 m over the back, no leg in the coat, and the rider could mount again at the end |
| `bearboar-elk-charge` | `12dd87a8` | KMC alone | 51966729096 | **PASS.** Mounted Charge in real time: one sword strike and one gore, together, each paid once. No leg in the coat, the antlers clear of the rider. The pictures show the Elk standing after the charge, not running |
| `bearboar-bear-prone` | `12dd87a8` | KMC alone | 51968813140 | **PASS.** A Wolf's bite tripped the ridden Bear; the rider came off once, stood up, rested and mounted again in the same seat. No picture shows the Bear lying down |
| `bearboar-dog-late` | `12dd87a8` | KMC alone | 51970006564 | **game PASS, reader FAIL.** The Mount order was given 6.1 m away while the Dog was Large; it shrank on the way. The game ended the order, nobody was mounted, nothing was spent, and the same Dog was mounted once it was Large again. My reader expected the mod to have been asked before the order began. Corrected |
| `bearboar-dog-arms` | `12dd87a8` | KMC alone | 51971474541 | **PASS, but no trip was seen.** One bite on foot; ridden, the rider's sword and the Dog's bite in one order. All three missed. Hips 0.22 to 0.24 m over the back, no leg in the coat. The plan now makes the bites land, to be run again |
| `bearboar-leopard-rigs` | `12dd87a8` | KMC alone | 51972690686 | **PASS.** All twelve builds of Halfling and Gnome on the Medium Leopard: hips 0.14 to 0.15 m over the back, no leg in the coat. Pictures seen of four Gnomes only, the others are measured |
| `taken-ranger-smilodon` | `12dd87a8` | KMC alone | 51974040279 | **PASS.** A real Ranger took the Smilodon from the Ranger's own list at level 4, was refused at Ranger 9 (rank 6, Medium), took level 10 (rank 7, Large), and rode and fought from it: hips 0.25 to 0.26 m over the back, shins and boots 0. Same rule, seat and profile as the Druid's Smilodon in 51948761308. The pet's own character level differs (6 here, 1 for the Druid); the fixture only reads that number, and the reason was not established |
| `bearboar-bear-forms` | `12dd87a8` | KMC alone | 51974196807 | **FAIL, a fault of my fixture.** Seen before it stopped: a pause changes nothing; an enlarged owner is set down, the control says why, and once small again the same pair rides in the same seat (1.5 mm apart against the Bear's back). Then the owner took a wolf's body, which ended the ride within the same call; my step looked for the pair only after that and stopped the run. The step now looks first. The wolf's body and the Bear's other body are not judged yet |
| `bearboar-cold`: `bearboar-wolf-save` | `12dd87a8` | KMC alone | 51975380932 | **PASS.** A dwarf on the Large Wolf saved, the game started fresh, loaded, and the area changed; on foot at the end the rider could mount again. Seat 0.219 and 0.218 m over the Wolf's own back before and after, legs never in the coat |
| `bearboar-cold`: `bearboar-elk-save` | `12dd87a8` | KMC alone | 51976651272 | **PASS.** The same for the Elk: seat 0.228 and 0.228 m over its own back before and after the area change, shins never in the coat, one boot 4.2 and 4.6 cm in it (limit 8) |
| `bearboar-cold`: `bearboar-leopard-save` | `12dd87a8` | KMC alone | 51977938970 | **PASS.** A Halfling on the Medium Leopard: seat 0.142 m over its own back before and after the area change, legs never in the coat |
| `bearboar-cold`: `bearboar-monitorlizard-save` | `12dd87a8` | KMC alone | 51979562455 | **PASS.** The hips are 22.7 cm from the seat point of its back after the load and 23.0 cm after the area change, with the back tilted by 16 and by 24 degrees; legs clear of the skin, one boot 4 mm in |
| `bearboar-cold`: `bearboar-ekunwolf-save` | `12dd87a8` | KMC alone | 51981240004 | **PASS.** Ekundayo's kind of wolf, taken as a disposable companion: 0.217 and 0.218 m over its own back, legs never in the coat. His story, his recruitment and the wolf's own name are not part of this run |
| `bearboar-dog-arms` | `157a2ab4` | KMC alone | 51983177073 | **PASS.** Both bites landed. On foot the bite tripped its target; ridden it tried to and failed the roll. Seat 0.221 m from the seat point of the back, legs never in the coat |
| `bearboar-wolf-arms` | `157a2ab4` | KMC alone | 51984993146 | **PASS.** Both bites landed. The trip failed on foot and succeeded from under its rider. Seat 0.230 m from the seat point of the back, legs never in the coat |
| `bearboar-monitorlizard-arms` | `3f47a9b6` | KMC alone | 51986622942 | **PASS.** Both bites landed. The trip succeeded on foot and failed ridden. Each bite also forced a Fortitude save (DC 13) and poisoned its target, ridden as on foot. Seat 0.226 m, legs never in the skin |
| `bearboar-leopard-arms` | `f5d5558e` | KMC alone | 51988260576 | **PASS.** On foot one bite and two claws in one full attack, the bite with a trip that failed; under a Halfling its first bite missed. Seat 0.143 m, legs never in the coat |
| `bearboar-smilodon-strikes` | `f5d5558e` | KMC alone | 51989873324 | **FAIL, fault of the test plan.** Its full attacks beside the enemy and after walking up were complete (bite and four claws each). Then the enemy's reaction to the plan's own repositioning knocked out the first-level cat before its charge. The plan now gives it 300 hit points; to be repeated |
| `bearboar-elk-arms` | `f5d5558e` | KMC alone | 51991469133 | **PASS.** On foot one gore and two hooves in one full attack; under its rider the first gore missed. Seat 0.228 m, shins never in the coat, boots at most 2.3 cm |
| `bearboar-smilodon-arms` | `f5d5558e` | KMC alone | 51993152438 | **PASS.** On foot one bite and four claws in one full attack; under its rider the first bite missed. Seat 0.230 m, legs never in the coat |
| `bearboar-elk-charge` | `f5d5558e` | KMC alone | 51994474721 | **game PASS, reader FAIL.** The charge was right: one sword strike and one gore, each paid once. While the pair waited for the fight the Elk threw its head back, and my measurement took an antler for the top of its back ("seat 55 cm wrong"). The rider had not moved. Corrected, see below; to be repeated |
| `bearboar-smilodon-charge` | `f5d5558e` | KMC alone | 51995787630 | **PASS.** One sword strike and one bite, together. Seat 0.229 m, legs never in the coat |
| `bearboar-leopard-charge` | `f5d5558e` | KMC alone | 51996977973 | **PASS.** A Halfling on the Medium Leopard: one sword strike and one bite, together; both missed. Seat 0.144 m, legs never in the coat |
| `bearboar-dog-charge` | `f5d5558e` | KMC alone | 51998280014 | **FAIL, a fault of the released mod.** The rider struck, the Dog did not: the charge had stopped it 4.7 cm short of its own reach. This can happen to every stock mount, the released Bear and Boar too. Repaired apart from this branch (draft PR #153, `681be993`) and merged here: the mount now has the same 5 cm in the charge as its rider. The checker's own complaint (both legs on one side in two frames) was wrong: the Dog's back had swayed 12 cm aside and the rider with it. Both to be repeated |
| `bearboar-wolf-charge` | `f5d5558e` | KMC alone | 51999435383 | **PASS.** The Wolf bit and tripped its target in the charge, together with the rider's sword, which missed. Seat 0.227 m, legs never in the coat |
| `bearboar-monitorlizard-charge` | `f5d5558e` | KMC alone | 52000669154 | **PASS.** The sword hit, the Monitor's bite beside it missed. Seat 0.227 m, legs never in the coat |
| `bearboar-bear-forms` | `f5d5558e` | KMC alone | 52002115915 | **PASS.** A pause changes nothing; an enlarged owner and an owner in a wolf's body are each set down and ride again afterwards; a Bear turned into another animal cannot be mounted. All four seats 0.231 m, legs never in the coat |
| `cav08-bearboar-cold-dog-savenamed-04b-wait0-restored-carry` | `f5d5558e` | KMC alone | 52003564274 | **PASS.** A Dog with a name given by the player: saved while ridden, the game restarted, the same pair, name, saddle and seat |
| `bearboar-dog-charge` | `61bcc244` | KMC alone | 52004889355 | **PASS.** Sword and bite together. The run ended 2.355 m away, inside the ordinary reach, so it does not show the repair of the last 5 cm |
| `bearboar-elk-charge` | `61bcc244` | KMC alone | 52006533460 | **PASS.** Sword and gore together, both hit. Seat 0.229 m, legs never in the coat, boots at most 2.3 cm on the way. The head and antlers, measured in every frame, stayed 0.47 m or more from the middle of the rider's body. The pictures again show the Elk standing, not running |
| `bearboar-smilodon-strikes` | `61bcc244` | KMC alone | 52008288081 | **PASS.** On foot the grown Smilodon used its bite and four claws three times: beside the enemy, after walking up, and in its own charge (Pounce) |
| `bearboar-dog-charge` | `c9c4d1a1` | KMC alone | 52009700072 | **PASS.** Sword and bite together, from 2.320 m. Seat 0.229 m, legs never in the coat |
| `bearboar-bear-charges` | `ccf67a35` | KMC alone (the repair on 0.3.1, without the companions) | 52010881794 | **PASS.** Eight Mounted Charges on the released Bear. The Bear struck beside its rider every time, three times from inside the repaired 5 cm (2.377, 2.387 and 2.402 m; ordinary reach 2.370 m) |
| `cav08-bearboar-cold-bear-savenamed-04b-wait0-restored-carry` | `b7195f9c` | KMC alone | 52012169195 | **PASS.** A Bear with a name given by the player: saved while ridden, the game restarted, the same pair, name, saddle and seat |
| `bearboar-boar-prone` | `b7195f9c` | KMC alone | 52013535827 | **PASS.** A wolf tripped the Boar: the rider came off once, both stood up, and the same pair rode again in the same seat (0.229 m before, 0.227 m after) |
| `bearboar-bear-huge` | `f84d1442` (0.2.30) | all mods of the laptop, Call of the Wild among them | 52014643178 | **FAIL, fault of the test plan.** A dwarf and a Halfling rode the Bear at Huge size, no leg in the coat in any seat. The run then stopped: the plan allowed 40 real seconds for 36 seconds of game time, and the laptop runs slower than that with all mods. The limit is now 120 seconds in all twelve plans with such a wait. The shrinking back to Large has not been seen; to be repeated |
| `bearboar-boar-stacked` | `f84d1442` (0.2.30) | all mods of the laptop, Call of the Wild among them | 52016533518 | **FAIL, the same fault of the test plan** (40 real seconds for 36 of game time). Seen before it stopped: the Medium Boar refuses a dwarf, the Large one carries the dwarf and then a Halfling, shins never in the coat, boots at most 3.8 cm. A Halfling staying seated while the Boar shrinks to Medium has not been seen; to be repeated |
| `cav08-bearboar-cold-bear-save-04b-wait0-restored-carry` | `f84d1442` (0.2.30) | KMC alone | 52017677189 | **PASS.** Bear saved while ridden, game restarted, area changed: the same pair and seat (0.227 and 0.229 m), no leg in the coat |
| `cav08-bearboar-cold-boar-save-04b-wait0-restored-carry` | `f84d1442` (0.2.30) | KMC alone | 52018411516 | **PASS.** The same with the Boar (0.213 and 0.209 m), boots at most 2.5 cm in the coat |
| `bearboar-bear-huge` | `3f4c3ad9` | all mods of the laptop, Call of the Wild among them | 52019094778 | **PASS.** The repeat of 52014643178: dwarf and Halfling on the Huge Bear, and the Halfling stays seated while it shrinks to Large. Boots at most 1.1 cm in the coat |
| `bearboar-boar-stacked` | `3f4c3ad9` | all mods of the laptop, Call of the Wild among them | 52020190743 | **PASS.** The repeat of 52016533518: the Medium Boar refuses a dwarf, the Large one carries dwarf and Halfling, and the Halfling stays seated while it shrinks to Medium. Boots at most 3.9 cm in the coat |
| `bearboar-bear-textures` | `3f4c3ad9` | KMC alone | 52021045185 | **PASS.** The Bear's saddle first made at Low texture quality, then Medium, High and Low again: one and the same saddle, sharp at High and at Low in the pictures; the pictures of the other two steps were not kept. The player's setting was put back |
| `bearboar-wolf-ranged` | `3f4c3ad9` | KMC alone | 52022647867 | **PASS.** The rider shot a longbow (missed) and cast a spell from the Wolf. Both seats 0.227 m, legs clear of the coat, boots at most 0.5 cm on the way |
| `bearboar-elk-party` | `3f4c3ad9` | KMC alone | 52023998403 | **game PASS, check FAIL: a real fault of the Elk's seat.** An Elk beside a Horse, both ridden, each keeping its own place. While they only stood, the dwarf's right boot went 9.1 cm into the Elk's flank (limit 8). Repaired below and seen again in 52037482585 |
| `bearboar-dog-late` | `3f4c3ad9` | KMC alone | 52025231894 | **PASS**, the repeat of 51970006564 with the corrected reader: the Dog loses its growth while the rider walks up. Nobody is mounted, the reason given is the size, and the order works once the growth is back |
| `bearboar-smilodon-huge` | `3f4c3ad9` | with Call of the Wild | 52026337286 | **PASS.** The ridden Smilodon grows to Huge and back: a dwarf 0.15 m and a Halfling 0.10 m over the coat, no leg in it |
| `bearboar-dog-turns` | `e283d759` | KMC alone | 52027801504 | **PASS.** Turn-based: the Dog's bite on foot hit and tripped; ridden, sword and bite each once a turn. No leg in the coat |
| `bearboar-wolf-turns` | `e283d759` | KMC alone | 52028880861 | **PASS.** Turn-based: bite on foot, then sword and bite each once a turn from the saddle (one hit, three misses). No leg in the coat |
| `bearboar-elk-turns` | `e283d759` | KMC alone | 52030550813 | **PASS.** Turn-based, before the boot repair: gore on foot, then the rider's sword (two hits) and the Elk's gore from the saddle. Boots at most 1.2 cm in the coat on the way |
| `bearboar-smilodon-turns` | `e283d759` | KMC alone | 52031959910 | **PASS.** Turn-based: bite on foot, then the rider's sword and the Smilodon's bite from the saddle, each once a turn. No leg in the coat |
| `bearboar-leopard-turns` | `e283d759` | KMC alone | 52033159942 | **PASS.** Turn-based: bite on foot (missed), then the rider's sword twice and the Leopard's full attack from the saddle, each once a turn. No leg in the coat |
| `bearboar-elk-stands` | `05b81dd8` | KMC alone | 52034640272 | **game PASS, check FAIL on one point.** The boot repair holds: a minute standing, the trunk turned 10 degrees, the dwarf's boot at most 4.6 cm in (was 9.1; limit 8). The Gnome's boots stay clear, but the antlers came within 14.0 cm of the line through its body, under the 17 cm asked of every rider. That line says nothing of a thin body; the drawn body itself is now measured, to be seen again |
| `bearboar-dog-stands` | `05b81dd8` | KMC alone | 52036059495 | **PASS.** A minute standing each for a dwarf on the Large and a Gnome on the Medium Dog, through the idles that turn its trunk by 33 degrees: the dwarf's boot at most 5.6 cm in the coat, the Gnome's 1.1 (limit 8). The Dog needs no repair |
| `bearboar-elk-party` | `05b81dd8` | KMC alone | 52037482585 | **PASS, the repeat of 52023998403 with the repaired boots.** The Elk turned its trunk by the same 10 degrees; the dwarf's boot went at most 4.6 cm in, not 9.1. Elk and Horse were ridden side by side, each pair in its own place |
| `bearboar-monitorlizard-turns` | `05b81dd8` | KMC alone | 52039086817 | **PASS.** Turn-based: bite on foot, then the rider's sword and the Monitor's bite each once a turn from the saddle; all four missed. Boots at most 2.6 cm in the skin |
| `bearboar-boar-textures` | `05b81dd8` | KMC alone | 52040468246 | **PASS.** The Boar's saddle first made at Medium, the laptop's own quality, then drawn at Low, High and Medium again: one and the same saddle and leather, legs clear of the coat. The player's setting was put back |
| `cav07-plan-bearboar-dog-sizes-04` | `05b81dd8` | with Call of the Wild | 52041817370 | **PASS.** With Call of the Wild the Dog is Small first, Medium after its upgrade, and Large only while something enlarges it. The control followed: a dwarf only at Large, a Halfling from Medium |
| `bearboar-elk-stands` | `a4f506fa` | KMC alone | 52043288398 | **PASS**, with the corner points of the antlers only: they came 13.9 cm from the line through the Gnome's body, and no corner nearer than 4.9 cm to its drawn head (6.2 cm for the dwarf). The faces are compared in a run of the next build. The dwarf's boot at most 4.7 cm in |
| `bearboar-elk-small` | `a4f506fa` | KMC alone | 52044447686 | **PASS.** A Halfling on the Medium Elk, seated through its growth to Large and back; enlarged to Medium the rider is refused, and small again rides in the same seat. A Gnome and a left-handed Halfling sit as well. No leg in the coat in any seat |
| `bearboar-elk-stands` | `eea4a2f8` | KMC alone | 52045803001 | **game PASS, check FAIL, twice the check's own.** What it was run for is answered: compared face by face in every measured frame, the antlers never touch either rider; they pass 4.8 cm clear of the Gnome's drawn body and more than 5 cm of the dwarf's. The reader refused one frame at the end of the Gnome's own mounting (corrected), and by chance the Elk never turned its trunk in the Gnome's minute (the plan now waits 90 seconds) |
| `bearboar-elk-small` | `eea4a2f8` | KMC alone | 52047540898 | **PASS**, the repeat of 52044447686 with the antlers compared face by face: never within 5 cm of a rider. No leg in the coat in any seat |
| `bearboar-ridingdog-textures` | `eea4a2f8` | KMC alone | 52048803692 | **PASS.** The Riding Dog's saddle first made at Low, then drawn at Medium, High and Low again: the same saddle, shape and leather, always visible. Boots at most 0.6 cm in the coat. The player's setting was put back |
| `bearboar-elk-stands` | `6b738052` | KMC alone | 52050594046 | **game PASS, check FAIL**, only for the one frame of the Gnome's own mounting that the corrected check allows. Everything it asks was seen: the trunk turned 10 degrees under both riders, the dwarf's boot at most 4.7 cm in and the Gnome's 1.1, the antlers never within 5 cm of either |
| `bearboar-elk-stands` | `ec3d0c2b` | KMC alone | 52052008684 | **PASS.** Ninety seconds under each rider, with the watchful idle (10 degrees) under both: the dwarf's boot at most 4.7 cm in, the Gnome's 1.3, the antlers never within 5 cm. The Gnome's hips are 4 cm above the coat instead of 23 in one sample two frames after he got on, while he still takes the seat; never again |
| `bearboar-dog-stands` | `ec3d0c2b` | KMC alone | 52053211923 | **PASS.** Ninety seconds under each rider, the trunk turned 33 degrees under both: the dwarf's boot at most 6.3 cm in, the Gnome's 2.5 |
| `bearboar-wolf-stands` | `ec3d0c2b` | KMC alone | 52054744468 | **PASS.** Ninety seconds under each rider, the trunk turned 15 degrees under both: the dwarf's boots clear of the coat, the Gnome's at most 2.1 cm in |
| `bearboar-smilodon-stands` | `ec3d0c2b` | KMC alone | 52086825916 | **game PASS, check FAIL**, the check's mistake: it waited for a turn of the trunk that the game never plays for the Smilodon (its varied idles list no clip in use). Ninety seconds under each rider without a leg in the coat. The corrected check accepts this record; it was not run again |
| `cav07-plan-bearboar-leopard-sizes-04` | `ec3d0c2b` | Call of the Wild 1.14.4c-2.1 and the other installed mods | 52086842543 | **PASS.** With Call of the Wild: the Leopard is Small at first and Medium after its growth, as in the base game. It is Large, and offered to a Medium rider, only while a spell enlarges it |
| `cav07-plan-bearboar-monitorlizard-sizes-04` | `ec3d0c2b` | Call of the Wild 1.14.4c-2.1 and the other installed mods | 52088531402 | **game PASS, check FAIL**, the check's timing: it read the new saddle in the very frame it was put on, before the game had listed it among the drawn parts. The recorder now gives a new saddle that one frame, and the run is repeated. With Call of the Wild the Monitor Lizard stays Medium after its growth and is Large only while a spell enlarges it |
| `bearboar-elk-sizes` | `ec3d0c2b` | KMC alone | 52090120187 | **game PASS, check FAIL**, for the same timing of the recorder as the Monitor Lizard's run: the new saddle was read in the frame it was put on. Sizes and offers were right in every step. The run is repeated |
| `cav07-plan-bearboar-monitorlizard-sizes-04` | `8a950778` | Call of the Wild 1.14.4c-2.1 and the other installed mods | 52093042664 | **PASS,** the repeat of 52088531402: with Call of the Wild the Monitor Lizard stays Medium after its growth and carries a Medium rider only while a spell enlarges it |
| `bearboar-dog-sizes` | `8a950778` | KMC alone | 52093092164 | **PASS.** Medium at first, Large with its upgrade: a Small rider from the start, a Medium rider only on the Large Dog; the saddle comes and goes with that rule |
| `bearboar-elk-sizes` | `8a950778` | KMC alone | 52093154477 | **PASS,** the repeat of 52090120187. Medium at first, Large with its upgrade: a Small rider from the start, a Medium rider only on the Large Elk |
| `bearboar-wolf-sizes` | `8a950778` | KMC alone | 52094961083 | **PASS.** Medium at first, Large with its upgrade: a Small rider from the start, a Medium rider only on the Large Wolf |
| `bearboar-smilodon-sizes` | `8a950778` | KMC alone | 52096767208 | **PASS.** Medium at first, Large with its upgrade: a Small rider from the start, a Medium rider only on the Large Smilodon |
| `bearboar-leopard-sizes` | `8a950778` | KMC alone | 52098053282 | **PASS.** Small at first and refused to everybody; Medium with its upgrade, a growth, or both, and then for Small riders only |
| `bearboar-monitorlizard-sizes` | `8a950778` | KMC alone | 52099385522 | **PASS.** Medium at first, Large with its upgrade: a Small rider from the start, a Medium rider only on the Large Monitor Lizard |
| `bearboar-cold`: `bearboar-bear-savetimed` | `8a950778` | KMC alone | 52100926525 | **PASS.** A dwarf saves while riding a Bear made Large by a spell. A fresh game loads them mounted; the growth ends in the next area: the pair ends once, both stand on foot with nothing left behind, and the control says that the Bear is Medium now |
| `bearboar-cold`: `bearboar-dog-savetimed` | `8a950778` | KMC alone | 52102223029 | **PASS.** A dwarf saves while riding a Dog made Large by a spell. A fresh game loads them mounted; the growth ends in the next area: the pair ends once, both stand on foot with nothing left behind, and the control says that the Dog is Medium now |
| `bearboar-dog-small` | `8a950778` | KMC alone | 52103499722 | **PASS.** A Halfling on the Medium Dog, seated through its growth to Large and back; enlarged to Medium the rider is refused, and small again rides in the same seat. A Gnome and a left-handed Halfling sit as well. Boots at most 4.9 cm in the coat, just after the Dog shrank with its trunk turned 31 degrees (limit 8) |
| `bearboar-wolf-small` | `8a950778` | KMC alone | 52105091412 | **PASS.** A Halfling on the Medium Wolf, seated through its growth to Large and back; enlarged to Medium the rider is refused, and small again rides in the same seat. A Gnome and a left-handed Halfling sit as well. Boots at most 2.7 cm in the coat |
| `bearboar-smilodon-small` | `8a950778` | KMC alone | 52106728051 | **PASS.** A Halfling on the Medium Smilodon, seated through its growth to Large and back; enlarged to Medium the rider is refused, and small again rides in the same seat. A Gnome and a left-handed Halfling sit as well. No leg in the coat |
| `bearboar-monitorlizard-small` | `8a950778` | KMC alone | 52108283404 | **PASS.** A Halfling on the Medium Monitor Lizard, seated through its growth to Large and back; enlarged to Medium the rider is refused, and small again rides in the same seat. A Gnome and a left-handed Halfling sit as well. Boots at most 1.3 cm in the skin. One walk went downhill |
| `cav07-plan-bearboar-leopard-stacked-04` | `8a950778` | Call of the Wild 1.14.4c-2.1 and the other installed mods | 52109643345 | **PASS.** The grown, Medium Leopard refuses a dwarf; enlarged once more to Large it carries the dwarf at rest and on a ride, the boot at most 0.9 cm in the coat. A Halfling on the Large Leopard stays seated when it shrinks to Medium again |
| `bearboar-smilodon-stands` | `8a950778` | KMC alone | 52111497757 | **PASS,** the repeat of 52086825916 with the corrected check. Ninety seconds under a dwarf and under a Gnome, no leg in the coat |
| `bearboar-dog-falls` | `8a950778` | KMC alone | 52119143424 | **PASS.** Out of combat, by wounds the test deals: the Dog falls unconscious and its dwarf is thrown once, with one landing check, and lands unhurt; revived, it is ridden again; its death throws the rider once more. No picture shows it lying: the game wakes it at once, and the last pictures were taken as it died |
| `bearboar-wolf-falls` | `8a950778` | KMC alone | 52119162649 | **PASS.** Out of combat, by wounds the test deals: the Wolf falls unconscious and its dwarf is thrown once, with one landing check, and lands unhurt; revived, it is ridden again; its death throws the rider once more. Pictures as for the Dog |
| `bearboar-elk-falls` | `8a950778` | KMC alone | 52120484670 | **PASS.** Out of combat, by wounds the test deals: the Elk falls unconscious and its dwarf is thrown once, with one landing check, and lands unhurt; revived, it is ridden again; its death throws the rider once more. Pictures as for the Dog |
| `bearboar-smilodon-falls` | `8a950778` | KMC alone | 52121815992 | **PASS.** Out of combat, by wounds the test deals: the Smilodon falls unconscious and its dwarf is thrown once, with one landing check, and lands unhurt; revived, it is ridden again; its death throws the rider once more. Pictures as for the Dog |
| `bearboar-leopard-falls` | `8a950778` | KMC alone | 52124299950 | **PASS.** Out of combat, by wounds the test deals: the Leopard falls unconscious and its Halfling is thrown once, with one landing check, and lands unhurt; revived, it is ridden again; its death throws the rider once more. Pictures as for the Dog |
| `bearboar-monitorlizard-falls` | `8a950778` | KMC alone | 52125581982 | **PASS.** Out of combat, by wounds the test deals: the Monitor Lizard falls unconscious and its dwarf is thrown once, with one landing check, and lands unhurt; revived, it is ridden again; its death throws the rider once more. Pictures as for the Dog |
| `taken-druid-smilodon` | `8a950778` | KMC alone | 52127972259 | **PASS**, the repeat of 51948761308 with the corrected check, now without other mods. A real Druid takes the Smilodon at level 1, is refused at 6 and rides and fights from it at 7. The pet's own character level is 6 here, as the Ranger's in 51974040279; the 1 in 51948761308 was with all mods, so it is not a difference between the classes |
| `taken-ranger-smilodon` | `a6842861` | KMC alone | 52131052330 | **PASS.** The Ranger's Smilodon again, on the build with 0.3.2, which changed the Ranger's list: refused at rank 6, ridden and fought from at rank 7, hips 0.25 to 0.26 m over the back |
| `cav07-plan-taken-druid-smilodon-04` | `a6842861` | all mods | 52131072442 | **PASS** with all mods and the corrected check: refused at 6, ridden at 7, hips 0.25 to 0.26 m. The pet's own character level is 1 here again. In the same run the record of the fixture's Horse shows level-ups that had to be taken by hand one by one; with KMC alone there were none to take. So with this set of mods a companion's levels wait for the player. Call of the Wild has code for it (`AnimalCompanionLevelUp`); it was not run alone to prove that it is the cause |
| `bearboar-bear-charges` | `a6842861` | KMC alone | 52132957712 | **PASS.** The charge repair on the build with 0.3.2: eight Mounted Charges on the Bear, which struck beside its rider every time (three hits, five misses), twice from inside the repaired 5 cm (2.411 and 2.378 m; ordinary reach 2.370 m) |
| `bearboar-wolf-turns` | `a6842861` | KMC alone | 52134720558 | **PASS.** Turn-based again, on the build with 0.3.2: bite on foot, then sword and bite from the saddle. No leg in the coat |
| `cav08-bearboar-cold-elk-save-04b-wait0-restored-carry` | `a6842861` | KMC alone | 52136843560 | **PASS**, both parts, on the build with 0.3.2: the ridden Elk saved, loaded in a fresh game, carried into another area. Same pair, hips 0.228 m over the back both times, and the rider could mount again at the end |
| `bearboar-dog-bodies` | `a6842861` | KMC alone | 52140223203 | **PASS.** Four dwarfs (a woman, three men of different builds, one of them left-handed too) and a human man and woman, on a Large Dog. Shins and boots 0 cm in the coat for all; hips 0.27 m over the back for the humans, 0.22 to 0.23 for the dwarfs. The humans' tunic flaps hang up to 29 cm into the body out of sight, as on the released Bear (42) and Boar (50). Pictures looked at: they sit on the saddle; a rock hides the wide view from the left |
| `bearboar-wolf-bodies` | `a6842861` | KMC alone | 52140241335 | **PASS.** Four dwarfs (a woman, three men of different builds, one of them left-handed too) and a human man and woman, on a Large Wolf. Shins and boots 0 cm in the coat for all; hips 0.25 m over the back for the humans, 0.22 for the dwarfs. The humans' tunic flaps hang up to 35 cm into the body out of sight, as on the released Bear (42) and Boar (50). Pictures looked at: they sit on the saddle |
| `bearboar-elk-bodies` | `a6842861` | KMC alone | 52142026242 | **PASS.** Four dwarfs (a woman, three men of different builds, one of them left-handed too) and a human man and woman, on a Large Elk. Shins and boots 0 cm in the coat for all; hips 0.26 m over the back for the humans, 0.23 for the dwarfs. The humans' tunic flaps hang up to 27 cm into the body out of sight, as on the released Bear (42) and Boar (50). Pictures looked at: they sit on the saddle |
| `bearboar-smilodon-bodies` | `a6842861` | KMC alone | 52143690758 | **PASS.** The same five dwarf cases and two humans, on a Large Smilodon. Shins 0 cm in the coat for all, boots 0; hips 0.26 m over the back for the humans, 0.22 to 0.23 for the dwarfs. Tunic flaps up to 26 cm into the body, out of sight. Pictures looked at: they sit on the saddle |
| `bearboar-monitorlizard-bodies` | `a6842861` | KMC alone | 52145055853 | **PASS.** The same five dwarf cases and two humans, on a Large Monitor Lizard. Shins 0 cm in the coat for all, boots 0; hips 0.24 to 0.25 m over the back for the humans, 0.21 to 0.22 for the dwarfs. Tunic flaps up to 29 cm into the body, out of sight. Pictures looked at: they sit on the saddle |
| `cav07-plan-bearboar-leopard-bodies-04` | `a6842861` | all mods | 52146772094 | **PASS.** The same five dwarf cases and two humans, on a Large Leopard (enlarged). Shins 0 cm in the coat for all, boots 0 but for the left-handed dwarf's 1.5 cm; hips 0.17 m over the back for the humans, 0.15 for the dwarfs. Tunic flaps up to 10 cm into the body, out of sight. Pictures looked at: they sit on the saddle; mist hides the wide view from the left |
| `bearboar-dog-rigs` | `a6842861` | KMC alone | 52148324968 | **PASS.** Ten builds of Halfling and Gnome (the other two rode it in its `small` run) on a Medium Dog. No leg or boot in the coat; hips 0.21 to 0.24 m over the back. Tunic flaps up to 10 cm into the body, out of sight. Pictures looked at: two Gnomes from both sides, sitting on the saddle; the others are measured |
| `bearboar-wolf-rigs` | `a6842861` | KMC alone | 52150025579 | **PASS.** Ten builds of Halfling and Gnome (the other two rode it in its `small` run) on a Medium Wolf. No leg or boot in the coat; hips 0.21 to 0.23 m over the back. Tunic flaps up to 3 cm into the body, out of sight. Pictures looked at: two Gnomes from both sides, sitting on the saddle; the others are measured |
| `bearboar-elk-rigs` | `a6842861` | KMC alone | 52151761892 | **PASS.** Ten builds of Halfling and Gnome (the other two rode it in its `small` run) on a Medium Elk. No leg or boot in the coat; hips 0.21 to 0.23 m over the back. Tunic flaps up to 11 cm into the body, out of sight. Pictures looked at: two Gnomes from both sides, sitting on the saddle; the others are measured |
| `bearboar-smilodon-rigs` | `a6842861` | KMC alone | 52153075917 | **PASS.** Ten builds of Halfling and Gnome (the other two rode it in its `small` run) on a Medium Smilodon. No leg or boot in the coat; hips 0.21 to 0.23 m over the back. Tunic flaps up to 6 cm into the body, out of sight. Pictures looked at: two Gnomes from both sides, sitting on the saddle; the others are measured |
| `bearboar-monitorlizard-rigs` | `a6842861` | KMC alone | 52154392841 | **PASS.** Ten builds of Halfling and Gnome (the other two rode it in its `small` run) on a Medium Monitor Lizard. No leg or boot in the coat; hips 0.20 to 0.23 m over the back. Tunic flaps 0 cm. Pictures looked at: two Gnomes from both sides, sitting on the saddle; the others are measured |
| `bearboar-dog-party` | `a6842861` | KMC alone | 52157326030 | **PASS.** A dwarf on a Large Dog beside a Halfling on their own Riding Dog. Each animal has its own saddle and rider; a boot 1.3 cm in at most. The Dog then shrinks: only that pair ends, the dwarf stands, the Dog's saddle is gone, and the Halfling rides on in the same pair. Pictures looked at |
| `small-saddles` | `a6842861` | KMC alone | 52157344563 | **game PASS, check FAIL: a fault of the measurement, not of the seat.** Halfling on the Horse and on a Horse that had grown: pass. On the Riding Dog one look counted the hips 7.7 cm beside the middle of the coat (limit 6). The pictures show the dog scratching itself with a raised hind paw; the paw came into the strip whose middle is taken. The Halfling sat in the middle of the saddle, 0.7 cm off, as in all runs compared; in 51874949875, a test build (`72287062`) from before 0.2.30, the dog twisted the same way and hips and saddle were in the same place within 1.1 cm. The failure stopped that case; its other checks, read by hand from the stored record, hold: ride, saddle, both sides, boot 5.2 cm at most (limit 10). The check is left as it is |
| `saddle-legs` | `a6842861` | KMC alone | 52158717617 | **PASS.** Two humans and a dwarf woman on the Horse and on the Mammoth. Horse, humans: shin 5.5 and 7.0, boot 8.6 and 12.5 cm in the coat (earlier runs: boot 9.6 to 12.2); joints where they always were. Mammoth, humans: boot 0 and 1.3 cm |
| `dwarf-mammoth` | `a6842861` | KMC alone | 52160319971 | **PASS, but it shows a fault of the released mod the check did not look for.** All five dwarfs sit as before, boots at most 1.8 cm in the coat. The human was fixed 0.17 too far forward (26 cm in the world) for this ride, the boot 16.4 cm in the coat: the mod took the seat's place from the Mammoth's back while it was swinging. The same in 5 of 90 recorded mountings, older builds too. Repaired apart from this branch in #156 |
| `bearboar-boar` | `a6842861` | KMC alone | 52162048024 | **PASS.** A dwarf on the released Boar: refused while Medium, ridden while Large, set down once when the growth ended, remounted. Boot at most 3.6 cm in the coat (limit 8) |
| `bearboar-ekunwolf` | `a6842861` | KMC alone | 52163429373 | **PASS.** Ekundayo's kind of wolf as an ordinary companion under a dwarf: refused while Medium, ridden while Large, walked, ran, turned, set down once when the growth ended, remounted. No leg in the coat; hips 0.21 to 0.25 m over the back. Not Ekundayo himself |
| `dwarf-mammoth` | `68474265` | KMC alone | 52169396909 | **PASS.** The candidate with the Mammoth's seat repaired (#156): five dwarfs and a human, all at exactly one place; the human's boot 0 cm in the coat, the dwarfs' at most 3.4 |
| `bearboar-elk` | `68474265` | KMC alone | 52171309437 | **PASS.** A dwarf on the Elk: refused at Medium, ridden at Large, walk, run, turn, growth ends, remount. No leg in the coat, hips 0.23 m |
| `bearboar-dog-party` | `68474265` | KMC alone | 52173104199 | **PASS.** Dog and Riding Dog in one party again: only the shrinking Dog's pair ends. Boots at most 3.7 cm in the coat |
| `cav07-plan-bearboar-leopard-bodies-04` | `68474265` | all mods | 52174607382 | **PASS.** Five dwarfs and two humans on a Large Leopard with all mods. Boots 0 but for the left-handed dwarf's 1.7 cm |
| `bearboar-smilodon-owner` | `b4c3197b` | KMC alone | 52230647664 | **PASS.** Whose animal wears a saddle: taken off when the link is withdrawn, none on a stranger's animal |
| `bearboar-smilodon-owner` | `db5a78e5` | KMC alone | 52232999788 | **PASS.** The same with an exchange: the new Smilodon wears the saddle, the former one, which still names its old owner, does not |
| `bearboar-dog-badfall` | `db5a78e5` | KMC alone | 52231867274 | **PASS.** The Dog collapses, the rider fails the landing (die 1), takes the 1d6 and lies on the ground; both recover and ride again |
| `bearboar-elk-tall` | `db5a78e5` | KMC alone | 52238005873 | **game PASS, check FAIL, then PASS with the corrected check:** the first check looked for the time spent standing in a place that does not hold it. A tall Elf in plate rides, turns, stands 90 s and fights while the Elk strikes. Boots at most 3.6 cm in the coat, the antlers never near. Pictures looked at |
| `bearboar-smilodon-tall` | `db5a78e5` | KMC alone | 52243041121 | **game PASS, check FAIL, then PASS with the corrected check** (as above). Claws and bite; no leg in the coat, hips 0.25 to 0.29 m over the back, the head never nearer than 84 cm to the body's middle. Pictures looked at |
| `bearboar-dog-tall` | `db5a78e5` | KMC alone | 52241948587 | **FAIL, a small flaw of the picture.** In one of 90 measured frames of the fight the Dog's neck touches the drawn rider as it throws up its head to bite. Riding, turning, 90 s of standing: nothing |
| `bearboar-dog-tall` | `69accaa7` | KMC alone | 52250236807 | **FAIL, the same flaw,** again in one frame, of 105. The place is now recorded: half a metre before the hips, 30 cm from every bone of the rider, nearest to one of the hanging skirt. The pictures show the stiff front of the mail skirt over the Dog's neck. The body is clear, and an unarmoured rider has no such skirt. The check is left as it is. While it scratches itself the Dog tips its back 30 degrees; the Elf stays on the saddle, a boot 7.3 cm in the coat at most, the head never nearer than 57 cm. Pictures looked at |
| `bearboar-ridingdog-aside` | `25820f78` | KMC alone | 52244646862 | **PASS.** Is a rider beside the middle found out? A Halfling on the Riding Dog reads 1 cm off its back bone; moved 8 cm to either side for one measurement, 9.0 and 7.0 cm, all eight times. This measure does not fail as the coat's middle did in 52157344563 above |
| `bearboar-monitorlizard-tall` | `25820f78` | KMC alone | 52247222742 | **PASS, but silent about the head:** in none of 699 frames was it measured. No leg in the coat, hips 0.23 to 0.31 m over the back. In the pictures, on a slope too, the head stays far before the rider |
| `bearboar-monitorlizard-tall` | `6c53d55c` | KMC alone | 52255371648 | **game PASS, check FAIL: the head was still not measured.** The new check for the head bones found none and said so. The seat itself as in 52247222742: no leg in the coat, hips 0.23 to 0.31 m over the back |
| `bearboar-monitorlizard-tall` | `7380fdbe` | KMC alone | 52262030523 | **PASS.** The head bones are switched off while the game runs, so the first search missed them. Now followed in all 683 frames: never nearer than 1.45 m to the middle of the rider's body, standing, running and biting |

The Monitor Lizard's is the only one of the six models whose points the game keeps from being read, and a saddle is fitted to those points. The
rider then kept the bareback seat, as intended for a model that cannot be read. The mod now gets the shape from Unity's own drawing of the stored
pose, and each point's bones from how far it follows when a bone is moved (`SkinWeights`); if that does not add up, the rider still sits bareback.

The Elk's saddle sits fairly far back. Drawn offline at six places along its back, only 3 cm further forward stays clean: from there on the
front flaps meet the rise of the shoulders and flare out sideways. It stays where it is until the pictures are judged.

When the Elk throws its head back in two of its standing animations, a tine passes in front of the rider. Every measured frame now compares the drawn
antlers with the drawn rider, arms included, face by face; a frame in which they cross, or come within 2 cm where the head is near the body, is refused. The
nearest seen is 4.8 cm, a Gnome on the Medium Elk (run 52045803001). The first estimates, from corner points and from the middle of the body, are
superseded. A tall Elf in plate rode, stood and fought on it without the antlers coming near (`bearboar-elk-tall`, run 52238005873).

The Elk picks its standing animations by chance. In the watchful one it turns its trunk up to 10 degrees: seat and rider turn with it, the flanks
do not, and a dwarf's toes, which reach 23 cm ahead of the ankle, went 9.1 cm into the coat. Earlier runs had not met that animation. The boots
of riders whose feet rest on the back are now held higher (the sole is taken 0.80 instead of 0.55 of the hip width under the ankle, the Elk only):
4.4 cm less for the dwarf, 0.6 for a Gnome in the same pose, computed; a human's legs hang beside the Elk and do not change. Raising `riseAhead`
instead to 0.50 was tried and dropped: a Gnome on a grown Elk would have spread the legs to 82 degrees. The Dog turns its trunk 30 degrees and more in
two of its standing animations; 8 cm was computed there for a dwarf and 5.6 cm seen, so it keeps its seat. The `stands` plans wait for exactly
these animations and count as not exercised without one.

## Checks of the readers

An independent review of `3dc29886` found that the readers let several faults through. Since then:

- the attack reader compares each full attack with the weapons the game says the animal bears, and each trip with the bite that caused it
  (`scripts/Test-CompanionAttackReader.ps1`, 19 made-up attacks);
- a loaded pair must be the saved animal in every record, in the saved seat, also after a change of area;
- beside a second pair, that pair's own seat is checked too;
- schema 3 saves never name these animals, and a saved seat of another body is refused, never excused as an ended growth.

A second review, of `17712583`, found ten more. The main ones:

- the plan suite did not pass at that commit (the texture step), and the Smilodon's `strikes` plan could not end in turn-based combat;
- **a single attack on foot in turn-based combat is not "after walking"**, as the reader said. The stored Bear and Boar runs did not walk at
  all. The game makes a full attack in turn-based combat only in the attack mode the player's cursor chose, which no plan touches. The plans now
  order one attack there and prove the full attack in real time;
- a plain ride must be the mount's own completed move, on a measured path, in one turn of the pair (`scripts/Test-TurnWalkReader.ps1`);
- weapons are read at the order itself; a trip needs the bite's own roll; two pairs are compared by their places in the world as well;
- a saved Small seat belongs to one sex and build, not only to one race.

Rounds four to six looked at the readers again, after the merge with 0.3.0 and 0.3.1, and found no fault in the mod itself. The rider's strike
in a Mounted Charge must now be free and the only one, the mount's must pay a whole standard action, Pounce counts only while the plan gives it,
and a loaded pair must be able to mount again at the end.

A later review, of `05b81dd8` (the Elk's boots), found no fault in play and five gaps in the newest checks. All are closed: a pair that only stands is
held to 8 cm in every sampled frame, not only in the last; the turned trunk must fall into that minute and that rider's ride; dwarf and Gnome are
told apart from other riders; the Riding Dog's saddle is made after the quality was set, and its renderer and leather are followed by identity (the
earlier plan with two dogs could not show either and is gone); the 5 cm of a charge are read from the unrounded numbers. Known and kept: an Elk's
rider without a saddle, which happens only when the Horse's tack cannot be read, holds the feet 1 to 2 cm higher and wider too.

The next review, of `a4f506fa`, again found nothing in play, and rejected the first way of holding the antlers against the drawn body: it compared
corner points, and a tine can pass through a cheek between two of them. Now the drawn faces are compared (`TriangleGap`,
`RuntimeAutomationHost.BarebackHead.cs`): no part of the animal's head may cross the drawn rider, broad or thin, skinned gear with them, in any
sampled frame; within 17 cm of the line through the body it must in that same frame stay 2 cm clear of the skin. Things held in the hands are not
compared, nor anything below the lap, where a neck may touch a knee. Also closed: a standing pair may not step or act; the Riding Dog's saddle must be
drawn and keep its mesh; a picture counts once and only for its own texture quality; a charge shows the repair only 1 mm or more past the old reach.

A last review, of `cdff0cee`, found nothing in play and six smaller gaps in that comparison, closed too: faces are chosen by their own nearest point and
not by their corners, the arms are included (80 cm around the line), a face is cut at the lap instead of kept or dropped whole, a crossing on the way into
the first pose counts, and an Elk whose antlers could not be measured is refused. The Monitor Lizard's skin stays unmeasured there: the game keeps its model from
being read. Its head was judged in the pictures; since the review of 27 December its head bones are followed too.

Not covered: a Mounted Charge whose rider kills the only enemy in reach before the mount can strike. That is allowed in play, but the reader
would call it a fault. The enemies of these plans have 3,000 hit points, so it does not arise.

## The review of 27 December

- **Whose animal wears a saddle.** The saddle went by the owner's size alone, so a stranger's animal of the same kind, or one that was exchanged and still
  named its old owner, could have worn one. Now it is worn by the present companion of one of the player's characters (`CompanionSaddlePolicy`): the
  animal names its owner, the owner names the animal, and the owner is in the player's roster and has not left for good. Whether the animal itself obeys the
  player at that moment is not asked, so a charmed one keeps its saddle. An animal without a view is not judged until it has one again; one whose view has no
  usable body wears none. The size asked is the owner's own, so an owner enlarged for a while keeps the saddle on an animal they cannot mount just then. The Riding Dog's own
  tack is unchanged. Plan `bearboar-smilodon-owner`: the link withdrawn, a stranger's animal, and an exchange in which the new animal wears the saddle and the former one does not.
- **The same seat after a remount** is now one distance in the world, not three along the animal's own axes: 4 mm to each side on an animal drawn 1.5 times are
  12 mm. All 112 pairs of the stored runs lie within 0.3 mm by the stricter measure, so no verdict changes.
- **A landing** must be one Mobility check against 15 whose recorded total, die and outcome agree with each other and with what the plan declares, and there is no second one in the whole run. All twelve landings of
  the six stored falls runs hold, and so do both stored trips. The failed one, with its 1d6 and the rider on the ground, has a plan of its own: `bearboar-dog-badfall`.
- **Tall riders** had never been seen in a fight or for long at rest: `bearboar-dog-tall`, `-elk-tall` (in plate from the start), `-smilodon-tall` and `-monitorlizard-tall`. The seat is measured and
  pictured while the animal's own strike is playing, and a run without such a moment does not count.
- **Codex reviewed the answers** on `b4c3197b`: no fault in the mod; one fault in the readers that would have refused every sound failed landing, and eight smaller gaps in what the new
  plans prove. All are corrected in the commit after it.
- **Codex reviewed those corrections** on `6c53d55c`: no fault in the mod, nothing lost in the merge of 0.3.3, and one real gap in the checks: the distance of the animal's head could pass without having
  been measured. Now every frame and every pose must have it. Where the skin cannot be read (the Monitor Lizard) the bones of the head are followed instead and must stay half a metre from the middle of the rider's
  body, because they lie up to 30 cm inside the head (seen: never nearer than 1.45 m, run 52262030523). A declared die must be the landing's own, and damage counts as a fall only if the ridden animal goes down in the same moment. Runs of older builds keep their verdict.

## Open

- Ekundayo with their own animal, before and after its story name.
- How far a leg lies under the coat is measured at the corner points of its surface; antlers and head are compared with the rider face by face, except the Monitor Lizard's, whose skin cannot be read: there the bones of the head are followed. Horse and Mammoth keep
  their released fixed seats, where "on one side" is still judged against the middle of the animal's place, not against its moving back.
- Taking an animal by a real level-up as a Druid and as a Ranger: both plans ran in the game (rows above; the Druid's reader has been repaired since). Other classes with the same list (Sacred Huntsmaster, Mad Dog, Sylvan Sorcerer, Animal Domain) are read from the game's data only.
