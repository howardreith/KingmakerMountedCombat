# Riding the stock Bear and Boar

**Released in [0.2.30](RELEASE-NOTES-0.2.30.md) ([#130](https://github.com/howardreith/KingmakerMountedCombat/pull/130)), together with the [saddles](MOUNT-SADDLES.md) (#144).** The text below
describes the bareback seat of #130 and its runs before the saddles; that seat remains only where no saddle can be made.
Mission: `Kingmaker-Mounted-Combat-Bear-and-Boar-Mission.md` (Bear first, then Boar). Seat numbers and their sources:
[BEAR-BOAR-SEATS.json](BEAR-BOAR-SEATS.json).

## State

| | Bear | Boar |
|---|---|---|
| Implementation | Offline tests pass | Offline tests pass |
| In-game behaviour | **Passed**: size rule, mounting, growth and its loss, remount, real-time and turn-based fights, the carried Bear's own attack, charge, bow and spell, collapse and death, a save loaded in a fresh game, travel to another area, growth running out after a load and on the way, mixed party | **Passed**: the same, and riding on below zero hit points by its own Ferocity |
| Visual fit | **Passed** by measurement and by eye, on both sides, for the bodies and motions listed below | **Passed** in the same way; the rider sits behind the mane crest, over the hindquarters (owner decision: stays) |

**Tested build.** Package `artifacts\KingmakerMountedCombat-0.2.27-bearboar-3d599704-diagnostic.zip` in DATA's lab folder, SHA-256
`7de2a487a96ef8bd48fb2cf565e2f6e7be88b3fff534b5b27e93c04ee16b6f4b`; its DLL
`42aa31254a291457f82c4b7c6d67092cdbdeaf9cab85be1916aae4059ac543dd`, module id `41f0867d-40ea-4afb-b800-ca22975fe066`. The mod's
source has not changed since `af546665`; every commit after it changes documents, test plans or their readers. DATA's final runs
use exactly this package, except the last seven with Call of the Wild (the `-huge`, `-stacked` and Boar runs), which use later packages with the same DLL. OLD LAPTOP builds each commit itself: from `af546665` on always the same DLL
`0cbaf2ae1d8da8f91b971207db0b7ece2745f9a5f6c93c394f72a860582efe9d`, the same source but
not the same bytes as DATA's. One frozen file for both machines was not possible this way. So each plan has passed on one machine or
the other, never on both with one file: DATA and OLD LAPTOP run different DLL bytes of the same source.

**Result.** On this source fourteen plans have passed for each animal, the save has been loaded again in four ways for each, and the leg test
has passed on Horse and Mammoth. With Call of the Wild both animals have been seen at every size they take there, and ridden at the largest.
(The `tune` plans served the choice of the leg setting and were not repeated.) The runs that failed are listed with their reasons below: on this
source they were faults of my plans, readers or the machines, except one boot tip 0.7 cm over the limit just after mounting a Huge Bear.
Later packages (`120a7b65`, `a5170071`, `52e45a57`) hold the same DLL; the last one is
`KingmakerMountedCombat-0.2.27-bearboar-52e45a57-diagnostic.zip`, SHA-256
`e6d992854195c48b439a92b5547209643323d3b4541fe88654bf46f8d4338dbc`.

All in-game evidence comes from the plan fixture; **nobody has played it**. The animals and their sizes are the game's own, but the
fixture hands them to a hired character: no companion was raised by playing. Anything not listed under [In the game](#in-the-game)
has not been observed there. What is still missing is under [Open](#open).

## What the player gets

- A character whose own active animal companion is the stock **Bear** or **Boar** gets the ordinary **Mount / Dismount**
  control, as for the Horse, Riding Dog and Mammoth. No new companion, class choice, feat or setting is involved, and
  companions in existing campaigns qualify as they are. A renamed companion is the same companion.
- **The size rule.** The mount must currently be at least one size category larger than its rider. A Medium rider
  (a dwarf, a human) needs a Large Bear or Boar; a Halfling or Gnome can ride a Medium one. Only the two creatures'
  current size categories decide: not the class level, not which mods are installed, not how large the model is drawn.
  A temporary size effect counts while it lasts.
- **Who can ride when** (measured in the game):

  | | Bear, base game | Bear, Call of the Wild | Boar, base game | Boar, Call of the Wild |
  |---|---|---|---|---|
  | At first | Medium: Small riders | Medium: Small riders | Medium: Small riders | Small: nobody |
  | With its lasting growth | Large: everyone | Large: everyone | Large: everyone | **Medium: Small riders only** |
  | A growth spell on top | Large | Huge: everyone | Large | Large: everyone, while the spell lasts |

- **Too small.** The control stays where it is and says why: *"This Boar is Medium now. The mount must be at least one
  size category larger than its rider. It can carry this Medium rider once it is Large or larger."* Nothing is spent
  and no move is made. When the companion grows, the same control works at once.
- **Size changes while riding.** If the pair stays legal (the mount grows further, or shrinks but stays larger), the
  rider stays seated at its own size. If the pair stops being legal (growth ends, the rider is enlarged), the rider is
  put on its feet beside the mount once: no fall, no damage, no prone, no action cost, and nothing remounts by itself.
- **Riders.** Medium bodies, and the twelve Halfling and Gnome rigs that already ride the Horse and Riding Dog. The seat
  is bareback: bent knees, a boot on each side.

## How it works

### Identity

`SupportedMountedProfiles` names the two exact pet units, read from the installed 2.1.7b data:
`AnimalCompanionUnitBear` `a207eff7953731b44acf1a3fa4354c2d` and `AnimalCompanionUnitBoar`
`3eb6ad60c8b9fe34fafa32e1f429ff5b`. The selection features that create them
(`f6f1cdcc404f10c4493dc1e51208fd6f`, `afb817d80b843cc4fa7b12289e6ebe3d`) are other objects and name no mount. A wild
animal, a summon or a lookalike has another unit; someone else's pet fails the ownership rule that every mount has.

### Size and feedback

- One rule in one place: `MountedSizePolicy.Refusal(rider, mount)` on `Descriptor.State.Size` of the two live units. Every
  caller that decides (selection, targeting, delivery, the mounted invariant, every restore) goes through
  `SupportedMountedProfiles`.
- The player's wording comes from `MountedSizePolicy.Refusal(mountName, rider, mount, seatExistsWhenLarger)`. Growth is
  promised only where a seat would follow it: not to a Medium rider on a Riding Dog, not to a rider away from its own size.
- `MountedPlayerActionEvaluator` no longer adds "must own an exact active supported mount" or "body rig is not supported"
  to a refusal that the pair itself already explains (`RecognizedOwnedMount`). An unrecognised companion still gets them.
- The game keeps one size change at a time, the latest, counted from the creature's own size (`UnitPartSizeModifier`,
  `ChangeUnitSize`): the companion's lasting upgrade and a timed growth do not add up. A Medium-born Bear or Boar is
  therefore Large at most by these means. With Call of the Wild they do add up and the Bear becomes Huge (seen). Mounted Combat only
  ever reads the result.
- A pair that stops being legal while mounted is ended by the existing invariant (`ValidateMountedInvariants` →
  `CleanupTrigger.CompanionInvalidated`). Its message now states the rule and names no single mount.

### The seat

The Horse and Mammoth seats are fixed numbers for one size. A Bear or Boar changes size, and its riders range from a
Halfling to a human, so the bareback seat is solved every frame (`Domain/BarebackSeatSolver`, pure geometry):

1. **Where the weight rests.** A point on top of the coat is declared in the spine bone's own frame (Bear `Spine1_M`,
   Boar `MiddleTorso`). It rides rigidly on that bone, so it stays on the skin through a stride, a lunge or a rearing
   claw swing. Only its position is used: the rider never inherits the bone's roll or pitch.
2. **Hips.** The midpoint of the rider's hip joints is put over that point, one thigh thickness above it
   (`SeatPadFraction` of the rider's own thigh).
3. **Legs.** Each leg is solved from its own thigh and shin length against the mount's measured outline: the foot bone
   lies on the coat plus the boot's thickness, on the hip's own side, at 0.93 (Bear) or 0.97 (Boar) of the leg's length; the knee bends
   outward, up and forward. The outline is held in the back's own frame, taken from the spine bone's current
   orientation, so the legs stay on the coat when the mount pitches into a stride or rears into a claw swing, while the
   hips and torso stay upright. Because the side comes from where the hip really is, a mirrored (left-handed) avatar
   needs no special case.
4. **Size.** Rider lengths are divided by the mount's current scale and the result goes back through the mount's
   transform, so a grown mount is simply a wider back under the same legs. The rider's anchor undoes the mount's later
   growth, so the rider keeps its own size. This is now its own decision, separate from the Small rigs' mirror handling.
5. **The rules' position.** The rider's root is placed from a declared point on the mount root's own frame and the
   rider's bone lengths, before the rider is first moved onto it. It never reads an animated bone, so position, reach
   and line of sight do not depend on the frame of mounting. It moves only when the mount's scale or the rider's
   measured legs change.

Nothing is sampled at attachment, so first mount, remount and reload give the same seat by construction.

The Boar's model stands behind its own root (the root is under the neck). Its visible seat is 0.74 behind the root on
level ground, but the rider's position for the rules is kept 0.30 behind it: mounted reach admits a rider at most 0.75 m
beyond the pair's own radius (`MountedCombatSpatialPolicy`), and a test holds that bound two size categories up.

**Slopes (seen in the game).** The game pitches a quadruped's model about its root to the ground it stands on: the Boar
stood 17° nose up and 9° nose down in the runs. The seat rides with the bone, so the rider stays on the same place of
the back, but over the unit's root that place moved between 0.53 and 1.06 behind and 0.99 and 1.36 above (model units;
times 1.5 on a Large Boar). The rules position does not move. On a Large Boar on a steep climb the rider is therefore
drawn about 1.1 m behind the point the rules use, against 0.67 m on level ground. The Bear's seat is over its root and
moves a few centimetres.

### Saves

- New profile ids: `medium-humanoid-bear-v1`, `medium-humanoid-boar-v1`, and `small-<race>-<sex>[-fat|-thin]-bear-v1` /
  `-boar-v1` for the twelve Small rigs. One id per species and rig for every legal size; no size is stored. The original
  twenty-four Small declarations keep their order and ids. Schema 1 and 2 keep their Medium Horse and Mammoth whitelist.
- **A saved profile never waives the size rule.** Each restore asks again once the units are ready. If the two units,
  their ownership and the mount species are exactly the saved ones and only the current sizes refuse (growth ended, a
  rider was resized), that is ordinary play (`MountedSizeExpiryPolicy`): that rider stays on foot, placed beside its
  companion as a dismount places it; its action debt and control rows are kept; every other pair restores.
  - area arrival: retired like a capital arrival, the others restore;
  - world-map travel, events: dropped individually (as before), now with the size reason;
  - loading an exploration save: the pair leaves the set before any owner is imported.
- Kept strict on purpose: a save taken in combat (its saved turn belongs to the pair), an arriving pair with saved turn
  obligations, a size lost during the Small rig wait after it has pinned its pairs, and every other changed profile.
- **Downgrade.** A save that holds a mounted Bear or Boar pair carries a profile id an older build does not know. An
  older build refuses that archive's mounted state. Do not expect an older build to restore it; dismount before saving
  if the save must also load on an older build.

## Measurements

Offline, from the installed game's own files (nothing is copied into the repository): each companion's prefab bundle was
read, its skeleton posed from its own clips, and its skinned mesh evaluated in each pose. The tools are kept in the lab
(`analysis-cache\bear-boar-20261224\tools`).

| | Bear | Boar |
|---|---|---|
| Model | `BearMedium`, body scale 0.7 | `Boar`, body scale 1 |
| Spine | `LowerTorso` → `Spine1_M` → `UpperTorso` | `LowerTorso` → `MiddleTorso` → `UpperTorso` |
| Back top at the seat (Medium) | 1.17 m, flat from hips to shoulders | 1.25 m, in the dip behind the shoulder crest (crest 1.39) |
| Outline 0.10 / 0.30 / 0.50 below the top (widest over the legs' stretch, idle to run) | 0.28 / 0.41 / 0.50 | 0.23 / 0.41 / 0.47 |
| Back tilt | walk 16°, run 20°, bite 14°, claw swings up to 43° | — |
| Seat point against the skin, walk | +0.002 to +0.007 | −0.010 to +0.005 |
| Seat point against the skin, run | −0.004 to +0.045 | −0.026 to +0.022 |
| Seat point against the skin, attacks | −0.009 to +0.069 (bite, both claws) | −0.016 to +0.009 (gore) |
| Seat travel in an attack | up to 0.4 m back and forward, 0.3 m up | 0.4 m forward |

The whole seat was then simulated offline with the solver's own arithmetic: legs of 0.32, 0.47, 0.62 and 0.90 m, each
animal at its own size and one and two categories larger, through every clip, testing each joint and limb middle against
the skinned triangles. With the legs following the back's tilt nothing lies under the skin in any clip. With upright legs
the Bear's claw swings put shins and feet 5 to 17 cm under it. A first, narrower outline (the seat's own slice at rest,
feet further forward) put short legs 3 to 13 cm into the Bear's shoulders. A simulation is not a render: see
[In the game](#in-the-game).

A seat a fixed height above the bone, without the bone's rotation, was rejected: it sank 0.03 to 0.06 into the Bear's
coat through the walk and up to 0.17 in a claw swing. On the Boar, `LowerTorso` kept the point 0.01 to 0.06 under the skin
in every moving clip. The game multiplies the whole view by 1/0.66 for each size category above the unit's original
size (`UnitEntityView.GetSizeScale`); the mount-local values follow it unchanged.

## Offline checks

- Unit tests (`tests/`): the size table for Medium and Small riders against every mount size; the refusal wording; the
  ordinary-expiry policy and its strict cases; the Small matrix (forty-eight declarations, the original twenty-four in
  order, one unambiguous profile per rig, species and mount size); the solver (hips, feet outside the coat on their own
  side at the bent length, knees outside the coat, the rule position keeping the rider's height at every scale and
  staying inside the reach allowance, malformed profiles refused).
- `Test-MountedAlpha2SeatAttachment.ps1` compiles the real attach, frame and release code against a Unity double: the
  Bear's anchor and seat are identical for three different mounting frames; a grown mount keeps the rider's clearance;
  every rider gets the leg repair, on every mount, once per ride; dismount returns the pelvis to its animation pose.
  The double has no chained scale, so scale applied twice would only show in the game (it did not: rider scale 1.000 on
  Medium and Large animals).
- Results on `af546665`, 24 December: unit tests 1742/0, seat harness 24/0, slot harness 17/0; **Candidate 9/9**. The plan
  suite failed two of 1111 checks: both pinned the plan engine as it was before the `save` step (twenty-one steps, and the
  admission check without its one exception during the write). They now pin the new form, the exception's bounds included.
- Results on `7e9a0629` (DLL `64d05e3a…`), 24 December: unit tests 1738/0; Fast 5/5; **Candidate 10/10**
  (`Test-Harness`, paired activation, artifact manifest and assembly contracts, with the horse-seat, Small-reader and
  crowded-plan suites as focused checks); the plan engine suite `Test-CavalierPlan.ps1` 927/0. Later commits change
  documents and the two fight plans only (Fast 5/5 on `8d32e887`); the mod's DLL is the same `64d05e3a…` in every
  package since.
- Not covered by a test: the third review's fix (no growth promised to a Small body without a declared rig) sits in a
  game-bound class with no harness.

## Native plans

The only native route that works on this machine today is the plan fixture (`cavalier-plan`). It hires a disposable
character, retrains it to a Fighter (no companion), gives it a body (`inject body`) and the game's own companion feature
(`inject fact`): the game's `AddPet` makes the real stock pet. Lasting growth is the game's own upgrade feature
(`AnimalCompanionUpgradeBear`/`Boar`, the fact the seventh companion rank adds); timed growth is the Animal Growth effect.
This is disclosed setup: the pet and its size are native, the way it was reached is not a played level-up.

`observe seat` records the sizes, the Mount control's own answer, the rider's legs, the seated joints in the mount's
frame against the mount's live skinned surface, and renders from both sides, a front and a rear quarter, close on the
legs, and the ordinary camera. Between two observations every sixth frame of the mounted pair is measured against the
live surface and moving frames are rendered.

| Plan | What it runs |
|---|---|
| `bearboar-bear`, `bearboar-boar` | A Medium dwarf: refused while equal, mounted when larger, rest, walk, a timed growth running out while ridden, remount |
| `bearboar-*-small` | A Halfling: growth and return while seated, the rider enlarged, remount, two more rigs |
| `bearboar-*-rigs` | The remaining Small rigs |
| `bearboar-*-bodies` | Medium bodies: dwarves of both sexes and builds, a left-handed dwarf, humans |
| `bearboar-*-fight` | The animal's own full attack on foot, then the mounted pair's ordinary attack in real time |

Added after the review of `1e98ebf8` (and `bearboar-bear`/`-boar` extended: they now begin with one ordinary ride of
the hire's own Horse in the same build, and add an eleven-metre ride and a turn straight back):

| Plan | What it runs |
|---|---|
| `bearboar-*-arms` | An armoured dwarf: the animal's full attack on foot, then a kept mounted order in which the rider strikes and the carried animal makes its own attack |
| `bearboar-*-ranged` | A longbow shot and a spell from the saddle |
| `bearboar-*-charge` | A mounted charge from nine metres |
| `bearboar-*-turns` | Turn-based: the animal's full attack on its own turn, the rider's attack on its turn, a kept order on the next turn |
| `bearboar-bear-huge` | Only with Call of the Wild (`cav07`): the Bear grows to Huge under a dwarf, is ridden, mounted again, then carries a stout dwarf and a Halfling and shrinks to Large under the last one |
| `bearboar-boar-stacked` | Only with Call of the Wild (`cav07`): the Boar refuses a dwarf at Medium, carries one at Large, then a Halfling, and shrinks to Medium under the last one |
| `bearboar-*-sizes` | The size rule and its wording at every size the installation gives the animal, for a dwarf and a Halfling; nobody mounts. The same plan reads the base game and the Call of the Wild profile |

**The drawn rider against the drawn mount.** A joint or the middle of a bone can lie outside a coat while the boot around
it is inside, so since the review every seat observation and every sampled frame also places each vertex of the rider's
baked meshes in the animal's frame and asks how deep it lies under each of the animal's baked skins. Depths are reported
in world metres for the thigh, the shin, the boot, the rest of the body and carried meshes. The measurement checks
itself in every row: the spine bone must read inside the animal, a point under the belly outside, and the baked rider
must lie on the rider's own bones.

`cav08-…` run ids use the base game with Mounted Combat alone (the companions' own sizes); `cav07-…` ids use the full
mod profile, for the Call of the Wild comparison.

The fixture's hostile-target spawner admitted only Horse, Riding Dog and Mammoth pairs; it now also admits the two new
pet units, which the fight plans need. Seat renders switch the camera's depth of field off for the frame of the render
(it blurred every close picture of the first three runs) and put it back; the ordinary-camera picture keeps it.

## In the game

Machine: **DATA**, except the runs listed under OLD LAPTOP. Base game plus Mounted Combat,
Unity Mod Manager 0.33.0, isolated disposable save root `cav08-minimal-horse-02`. After every run the guarded
restoration was read back and verified (Mods and save digests equal, no lock, no game process).

| Run | Commit, DLL | Verdict | What it ran |
|---|---|---|---|
| `cav08-plan-bearboar-bear-01` | `0d586f04`, `8e4363e6` | **PASS** | Dwarf and Bear: refused at equal size, mounted at Large, rest, walk, timed growth running out, remount |
| `cav08-plan-bearboar-boar-01` | `0d586f04`, `8e4363e6` | **FAIL (reader)** | The same on the Boar. Every step ran and the game result passed; my remount check compared the hips over the unit's root on two different slopes (0.31 apart). Evidence kept |
| `cav08-plan-bearboar-bear-small-01` | `0d586f04`, `8e4363e6` | **PASS** | Halfling on a Medium Bear: walk, Bear grows and shrinks under the seated rider, rider enlarged, remount, a Gnome and a left-handed Halfling |
| `cav08-plan-bearboar-boar-02` | `02c6e9fc`, `b62e709e` | **PASS** | The Boar dwarf plan again, the remount check measured from the back |
| `cav08-plan-bearboar-boar-small-01` | `02c6e9fc`, `b62e709e` | **PASS** | The Small plan on the Boar |
| `cav08-plan-bearboar-bear-rigs-01` | `02c6e9fc`, `b62e709e` | **PASS** | Ten more Small rigs on the Medium Bear |
| `cav08-plan-bearboar-boar-rigs-01` | `02c6e9fc`, `b62e709e` | **PASS** | Ten more Small rigs on the Medium Boar |
| `cav08-plan-bearboar-bear-bodies-01` | `02c6e9fc`, `b62e709e` | **PASS** | Seven Medium bodies on the Large Bear |
| `cav08-plan-bearboar-boar-bodies-01` | `02c6e9fc`, `b62e709e` | **PASS** | Seven Medium bodies on the Large Boar |
| `cav08-plan-bearboar-bear-fight-01` | `02c6e9fc`, `b62e709e` | **FAIL (fixture)** | Stopped at the first spawn: the fixture's target spawner refused a Bear pair. No attack was made |
| `cav08-plan-bearboar-boar-fight-01` | `02c6e9fc`, `b62e709e` | **FAIL (fixture)** | The same refusal for the Boar |
| `cav08-plan-bearboar-bear-fight-02` | `d007476e`, `64d05e3a` | **FAIL (plan)** | The Bear's own full attack on foot ran (claw, claw, bite). The rider then mounted where the Bear stood, one metre from the lane point of the second hostile; the spawner refuses a hostile nearer than three metres |
| `cav08-plan-bearboar-boar-fight-02` | `d007476e`, `64d05e3a` | **FAIL (plan)** | The Boar's gore on foot ran (hit, 11 damage); the same plan mistake |
| `cav08-plan-bearboar-bear-fight-03` | `8d32e887`, `64d05e3a` | **FAIL (reader)**, game PASS | Every step ran: the Bear's full attack on foot, mount, ride, the rider's sword attack from the saddle, dismount. The generic reader expects one "act" record per order and a three-attack full attack writes three. The plan's own three cases pass |
| `cav08-plan-bearboar-boar-fight-03` | `8d32e887`, `64d05e3a` | **PASS** | The Boar's gore on foot, then the mounted pair closes and the rider attacks from the saddle |

The corrected remount check, run offline over the evidence of `boar-01`, passes all six cases; its recorded verdict
stays FAIL. `bear-fight-03` also stays FAIL: I did not change the shared reader's rule, because that needs its own suite
and the budget was nearly spent. Fifteen native launches in all: nine passed.

### Runs after the owner's review (24 December, afternoon)

Build `4f173adc`, DLL `8bf5d0a0`; DATA, base game. Mods, saves and preferences were read back equal after every run. These
runs were made to find defects: the build has changed since, and none of them counts as acceptance.

| Run | Verdict | What it showed |
|---|---|---|
| `cav08-plan-bearboar-bear-02` | not launched | A remote desktop session connected between the dry run and the launch, the screen changed, the launcher refused. Nothing was staged |
| `cav08-plan-bearboar-bear-arms-01` | **FAIL (fit)**, game PASS | Armoured dwarf. **The carried Bear made its own attack in the same kept order as the rider** (first time seen). Scabbard and mail skirt hang through the Bear |
| `cav08-plan-bearboar-bear-ranged-01` | **FAIL (fit)**, game PASS | A longbow shot and a spell from the saddle; same fit defect |
| `cav08-plan-bearboar-boar-03` | **FAIL (fit)**, game PASS | With a Horse control ride first (mounted, rode, dismounted). The lane was a hillside, 7 m up in 11: the back pitched up to 57 degrees and the dwarf stayed seated |
| `cav08-plan-bearboar-bear-savetimed-01` | **FAIL (fit)**, game PASS | **The game wrote the save of the mounted pair** inside the run's own root. The cold load was not started. My readback stopped on a changed screen (remote desktop left); Mods, saves and preferences were equal |

Second set, build `5501f133`, DLL `74d2aa79`; DATA, base game, every restoration read back equal:

| Run | Verdict | What it showed |
|---|---|---|
| `cav08-plan-bearboar-bear-tune-01`, `-boar-tune-01` | **FAIL**, stopped at the sixth body | Six leg settings on five bodies per animal. The Halfling was thrown off within a second: **mounting an already Large animal ended every Small rider's pair** |
| `cav08-plan-bearboar-bear-02` | **FAIL (fit)**, game PASS | The whole dwarf plan with a Horse yardstick: the accepted Horse seat has 0.096 m of boot and 0.22 m of skirt flap inside the animal; the Bear had 0.12 and 0.23 |
| `cav08-plan-bearboar-bear-save-01` | **FAIL (fit)**, game PASS | A second guarded save of the mounted pair |
| `cav08-bearboar-cold-bear-save-01` | not launched | A cold load needs a passed save run |

Three defects of this branch, found by these runs and by looking again at their pictures, corrected after `5501f133`:

1. **Small rider on an already enlarged animal.** The rider's anchor took the mount's scale, the rider's own local scale
   became its inverse, and the Small rig check read another body. Growing while seated was fine, which is all the earlier
   runs had tried. By reading, the released Horse and Riding Dog seats have the same fault when enlarged before mounting;
   the correction covers them and changes nothing at their own size.
2. **Boots in the flank.** The coat was read at the foot bone's height; it is read at the sole now.
3. **A Medium woman's right leg hung inside the animal** (the game's female doll; the Small riders' repair now serves every
   rider on every mount). The renders of the first body sweeps already showed it. The statement that nineteen bodies sat with
   both legs outside was wrong for the women: their right side had not been looked at. By reading, a Medium woman on the
   Horse or Mammoth of the released mod lacks the same repair; the owner asked on 24 December for the correction
   everywhere. The plan `saddle-legs` seats women of two races and a man on both and shows the fault and its repair (below).

What the drawn-mesh measurement found: with every joint and limb middle outside the skin, 97 vertices of a plain dwarf's
lower legs lay more than 5 cm inside the Bear. The clearance is a share of the leg's length; a dwarf's leg is short and
thick. Correction in progress: the drawn thickness of each body's legs, a tuning pass over several settings, and the same
measurement on the accepted Horse seat as a yardstick. Gear that hangs from the hips (scabbard, skirt flaps) is told apart
from the leg by the bone that moves it.

Third set, build `9a8a631a`, DLL `43834f09`, package `c57cf352`; DATA, base game, every restoration read back equal.
(The first queue, on `fc12e9cc`, stopped at the Fast gate: a test harness lacked the new anchor scale rule. Nothing was
launched; the harness now compiles the actual rule.)

| Run | Verdict | What it showed |
|---|---|---|
| `cav08-plan-bearboar-bear-grown-01` | **PASS** | Defect 1 is gone: a Halfling mounted the already Large Bear, stayed for six seconds and rode off; the same seat as when the Bear grew under him |
| `cav08-plan-bearboar-bear-tune-02`, `-boar-tune-02` | **PASS** | Nine bodies on each animal. Defect 3 is gone: both legs of every woman are drawn on their own sides (each body looked at from the left, the right and the front). Boar: no calf or boot in the coat on any of the nine at the shipped setting. This plan's PASS says the table is complete and put back; it judges no fit, so the fit is read from the numbers and pictures |
| `cav08-plan-bearboar-bear-save-02` | **FAIL (fit)**, game PASS | The dwarf's boot lay 8.3 cm in the Bear against a bound of 8. The same setting had read 5.6 cm a run earlier |
| `cav08-bearboar-cold-bear-save-02` | not launched | A cold load needs a passed save run |

**Why the Bear's fit changed from run to run.** Its spine sways, so its flank swells to one side, and one rendered frame
says little. `tools/legsim.py` in the lab folder runs the leg solver over every sampled frame of the animals' own clips
against their skinned meshes. It gives the calf depths the game measured to within a few millimetres (11.3 against
11.6 cm for a human woman, 9.3 against 9.4 for a dwarf). The old Bear setting would have failed in the combat stance
as well (about 13 cm). The Bear's leg is now bent a little more (0.93) and set wider (clearance 0.08, sole 0.65): in that
calculation every body stays within the 8 cm bound in the idle, alert, walk, run and attack clips. The Boar was clear in
all of its clips and is unchanged. Exception: a Small rider's boot during the Bear's own spell-casting clip, which a
companion Bear does not normally play. The price is a wider straddle: standing on a Large Bear a dwarf's hip-to-foot line
lies about 18 degrees below level (it was 26), a human's about 37 (42), a Halfling's about 12 (17). The bound was not changed.

### Runs on OLD LAPTOP (24 December, from 22:52 UTC)

Unity Mod Manager 0.33.3, base game (the `saddle-legs` runs with the laptop's whole mod folder), through `kmtest`; the laptop's own result says `pass` only when the game, the reader and
the restoration all pass. Evidence: `C:\Users\howar\AppData\Local\kmtest\results\<job>` on DATA, the whole of it on the laptop.

| Run | Commit | Job | Verdict | What it showed |
|---|---|---|---|---|
| `cav08-plan-bearboar-bear-04` | `231fe310` | 51681584865 | **PASS** | The whole dwarf plan with the new Bear leg setting: at rest, walking, eleven metres and a turn back, the boot at most 3 cm and the calf at most 3 cm in the coat over 80 measured frames |
| `cav08-plan-bearboar-bear-save-04`, then `cav08-bearboar-cold-bear-save-04` | `231fe310` | 51683012774 | **PASS**, both | The game saved the mounted pair; a fresh game loaded that save and the pair was restored |
| `cav08-plan-saddle-legs-01` | `b3e8bc73` (before the repair) | 51683550438 | **FAIL**, game PASS, as intended | **The released fault, shown.** A human and a dwarf woman on the Horse and on the Mammoth: 312 drawn points below the left knee, none below the right. The man has 312 and 308 |
| `cav08-plan-saddle-legs-02` | `af546665` (repair for every rider) | 51685005557 | **PASS** | All six riders 312 and 308. Seats within 1 cm of the run before |
| `cav08-plan-bearboar-bear-save-04`, then `cav08-bearboar-cold-bear-save-04` | `af546665` | 51685983718 | **PASS**, both | The same with the repair for every rider; the seat looks the same before the save and after the load, from both sides and the front |
| `cav08-plan-bearboar-bear-turns-04` | `af546665` | 51686943215 | **FAIL (reader)**, game PASS | **Turn-based fight, first time seen.** The Bear clawed on its own turn on foot, the armoured dwarf struck from the saddle on its turn, and the carried Bear then made its own claw attack. My check refused feet 0.089 apart in height during that swing: the Bear's back was tilted 7.6 degrees, the line between the feet 6.8. The legs follow the back by design; the check now allows the back's own slope and 0.03 more, and still 0.08 on a level back. Read again with it, the evidence passes and three altered copies are refused. The verdict stays FAIL |
| `cav08-plan-bearboar-bear-arms-04` | `af546665` | 51687636288 | **FAIL (reader)**, game PASS | The same fault of my check: back tilted 8.0 degrees, line of the feet 7.1 |
| `cav08-plan-bearboar-bear-turns-04` | `9fda0472` | 51688277717 | **PASS** | The turn-based fight, run again with the corrected check |
| `cav08-plan-bearboar-bear-arms-04` | `9fda0472` | 51689143379 | **PASS** | The dwarf in plate strikes from the saddle, the carried Bear attacks in the same order. Seen: both armoured legs clear of the coat; the scabbard goes through the flank |
| `cav08-plan-bearboar-bear-charge-04` | `9fda0472` | 51690621333 | **PASS** | Mounted charge. Boot at most 0.061 in the coat while moving, 0 after it |
| `cav08-plan-bearboar-bear-falls-04` | `9fda0472` | 51691217726 | **FAIL (reader)**, game PASS | The Bear went down at -3 and the rider was thrown once; out of combat the game itself wakes an unconscious unit on the next tick (`UnitReturnToConsciousController`), and my check looked after that. It now reads the trace; six altered records are refused |
| `cav08-plan-bearboar-bear-ranged-04` | `9fda0472` | 51691784953 | **PASS** | A longbow shot and a spell from the Bear's back |
| `cav08-plan-bearboar-bear-falls-04` | `a492f23c` | 51692418693 | **PASS** | Collapse, recovery, riding again and death; one fall for each |
| `cav08-plan-bearboar-bear-bodies-04` | `a492f23c` | 51693442136 | **PASS** | Seven riders in turn (five dwarves, one left-handed and one a woman; a human man and woman): 312 and 308 leg points each, boot at most 0.006, calf 0.038, thigh 0.054 in the coat. Seen: both sides of all seven. The close far-side pictures are cut open by the camera and show no leg; the wide ones do |
| `cav08-plan-bearboar-boar-04` | `a492f23c` | 51694055953 | **PASS** | The Boar's whole ride with the seat numbers 0.97, 0.05, 0.45: refused at equal size, then standing, walking, running, turning, dismounting and mounting again. Boot 0 in the coat at rest, at most 0.027 moving; thigh at most 0.051; the back tilts up to 49 degrees. Seen from both sides and the front |
| `cav08-plan-bearboar-boar-falls-04` | `a492f23c` | 51695751749 | **FAIL (plan)** | **A grown Boar is ferocious in the base game.** Its growth (`AnimalCompanionUpgradeBoar`) grants Ferocity itself. My plan gave it another and took only that back, so it rightly stood at -3 with its rider for a minute. The plan now uses the Boar's own Ferocity: wounded below zero, healed under its rider, then killed by a wound past its Constitution |
| `cav08-bearboar-cold-bear-save-04b-wait0-restored-carry` | `a492f23c` | 51697124476 | **PASS** | The mounted Bear saved, the game closed and started, the save loaded, then into another area: the same pair (generation 1) throughout, nobody mounts again, no failed or retired pair. Seen before and after the change from both sides and the front |
| `cav08-plan-bearboar-boar-falls-04` | `04345ace` | 51699031524 | **FAIL (reader)**, game PASS | Ridden on at -3, healed under its rider, dead at -50 with one rider fall and no harm. Out of combat the game wakes a companion that died into Death's Door in the same frame, as it does a fainted one; the reader now accepts that only where the trace shows that condition. Twelve altered records are refused |
| `cav08-bearboar-cold-bear-savetimed-04-wait100-on-foot-none` | `04345ace` | 51700575819 | **FAIL (reader)**, game PASS | **A timed growth that runs out after the load.** The pair came back mounted, 100 game seconds later the Bear was Medium and the rider on foot beside it, unhurt, no Dismount ordered; Mount stays visible, disabled, with the size as the reason. My helper expected such a rider to hold no controls, against the design above; it now requires exactly the two. Five altered records are refused |
| `cav08-plan-bearboar-boar-falls-04` | `6602b43b` | 51702395782 | **PASS** | Ridden on below zero by its own Ferocity, healed under its rider, killed with one rider fall |
| `cav08-bearboar-cold-bear-savetimed-04-wait100-on-foot-none` | `d645f298` | 51703858448 | **PASS** | The growth that runs out after the load, run again with the corrected helper |
| `cav08-bearboar-cold-bear-savetimed-04b-wait0-on-foot-expire` | `d645f298` | 51706108897 | **PASS** | The growth runs out on the way to another area (the clock moved 80 seconds on by the game's own method): the pair is retired once by the arrival's size check, none failed; the rider stands beside a Medium Bear, unhurt |
| `cav08-bearboar-cold-boar-save-04` | `d645f298` | 51707438523 | **PASS** | The mounted Boar saved and loaded in a fresh process: the same pair, boot 0 in the coat, the ordinary Dismount afterwards. Seen from both sides and the front |
| `cav08-plan-bearboar-bear-party-04` | `d645f298` | 51710210190 | **PASS** | A dwarf on the Bear beside a Cavalier on their own Horse |
| `cav08-plan-bearboar-boar-turns-04` | `d645f298` | 51711770104 | **PASS** | The Boar on foot on its own turn, the rider from the saddle, then the carried Boar. Boot 0. Seen from both sides; the scabbard goes through the flank |
| `cav08-plan-bearboar-boar-arms-04` | `d645f298` | 51713049601 | **PASS** | Rider in plate; boot 0, thigh at most 0.050 |
| `cav08-plan-bearboar-boar-charge-04` | `d645f298` | 51714240996 | **PASS** | Back tilted 38 degrees at the end; boot at most 0.005, thigh 0.087, the deepest thigh of these runs |
| `cav08-plan-bearboar-boar-ranged-04` | `d645f298` | 51716572479 | **PASS** | A longbow shot and a spell from the saddle |
| `cav08-plan-bearboar-boar-bodies-04` | `d645f298` | 51717481809 | **PASS** | Seven riders: 312 and 308 leg points each, boot 0, thigh at most 0.066. Seen from both sides |
| `cav08-plan-bearboar-boar-party-04` | `d645f298` | 51718382177 | **PASS** | A dwarf on the Boar beside a dwarf on a Bear |
| `cav08-plan-bearboar-bear-04` | `d645f298` | 51719006711 | **PASS** | The whole ride with the leg repair for every rider: boot at most 0.030, calf 0.029, thigh 0.052, as before it |
| `cav08-plan-bearboar-bear-fight-04` | `d645f298` | 51720034284 | **FAIL (Steam check)**, game PASS | Steam's `cloud_log.txt` reached 1 MiB and rolled over between two lines of this game exit; the last `offlineMode=true` line is in `cloud_log.previous.txt`, which the check does not read. Steam stayed logged off. The check is unchanged |
| `cav08-plan-bearboar-boar-fight-04` | `d645f298` | 51720840192 | **refused** (infrastructure) | The same check, before the game started. No further run was submitted to the laptop |

Seen in the same pictures, not changed here: **a dwarf sits too low on the Horse.** That seat takes the height of the rider's
own standing pelvis; a dwarf's is 0.33 m lower than a human's, so the boots lie up to 27 cm inside the horse and one leg does
not show. The released mod has this; it is not the missing leg above. For the owner to decide.

### Final runs on DATA (25 December, from 04:20 UTC)

The package named under [State](#state), Unity Mod Manager 0.33.0. `cav08` runs: base game and Mounted Combat alone. `cav07` runs: the
owner's whole mod list, with Call of the Wild 1.14.4c-2.1. Evidence: `runtime-evidence\<run>` in DATA's lab folder.

| Run | Verdict | What it showed |
|---|---|---|
| `cav08-plan-bearboar-bear-fight-04` | **PASS** | Real-time fight: the Bear on foot, then the dwarf from the saddle. Boot 0.095 in the coat for a moment while closing in, limit 0.10 in motion |
| `cav08-plan-bearboar-boar-fight-04` | **PASS** | The same with the Boar |
| `cav07-plan-bearboar-bear-sizes-04` | **FAIL (settlement)**, game PASS | See "The blocked run" below |
| `cav07-plan-bearboar-bear-sizes-03` | **PASS** | **Call of the Wild adds growth up.** The Bear was Medium, Large with its lasting growth, **Huge** with a growth spell on top, Large with the spell alone, Medium after it. The Mount control answered by the rule each time, for a dwarf and a Halfling. Nobody rode the Huge Bear |
| `cav07-plan-bearboar-bear-04` | **PASS** | The dwarf's whole ride with the owner's mod list: boot at most 0.026 in the coat, calf 0.019, thigh 0.044 |
| `cav07-plan-bearboar-bear-huge-01` | **FAIL (plan)** | A dwarf, a stout dwarf and a Halfling rode the Huge Bear with the boot at most 0.034 in the coat; then my plan waited 60 seconds and the plan engine ends a wait at 40 |
| `cav07-plan-bearboar-boar-huge-01` | **FAIL (plan)** | The Mount control rightly refused a dwarf: the Boar was Medium with its lasting growth. The plan was withdrawn |
| `cav07-plan-bearboar-boar-sizes-01` | **PASS** | With Call of the Wild the Boar is born Small, Medium with its lasting growth, Large only with a growth spell on top; the control answered by the rule each time |
| `cav07-plan-bearboar-boar-savetimed-01` | **FAIL (plan)** | The spell alone leaves that Boar Medium, so the dwarf was rightly refused and nothing was saved. Not a plan for this mod list |
| `cav07-plan-bearboar-boar-stacked-01` | **PASS** | The Medium Boar refuses the dwarf; made Large it carries the dwarf through a ride and then a Halfling, who stays seated when it shrinks to Medium. Boot at most 0.005, thigh 0.040. Nine altered copies are refused |
| `cav07-plan-bearboar-bear-huge-02` | **FAIL (fit)**, game PASS | The whole ride went through and the Halfling stayed seated when the Bear shrank to Large. One reading 0.47 seconds after mounting had the boot tip 0.087 in the coat (limit 0.08); over the next 36 seconds at most 0.021 |
| `cav07-plan-bearboar-bear-huge-03` | **PASS** | A dwarf, a stout dwarf and a Halfling on the Huge Bear, measured two seconds after each mounting; the Halfling stays seated when the Bear shrinks to Large. At rest every boot is clear and the thigh at most 0.045 in the coat; between the readings the boot at most 0.044. Seven altered copies are refused |
| `cav08-plan-saddle-legs-03` | not launched | Refused at the dry run: this plan has no base-game profile on DATA. It ran as `cav07` below |
| `cav08-plan-bearboar-boar-savetimed-04` | **PASS** | The mounted Boar saved with a growth that is running out |
| `cav08-bearboar-cold-boar-savetimed-04` | **PASS** | It ran out after the load: rider on foot, once. (First try refused by the budget ledger: a sixth kind of run in one batch. Nothing was launched) |
| `cav08-bearboar-cold-boar-savetimed-04b` | **PASS** | It ran out on the way to another area: rider on foot beside a Medium Boar |
| `cav08-plan-bearboar-boar-save-04`, `cav08-bearboar-cold-boar-save-04b` | **PASS**, both | Saved, loaded in a fresh game, then into another area, mounted throughout. Seen after the load and after the change of area |
| `cav08-plan-bearboar-bear-grown-04`, `-boar-grown-04` | **PASS**, both | A Halfling mounts an animal that is already Large and rides off; the same seat as when it grew under them. Boot and calf 0 in the coat. Seen from both sides and the front |
| `cav08-plan-bearboar-bear-small-04`, `-boar-small-04` | **PASS**, both | A Halfling on foot, mounted, walking; the animal grows and shrinks under them; the rider enlarged is put on its feet once; a Gnome and a left-handed Halfling after it. Boot at most 0.017 in the Bear, 0 in the Boar |
| `cav07-plan-saddle-legs-03` | **PASS** | The leg repair on the Horse and Mammoth with the owner's mod list: all six riders 312 and 308 drawn points below the knee |
| `cav08-plan-bearboar-bear-rigs-04`, `-boar-rigs-04` | **PASS**, both | The other ten Small bodies on each animal: boot at most 0.006 in the Bear and 0 in the Boar, calf at most 0.035. Seen: both sides of all twenty |

**The blocked run.** During `cav07-plan-bearboar-bear-sizes-04` the PC changed from a remote desktop session to its own screen and the
game wrote the new window height (1200 to 1080). The settlement refused that change, as designed, and kept the lab lock. Mods and saves
were already back and equal. With the owner's approval the two stock recovery scripts put the settings back and released the lock; the
second needed an exception for this one run and this one value, kept in a local worktree and not part of this branch. A fresh reading
then found Mods, saves, preferences and the loader's settings equal to the state before the run.

### Runs after the review of `a03952a5`

| Run | Machine, commit, mods | Verdict | What it ran |
|---|---|---|---|
| 51808901861 `small-saddles` | OLD LAPTOP, `e01c6e74`, all its mods | **FAIL (plan)** | Nothing of the seat: my plan hired an Order of the Sword with a Riding Dog, which only the Order of the Paw offers. The game refused the choice before the first step |
| 51809915219 `small-saddles` | OLD LAPTOP, `14b6708d`, all its mods | **FAIL (plan)** | The Halfling on the Riding Dog, at rest and after a ride: measured, and accepted by the corrected reader. Then the plan retrained that Halfling from the Paw to the Sword with a Horse, and no Horse was in the world after 20 s. The Cavalier session traced it to a real fault of retraining at character level 1 (the rider's link to the new animal is cleared with the old one) and repaired it on its own branch. The next plan hires a second Halfling instead |
| 51812530731 `small-saddles` | OLD LAPTOP, `4214aa7b` (top of the stack), all its mods | **PASS**, 3 of 3 | A Halfling on the Riding Dog, on the Horse, and mounting an already enlarged Horse, each at rest and after a ride. On both Horses no drawn thigh, shin or boot lay in the animal; on the dog the boot reached 7 cm in during the ride |
| 51823563224 `small-saddles` | OLD LAPTOP, `ca1d0736` (top of the stack on 0.2.28), all its mods | **PASS**, 3 of 3 | The same again after main's release 0.2.28 was merged in |
| 51827819488 `bearboar-bear-bodies`, 51828541697 `bearboar-boar` | OLD LAPTOP, `ca1d0736`, Mounted Combat alone | **PASS**, both | Seven Medium bodies on the Bear; the ride on the Boar |
| 51829578226 `bearboar-cold-bear-save-04b` | OLD LAPTOP, `ca1d0736`, Mounted Combat alone | **PASS**, 2 of 2 steps | The Bear saved while ridden, loaded in a fresh game and carried to another area, with 0.2.28's area handling in the same build |

**Candidate on `530394cc`: 10 of 10**, 25 December, the last commit of this branch with code, tests or scripts; later ones change records only.
It had failed on `02515321` in one step: `chunk7\Test-Chunk7SixPairArchiveAdapter.ps1` compiles the real loading methods against stand-ins, and had
not compiled since the size rule after a load was added here. The mod was not at fault. The test now runs the real rule in seven new cases
(51 of 51), and they fail when the rule is switched off. Of 59 further test scripts that name a file this branch changed, 42 pass; the other 17 fail on main in
the same way (stale stand-ins, or evidence and arguments they need) and were left alone.

### Where the pictures are

Every file name starts with `sprint5-bareback-` and ends with `.png`; `*` stands for the views `side`, `other` (the far side), `front`,
`rear`, `close-side`, `close-other`, `close-front`, `play` that the run took. On DATA:

- L = `C:\Users\howar\AppData\Local\kmtest\results\<job>\images\movement-visuals\` (copies from OLD LAPTOP, a part of each set)
- D = `C:\Dev\KingmakerMountedCombatLab\runtime-evidence\<run>\movement-visuals\`

| Case | Bear | Boar |
|---|---|---|
| Rest, walk, eleven metres, turn, remount (dwarf) | L 51719006711: `bear-again-rider-*`; D `cav07-plan-bearboar-bear-04`: `far-live1` to `3`, `bear-again-rider-*` | L 51694055953: `boar-again-rider-*` |
| Fight in real time | D `cav08-plan-bearboar-bear-fight-04`: `bear-fought-rider-*`, `hit-pair-live1` to `3` | D `cav08-plan-bearboar-boar-fight-04`: `boar-fought-rider-*`, `hit-pair-live1` to `3` |
| Plate armour, the carried animal attacks | L 51689143379: `bear-fought-rider-*`, `hit-pair-live1` to `3` | L 51713049601: `boar-fought-rider-*` |
| Turn-based fight | L 51688277717: `bear-turn-fought-quick-rider-*`, `bear-turn-kept-quick-rider-*`, `hit-kept-live1` to `3` | L 51711770104: the same names with `boar` |
| Charge | L 51690621333: `bear-charged-rider-*`, `charge-live1` to `3` | L 51714240996: `boar-charged-rider-*`, `charge-live1` to `3`, `charge-reared` |
| Bow and spell | L 51691784953: `bear-shot-quick-rider-*`, `bear-cast-quick-rider-*` | L 51716572479: the same names with `boar` |
| Collapse, recovery, death | L 51692418693: `bear-collapsed-quick-rider-*`, `bear-recovered-quick-rider-*`, `bear-dead-quick-rider-*` | L 51702395782: `boar-ferocity-quick-rider-*`, `boar-recovered-quick-rider-*`, `boar-dead-quick-rider-*` |
| Seven Medium bodies | L 51693442136: `bear-<body>-quick-rider-*` | L 51717481809: `boar-<body>-quick-rider-*` |
| Save and load | L 51697124476: `bear-saved-rig-rider-*` before, `cold-*` after | L 51707438523: `boar-saved-rig-rider-*` before, `cold-first-rig-rider-*` after |
| Mixed party | L 51710210190: `bear-party-*` | L 51718382177: `boar-party-*` |
| Call of the Wild, largest size | D `cav07-plan-bearboar-bear-huge-03`: `bear-huge-*`; D `cav07-plan-bearboar-bear-huge-02`: `bear-huge-*` | D `cav07-plan-bearboar-boar-stacked-01`: `boar-stacked-*` |
| Small riders, already grown animal | D `cav08-plan-bearboar-bear-small-04`, `-bear-rigs-04`, `-bear-grown-04` | D the same with `boar` |
| Women's legs on Horse and Mammoth | L 51685005557: `legs-horse-*`, `legs-mammoth-*` (repaired); L 51683550438: the released fault | |

Some close pictures of the far side are cut open by the camera and show no leg; the wide `other` picture of the same moment does.


### Behaviour seen

- **Refusal.** Medium dwarf, Medium Bear or Boar: the Mount control is shown, disabled, with *"This Bear is Medium now.
  The mount must be at least one size category larger than its rider. It can carry this Medium rider once it is Large or
  larger."* No ownership or rig line beside it.
- **Growth enables.** With the game's own upgrade feature the animal became Large and the same control read *"Ready to
  mount."*; the ordinary mount order made the pair (`medium-humanoid-bear-v1`, `-boar-v1`).
- **Losing the size while riding.** The plan gave a 20-second Animal Growth last (the game keeps only the latest size
  change) and removed the upgrade. When the growth ended the pair ended once: the rider on foot, no attack, damage,
  prone or condition event, no cooldown spent, nothing remounted. The refusal came back; after new growth the control
  mounted again with a new pair.
- **A Small rider** rode the Medium animal, stayed seated at its own size while the animal grew to Large and returned
  (rider scale 1.000 throughout; the rules position was re-placed for the new scale), and was unseated once when an
  Enlarge Person made the rider Medium, with *"The mount must be at least one size category larger than its rider."*
  and no promise of growth.
- **Attacks (real time).** On foot, by an ordinary attack order, the Bear made its full attack with its own natural
  weapons (claw, claw, bite) and the Boar its gore. Mounted, one hostile click made the pair close about five metres
  and the dwarf strike with a longsword from the saddle; the pair stayed mounted and the rules position did not move
  (0.15 m from the Bear's root and 0.45 m from the Boar's in every sampled frame). The fixture stops that order after
  the rider's swing; the carried animal's own attack in one order is shown by the `arms` and `turns` plans.
- **Rigs.** One profile each, no ambiguity: the twelve Small rigs on each animal (one of them left-handed), male and
  female dwarves, two more dwarf builds, a left-handed dwarf, a male and a female human.

### Seat measurements (superseded)

*Superseded on 24 December: this table measures the centres of the bones. The drawn legs lay up to 12 cm deep while it read zero. The
measure that counts is the drawn rider against the drawn animal, in the run tables above. Kept as history.*

At every observation, and on every sixth frame of a mounted pair in between, the rider's hip, knee and foot joints and
the middle of each thigh and shin were tested against the animal's live skinned triangles in that frame.

| | Bear | Boar |
|---|---|---|
| Seat observations / sampled frames (moving) | 28 / 294 (62) | 31 / 459 (80) |
| Deepest joint or limb middle under the skin | 0 | 0 |
| Pose faults, foot clamps | 0, 0 | 0, 0 |
| Longest pose update | 0.11 ms | 0.06 ms |
| Largest back tilt | 15° | 24° |
| Declared seat point against the live coat | 0 to +0.014 | −0.022 to +0.049 |
| Mount sizes seated on | Medium and Large | Medium and Large |

The last row uses the highest live vertex within 0.08 along the spine, which reads a point on a sloping back as sunk;
the triangle test above is the one that counts. The Boar's spread comes from the slope pitch flexing its spine.

Rider legs measured live (thigh, shin, hip width, metres): dwarves 0.24–0.25, 0.24–0.27, 0.25–0.30; humans 0.40, 0.43–0.44,
0.21–0.24; Halflings 0.15–0.17, 0.17–0.18, 0.12–0.13; Gnomes 0.21–0.23, 0.24, 0.11–0.15. All are in
[BEAR-BOAR-SEATS.json](BEAR-BOAR-SEATS.json).

### Renders inspected (first fifteen runs)

*Superseded on fit: these renders show the outer side of the legs. The inner side is what sinks; see the runs above.*

I looked at the renders myself (`runtime-evidence\<run>\movement-visuals\sprint5-bareback-*.png`; sharp from
`boar-02` on, blurred by depth of field in the first three runs).

- **Bear.** Dwarf, human, Halfling and Gnome sit upright on the middle of the back, behind the shoulder tuft, thighs
  on the coat, knees bent, a boot on each flank. Nothing passes through the coat at rest or in the walking frames.
- **Boar.** The rider sits in the dip behind the mane crest, which is over the hindquarters: further back than on a
  horse. It is the one flat place; further forward the crest's spikes would pass through the rider. Legs and boots lie
  on the flank, clear of the coat. On an uphill slope the hips sit lower in the fur than on the Bear.
- **After an unseat on the Boar** the rider is put down at the animal's hindquarters and overlaps them slightly while it
  is still Large: the existing dismount placement works from the unit's root, and the Boar's model stands well behind
  its own. Cosmetic; not changed.
- **The rider's attack.** On both animals the dwarf swings a longsword from the same seat, legs unchanged, while the
  animal walks up to the target.
- **Not judged from renders:** a run, a charge, the animal's own attack while carrying, armour, cloaks.

## Open

Answered by the owner on 25 December, each in its own draft: a dwarf sits too low on the Horse and the Mammoth in the released mod (#137),
and the Steam check stopped at a rolled-over log on OLD LAPTOP (#135). This branch holds both ([DWARF-SEAT.md](DWARF-SEAT.md)).

Acceptance cases of the mission that no run has exercised in the game, and what stands for them until then:

- A queued Mount order whose pair loses its eligibility before it is carried out (unit tests of the rule only).
- A renamed pet (the profile is found by the unit's blueprint, never by its name; unit tests only).
- Both initiative orders of rider and animal, and the Bear's Rend. The turn-based plans took the order the game rolled.
- Rider or animal prone while mounted. The falls plans cover collapse and death, not a trip.
- A random encounter met on the world map with a mounted pair.
- Someone else's pet, and a large creature the mod does not support: both refused in unit tests, neither tried in the game.

Not seen in the game:

- A companion gained and grown by playing, and an existing campaign's companion.
- A growth that is already gone when a save is loaded, or that ends on the world map (unit tests only).
- A rider in a cloak; a seat with the hips turned far from the spine; an order given while another is running; doors and the world map
  with a mounted pair; a save taken in combat with a Bear or Boar pair (strict by the owner's decision, unit tests only).
- With Call of the Wild: fights, a charge, falls and a save on either animal (these ran on the base game).

Known and left as they are:

- The scabbard goes through the animal's flank, and mail skirts and flaps hang through it, as they do on the accepted Horse seat.
- Deepest moments of a leg in the coat: a boot 9.5 cm for a moment while the Bear closes in a fight (limit 10 in motion), a thigh
  8.7 cm at the end of the Boar's charge.
- In the first half second after mounting a Huge Bear a boot tip can lie up to 9 cm in the coat while the mounting movement ends.
- After an unseat the rider can stand overlapping the Boar's hindquarters while it is still Large: the placement works from the unit's
  root and the Boar's model stands well behind its own.
- An older build refuses a save that holds a mounted Bear or Boar pair (see [Saves](#saves)).

## Reviews and what they changed

Independent reviews were made by Claude reviewer agents (Codex was out of quota) and two by the owner's reviewer (the fourth, and one of `a03952a5` on 25 December).

1. **Of `a9d50cbf`, before any native run.** Fixed: the rules position was placed after the rider had been moved onto
   it, and was not re-placed when the measured legs changed; growth was promised where no seat follows; a rider left
   on foot by a load stood where the saddle had been; a size-expired pair was retired after the Small-rig wait had
   pinned it; the single-pair restore did not restore toolbar slots. Left open: the seat harness has no chained scale.
2. **Of the plan engine changes (`8fcd52be..0ea597d0`).** Fixed: live renders were not reported with their observation;
   a race comparison could never fail; the dwarf plan assumed size effects add up (the game keeps the latest only); a
   wait was shorter than the effect it waited for; the pet left the plan before its AI lease; a resized rider was
   promised growth; a Small rider on a Mammoth was promised growth. Kept on purpose: an exact comparison of the
   refusal text.
3. **Of the tuned seat (`0ea597d0..02c6e9fc`).** No blocking defect. Fixed: growth promised to a Small body whose own
   rig has no declared seat. Three points only the game settles (see Open).
4. **The owner's review of `1e98ebf8`: draft kept, sent back for evidence.** Answered so far: the growth promise is
   a tested pure rule (`MountedSizePolicy.GrowthWouldSeat`); the scale and environment tests are controlled; the record
   corrections; the reader change as its own commits (`c46c561f`, `e5d995bb`); the drawn-mesh measurement; a Horse
   control ride; plans for motion, the carried animal's attack, bow and spell, charge, turn-based fights and the
   Call of the Wild sizes. Owner decisions of 24 December: 180 more budget minutes; the Boar seat stays behind the
   crest; a combat save whose pair fails the size rule stays strict.
5. **Of the review-round changes (`c46c561f`, `fd3b99da` and the work in `92d6404b`), before they ran.** Fixed: a
   missing namespace import (compile error); two reader mistakes that would have failed every new run under strict
   mode; a self-check that could not fail; the control ride left the walk too short; a ride that began behind the
   measured lane. The reader rule was tightened as the reviewer proposed (`e5d995bb`): several act records are admitted
   only when the step itself orders a full attack and every swing is the step's actor's, in the step, on its target.

6. **Of the save and reload route (`fe01810d..`, then `78dd7239`), before it ran; a safety review.** No way found for the write to leave
   the run's own folder, touch a protected save or happen twice. Fixed: a load that had lost the pair passed as an ended growth, and a pair
   restored under a new id passed (both outcomes must now begin with the saved pair, its id and its sizes); the engine ties the save
   step to the plan's name as well as to the run id; an abort is recorded once.
7. **Of the area change and the seat tuning (`4f173adc..6a6e7a8b`), before they ran.** One blocker, fixed in `5501f133`: the game uploads its
   merged body without readable bone weights, so every seated check would have failed; the drawn body now comes from its source parts.
   Also fixed: a slope allowance wider than its reason, and a remount after the arrival that was not counted.
8. **Of the anchor scale and the sole (`e6678a09`).** No blocker. Fixed in `bb5b19f7`: Medium women's right leg was drawn inside the animal
   and the reader could not see it (both legs are now counted); no test guarded the anchor scale of an already enlarged animal. Left as
   they are: a Medium rider on an already enlarged Horse or Mammoth keeps the released anchor.

**What the review of `1e98ebf8` asked for, and where it stands (25 December).**

| Asked | Answer |
|---|---|
| The fit in motion, armour, ranged, spell, charge, the carried animal's own attack, the drawn mesh | Done for both animals; tables and pictures above. A cloak was not tried |
| Load in a fresh game and travel with a mounted pair; growth running out after a load and on the way | Done for both animals |
| The four size-expiry branches | One seen in the game, on both animals: the growth is gone on arrival in another area. A growth gone at the moment of loading, world-map travel and the strict combat case have unit tests only. (A growth that ends some time after a load was also seen; that is the ordinary rule in play) |
| One frozen binary | Yes on DATA. OLD LAPTOP compiles the same source itself, to other bytes |
| Call of the Wild | Both animals: all their sizes and a ride at the largest one; the Bear also the whole ordinary ride |
| The plan suite on the reader change | `Test-CavalierPlan.ps1` on `52e45a57` (the final readers and plans): 1127/0; its log is `analysis-cache/bear-boar-20261224/Test-CavalierPlan-074116.log` in the lab folder |
| Paths of the renders, package and hash | Under [State](#state) and [the pictures](#where-the-pictures-are) |
| The Boar's overlap on dismount; an order given while another is running | Unchanged and not tried; see [Open](#open) |

**Ninth review** (a Claude reviewer, of `e6678a09..25609862`): nothing that blocks a freeze. Corrected from it: false
statements in the seat record and in `CURRENT.md`; the reader bounded only how deep a leg lies, so a rider with its legs
straight out would have passed (the feet must now hang below the hips by 6 % of the leg); missing bones are rebuilt with
parents first, because Medium riders in armour and cloaks now use that repair. Known and accepted: a fat male dwarf on a
Huge Bear is close to full reach, and a strong sideways roll of the back could clamp the foot there.

**Tenth review** (a Claude reviewer, of `b3e8bc73` and `af546665`, the leg repair for every rider): no blocking defect. Corrected in
`aef33201`: the `saddle-legs` plan did not ask that the Horse's seat had settled, and statements in this document contradicted the change.

**Review of `a03952a5`** (the owner's reviewer, 25 December): the code holds up; draft until these are done and the owner has played it.

| Asked | Answer |
|---|---|
| The Small seat record no longer matched the hash its seats declare | The edited line is back to the released one. Fast now hashes both seat records against their constants (`scripts/Validate-Source.ps1`); an altered record fails it |
| A Small rider on the released mounts since the anchor-scale rule | Plan `small-saddles`: a Halfling on the Riding Dog, on the Horse, and mounting a Horse that had already grown. Its runs are in [the table below](#runs-after-the-review-of-a03952a5) |
| Cases not exercised, the superseded table, reviews 6 to 8, what each machine shows | Corrected in this document |
| Candidate on the final head | 10 of 10 on `530394cc`, in [the same section](#runs-after-the-review-of-a03952a5) |

## Process

- Ten independent reviews by Claude reviewer agents and the owner's reviewer (Codex was out of quota), and the owner's reviewer again on
  `a03952a5`; see [Reviews](#reviews-and-what-they-changed).
- Workflow budget `bear-boar-20261224`, at first 90 minutes, about 80 spent by then. Three native batches: the first held five plans; the
  second (Boar rigs, both fights, both body sweeps) was declared when the first was full; the third held the fight
  plans' third attempts, a changed experiment after two differently diagnosed failures each.
- Not metered: before I adopted the budget wrapper early in the mission I ran several local builds, the unit test
  runner and three harness scripts directly; and on 24 December at 16:02Z one compile and the unit test runner
  (about four minutes), in a window the lane's other session offered while my ledger could not be written.
- The owner raised the allowance to 270 minutes on 24 December (recorded in the ledger).
- The lane was shared with the Cavalier session by agreed slots; nothing of theirs was touched.

## Owner playtest

1. Mount an armored dwarf on the Large Bear. Watch both legs through a turn, a run, a charge and a full attack. Save
   while seated, restart, compare the seat, then dismount and walk.
2. In the Boar save, try to mount a Medium Boar with its dwarf owner and read the message. Try again after that Boar is
   Large. Watch the boots and balance through a gore attack. Let a temporary growth run out while riding.
3. Ride a Small character through a legal growth. The rider must not grow with the mount. Repeat with another pair
   nearby and check that it keeps its own seat and turn.
