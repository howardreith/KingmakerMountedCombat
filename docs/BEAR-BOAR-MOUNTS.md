# Riding the stock Bear and Boar

**Draft [#130](https://github.com/howardreith/KingmakerMountedCombat/pull/130), branch `codex/mounted-combat-bear-boar`. Not merged, not released, not installed.**
Mission: `Kingmaker-Mounted-Combat-Bear-and-Boar-Mission.md` (Bear first, then Boar). Seat numbers and their sources:
[BEAR-BOAR-SEATS.json](BEAR-BOAR-SEATS.json).

## State

| | Bear | Boar |
|---|---|---|
| Implementation | Offline tests pass | Offline tests pass |
| In-game behaviour | See [In the game](#in-the-game) | See [In the game](#in-the-game) |
| Visual fit | See [In the game](#in-the-game) | See [In the game](#in-the-game) |

A build, a policy test or one still image does not certify a seat in motion. Anything not listed under
[In the game](#in-the-game) has not been observed there.

## What the player gets

- A character whose own active animal companion is the stock **Bear** or **Boar** gets the ordinary **Mount / Dismount**
  control, as for the Horse, Riding Dog and Mammoth. No new companion, class choice, feat or setting is involved, and
  companions in existing campaigns qualify as they are. A renamed companion is the same companion.
- **The size rule.** The mount must currently be at least one size category larger than its rider. A Medium rider
  (a dwarf, a human) needs a Large Bear or Boar; a Halfling or Gnome can ride a Medium one. Only the two creatures'
  current size categories decide: not the class level, not which mods are installed, not how large the model is drawn.
  A temporary size effect counts while it lasts.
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
  therefore Large at most by these means, and Mounted Combat only ever reads the result.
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
   lies on the coat plus the boot's thickness, on the hip's own side, at nine tenths of the leg's length; the knee bends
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

The Boar's model stands behind its own root (the root is under the neck). Its visible seat is 0.74 behind the root, but
the rider's position for the rules is kept 0.30 behind it: mounted reach admits a rider at most 0.75 m beyond the pair's
own radius (`MountedCombatSpatialPolicy`), and a test holds that bound two size categories up.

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
  a Small rig gets its merge repair and a Medium one does not; dismount returns the pelvis to its animation pose.
  The double has no chained scale, so scale applied twice would only show in the game.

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

`cav08-…` run ids use the base game with Mounted Combat alone (the companions' own sizes); `cav07-…` ids use the full
mod profile, for the Call of the Wild comparison.

## In the game

Nothing yet. This section lists each run with its verdict, machine and restoration.

## Open

- The rendered fit of every rig on both animals, at rest and in motion.
- Mounted and unmounted attacks of both animals in both combat modes, Ferocity, prone and death while ridden.
- Mixed parties, doors, travel, a combat save and reload with a Bear or Boar pair.
- Natural growth by a played level-up, and an existing campaign's companion.
- Whether a Medium female rider needs the Small rigs' merge repair on these wide seats.
- Call of the Wild's sizes for these companions, observed in the game.

## Owner playtest

1. Mount an armored dwarf on the Large Bear. Watch both legs through a turn, a run, a charge and a full attack. Save
   while seated, restart, compare the seat, then dismount and walk.
2. In the Boar save, try to mount a Medium Boar with its dwarf owner and read the message. Try again after that Boar is
   Large. Watch the boots and balance through a gore attack. Let a temporary growth run out while riding.
3. Ride a Small character through a legal growth. The rider must not grow with the mount. Repeat with another pair
   nearby and check that it keeps its own seat and turn.
