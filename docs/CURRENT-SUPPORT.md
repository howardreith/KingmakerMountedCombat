# Current support, removal and rollback

The current support contract for Mr. Bard's Kingmaker Mounted Combat (KMC). Written by Sprint 8 of the Known Issues
Remediation Epic on 2026-11-19. It replaces reading the [0.2.0 notes](RELEASE-NOTES-0.2.0.md) and the Chunk 7 guides
([support](CHUNK7-SUPPORT-CONFIG.md), [rollback and removal](CHUNK7-MIGRATION-ROLLBACK-REMOVAL.md)) for current
status. Those documents stay as historical records.

Every statement below comes from current source, an accepted handoff or a release note, and links to it. Issue
dispositions are in the [current issue ledger](CURRENT-KNOWN-ISSUES.md). The epic's final accounting is the
[epic closeout](KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md).

## Telling builds apart

For [0.3.10](RELEASE-NOTES-0.3.10.md), check the GitHub release for the package identity
(ZIP and DLL SHA-256, MVID and commit). Every release from 0.2.0 to 0.3.10 has assembly version 0.1.0.0, and a
development build can carry the label of a release it is not. Tell builds apart by the DLL's SHA-256, never by the
version label. The table below is kept from the Known Issues Remediation Epic, when 0.2.12 was current.

| | Release `v0.2.12` | Earlier releases (`v0.2.11` and before) |
|---|---|---|
| What | Released 2026-11-19 by owner order, from the Known Issues Remediation Epic (PRs #45 to #53, merged into main as `446985b7`). Its package identity (zip and DLL SHA-256, MVID, release-source commit, tagged merge) is on its GitHub release. [Notes](RELEASE-NOTES-0.2.12.md). | `v0.2.11`: tag at historical release merge `7a5cd2c3` on 2026-11-15, built from release-source commit `86ad9cc1`; the mounted-attack-stall repair was merged earlier at `22945394`. [Notes](RELEASE-NOTES-0.2.11.md). |
| Version label | 0.2.12; assembly version 0.1.0.0 | 0.2.0–0.2.11; assembly version 0.1.0.0. Development builds of main between `v0.2.11` and `v0.2.12` **also said 0.2.11** but are different binaries from the `v0.2.11` package. |
| Native gameplay evidence | Not run in the game before release ([0.2.11 notes](RELEASE-NOTES-0.2.11.md)) | Not run for any known-issues sprint |

Wherever this document says **since 0.2.12**, the behaviour is new in 0.2.12 (from the Known Issues Remediation
Epic) and is not in 0.2.11 or earlier. Tell the
two apart by the DLL's SHA-256 (the release package identity is on the GitHub release), never by the version label.

## Supported play

### Game, loader and dependencies

- **Game:** Pathfinder: Kingmaker, engine build **2.1.7b** only. `Info.json` declares `GameVersion` 2.1.7.
- **Loader floor (since 0.2.16):** `Info.json` and the removal observer declare **UMM 0.31.1** (0.2.15 and earlier
  declared 0.28.2, a floor that was never assessed because no genuine 0.28.2 binary was available). Builds use exact
  pinned UMM 0.31.1/Harmony12 references, and the bound-member (static API) audit is done
  ([record](UMM-0311-BASELINE.md)). The 0.2.16 release was started in the game on the installed UMM 0.33.0 (startup
  smoke) and the owner playtested its game code there ([notes](RELEASE-NOTES-0.2.16.md#testing)); it was not run on
  0.31.1 itself. Earlier API compatibility passed offline on genuine 0.33.0 and 0.33.2
  binaries; 0.33.0 and 0.33.2 identities are reviewed profiles ([ledger, T03](CURRENT-KNOWN-ISSUES.md#t03--loader-matrix-on-the-development-machine-2026-11-15),
  `planning/UMM-LOADER-PROFILES.json`). Historical native qualification ran on UMM 0.33.2 and keeps that identity.
  No loader was run natively by the known-issues sprints.
- **Current native test target:** the reviewed installed **UMM 0.33.0** identity in
  `planning/ENVIRONMENT-FINGERPRINT.json`. Exact runtime version/hash/MVID checks remain independent of the 0.31.1 build
  floor. A working newer installation need not downgrade. Historical loader records and native receipts remain bound to
  [their original environments](CHUNK7-NATIVE-LOADER-IDENTITY.md#2026-10-17-owner-reinstall-of-umm-03320) and readers;
  changing the current target does not turn an earlier FAIL into PASS. See the
  [2026-11-23 decision and validation limits](CHUNK7-NATIVE-LOADER-IDENTITY.md#2026-11-23-owner-selected-0311-build-baseline-and-exact-runtime-target).
- **Dependencies:** none. `Info.json` `Requirements` is empty. The historical native lab ran with its fixture's own
  Call of the Wild and Craft Magic Items; neither a KMC-only game nor a full personal mod stack was verified end to end
  ([0.2.0 notes](RELEASE-NOTES-0.2.0.md#supported)).
- **Tabletop Rules Expansion (X01):** with Tabletop Rules Expansion (mod id `KingmakerGunslinger`) installed —
  reproduced with 0.0.191 and 0.0.140 — `v0.2.12` fails to load (`Not loaded`), and a campaign that uses Mounted
  Combat content then fails to load while it is absent. 0.2.11 does not have this conflict. **Fixed in 0.2.13**:
  verified offline with both versions' released binaries; startup checked in the game beside 0.0.140 only; 0.0.191
  natively, the reported save and gameplay are not verified
  ([notes](RELEASE-NOTES-0.2.13.md), [handoff](GUNSLINGER-CLICK-COMPAT-REPAIR-HANDOFF.md),
  [ledger](CURRENT-KNOWN-ISSUES.md#after-release-0212)).

### Riders, mounts and pairs

- **Mounts:** the rider's own animal companion: the KMC Horse or Riding Dog (from a Ranger's companion choice or a
  Paladin's Divine Bond), a supported stock Mammoth and, **since [0.2.30](RELEASE-NOTES-0.2.30.md)**, the stock Bear and Boar
  ([details](BEAR-BOAR-MOUNTS.md)); **since [0.3.4](RELEASE-NOTES-0.3.4.md)** also the stock Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard and Ekundayo's own wolf
  ([state of each animal, sizes and open points](COMPANION-MOUNTS.md)). The Giant Centipede is no mount.
- **Rider bodies.** Native Medium characters have seats on the Horse and Mammoth. Halflings and Gnomes have seats on the Horse and Riding Dog
  ([0.2.0 notes](RELEASE-NOTES-0.2.0.md#supported)). All three groups have seats on the Bear, Boar and six animals added in 0.3.4.
- **Current sizes (since [0.3.9](RELEASE-NOTES-0.3.9.md)).** A size spell preserves the rider's original seat. The companion must be at least one size
  category larger than the rider now. An enlarged Large rider can mount a Huge Horse. If Enlarge Person ends first the rider stays mounted.
  If Animal Growth ends first and leaves both Large, the rider dismounts without harm or action cost. When an exploration save loads
  with that gap already gone, the rider stays on foot and other valid pairs can still restore. Combat saves require all pairs to restore
  together. So do exploration saves if the gap closes while the game is waiting for a Small rider's model to load.
  Both bodies must still be supported, the rider must own the companion and neither can be polymorphed.
- **Saddles (since 0.2.30, drawing only).** A Bear or Boar wears one when its current size exceeds its owner's **natural** size. An enlarged
  owner may still see a saddle when both are Large. A reduced owner can ride a larger companion bareback ([details](MOUNT-SADDLES.md)).
  The Riding Dog wears the same saddle. The Mammoth has none.
- **Seats of dwarves and left-handed riders** on the Horse and the Mammoth are corrected since 0.2.30 ([dwarves](DWARF-SEAT.md),
  [left-handed riders](LEFT-HANDED-RIDERS.md), with the measurements that stayed over their limits).
- **Evidence for 0.2.30:** the owner accepted the look of riders and saddles in alpha 2. Test plans ran the same mod code on a second PC with Mounted Combat
  alone. With saddles, turn-based fights, area changes, Call of the Wild and lower texture quality were not run.
- **Cavalier (since [0.3.0](RELEASE-NOTES-0.3.0.md)):** the class with its six orders and the Gendarme archetype. A new one's mount is the KMC Horse, or the Riding Dog in
  the Order of the Paw (halflings only). A character who already has a companion keeps it if Cavalier levels can advance it; any other companion
  bars the first level. A kept companion can be ridden if it is one of the supported mounts above and larger than its rider; otherwise it still advances.
  When another mod changes what the class needs, it is not offered or some abilities stop; see the mod's log. The [differences from the printed
  rules](RELEASE-NOTES-0.3.0.md#new-class-the-cavalier) are intended. The owner played it in alpha 5; test plans ran in the game on several builds.
  - **Since [0.3.7](RELEASE-NOTES-0.3.7.md):** a new Cavalier of any order chooses one of eleven animals: Horse, Riding Dog, Bear, Boar, Mammoth, Dog, Wolf,
    Elk, Smilodon, Leopard or Monitor Lizard. The Paw also continues any companion that can advance, and its abilities work with whatever animal of
    his own the cavalier rides ([list, sizes and limits](CAVALIER-MOUNT-INVENTORY.md)). A save made with one of the nine new choices does not work in 0.3.6 or earlier.
- **Pairs:**

  | | Source | Native evidence |
  |---|---|---|
  | Capacity | Six pairs. Admission, the archive format and the ownership registry all declare six (`GameMountedRelationshipService.NativePairCapacity`, `MountedRetainedIntentRecord.MaximumPairs`); main's charge probe asserts it ([T01](CURRENT-KNOWN-ISSUES.md#t01--what-the-probe-now-establishes)). | — |
  | Combat | The same single admission limit of six; no separate combat limit was found in source | **Two pairs** qualified natively (historical Chunk 7) |
  | Exploration, Manual save and reload | Six | **Six pairs** qualified natively (historical Chunk 7) |
  | Six-pair combat | Admitted by source | **Not qualified.** Excluded by the owner's scope decision and by this epic |

### Exploration

- One-click doors, chests, carried touch spells, looting corpses and camping while mounted; the Horse runs with the
  party ([0.2.0](RELEASE-NOTES-0.2.0.md), [0.2.3](RELEASE-NOTES-0.2.3.md), [0.2.7](RELEASE-NOTES-0.2.7.md)).
- Area entrances: the mount receives the party's entrance order and carries its rider ([0.2.5](RELEASE-NOTES-0.2.5.md)).
- Same-area doors (for example Ratnook Hill): the rider steps down and remounts on the other side, with no action
  cost ([0.2.4](RELEASE-NOTES-0.2.4.md)).
- **Since [0.2.29](RELEASE-NOTES-0.2.29.md) (offline-tested, not played):** a scene that moves the whole party, as after the First World's fog,
  keeps the pair mounted ([details](FIRST-WORLD-MECHANICS-RELOAD.md)). In 0.2.28 it comes apart for a moment. A reload of the area
  during a fight still dismounts for good.
- World map: pairs travel across it and remount on arrival in the next area ([0.2.3](RELEASE-NOTES-0.2.3.md)).
  Capital and similar areas dismount companion pairs on arrival.
- **Since 0.2.14 (offline-tested, not played):**
  - The Mount / Dismount shortcut keeps the slot you chose through the capital, the reserve roster, saving and loading,
    and temporary companion unavailability. Your moves and removals are kept, and other abilities are never overwritten
    (X02).
  - In the capital, each companion's own animal companion is listed in the Inventory, Character and Spellbook screens
    (X03).
- **Since 0.2.12:** entrance and exit orders, the gamepad follower pass and group pace use the horse as the mover
  (M01–M03); a gamepad stick drives a mounted pair's mount (M05); extra destination markers from the entrance carry,
  scene regroup, door approach and cannot-attack click approach are removed (M04); a mounted party crosses the
  Candlemere Tower wade-through (C04).
- **Since [0.3.6](RELEASE-NOTES-0.3.6.md) (offline-tested; only a loot bag was used in the game):** doors, chests, corpses, traps, skill checks, people, buttons and abilities go through one service, in real time and in turns. The game's own
  order decides everything that is a rule, and a newer order, Stop, Hold or the stick calls the older one off ([design and limits](MOUNTED-INTERACTIONS.md)).
- **Not played in the game:** mounted trap disarming (WORLD-02, [deferred](FINALIZATION-DEFERRED-ITEMS.md)); turn-based doors.

### Turn-based combat

- **Paired activation (F3):** the mount owns the pair's movement. With the rider selected, the action panel's
  five-foot, Move, Standard and full-round slots show the mount's actions. A ranged rider can full-attack while the
  mount still moves legally in the same turn. **A melee rider's full attack**, since
  [0.2.27](RELEASE-NOTES-0.2.27.md) (offline-tested, not played), follows the [tabletop rule](MOUNTED-RIDER-FULL-ATTACK.md): full by
  default unless the mount has moved farther than a five-foot step. A short approach is a step, so the mount keeps its own full attack.
- **Initiative:** The paired authority supports rider and mount actors that entered combat at the same or different native
  initiative positions. While mounted, the mount's independent turn candidate is suppressed and the pair acts
  through one shared activation; carried movement on a separate mount slot does not occur. A pair formed during an
  encounter forms only on the rider's turn ([Sprint 5 R01](KNOWN-ISSUES-SPRINT5-HANDOFF.md#r01--why-the-separate-initiative-case-has-no-reachable-instance)).
  The game owns every action budget, preparation, initiative and turn ([0.2.0](RELEASE-NOTES-0.2.0.md)).
- **Attacks:** ordinary clicks, native attacks and Haste, retargeting on a kill, Stop and Hold. A turn-based attack
  order the game ends before it starts is dropped once with a message and is not retried; an actor that cannot act is
  refused up front, and only that actor is judged ([0.2.11](RELEASE-NOTES-0.2.11.md)).
- **Since [0.2.24](RELEASE-NOTES-0.2.24.md)** the rider's selected melee attack survives a rejected path preview
  long enough to check for a legal strike or approach. The rider and mount still need the actions required for the order.
- **Mounted Charge, mount's attack:** since [0.3.3](RELEASE-NOTES-0.3.3.md) the mount's attack in a charge has the same 5 cm beyond its reach as the rider's. Seen in the game on the Bear in real time;
  not with a Boar, and not in turns. Its other attacks keep the game's own reach.
- **A scene that ends a turn-based fight whose enemies attack again at once:** since [0.3.5](RELEASE-NOTES-0.3.5.md) the pair shares its turn in the new fight and the rider can attack from the saddle. Not if a Mounted Charge is still being
  finished at that moment; then the rider must dismount to attack in that fight ([rule and limits](ENCOUNTER-RESTART.md)).
- **Set down under a roof:** since [0.3.4](RELEASE-NOTES-0.3.4.md) a rider comes down on the ground beside the mount and not on the roof, where two checks agree on that ground; otherwise the game's own place stands ([rule and limits](ROOF-DISMOUNT.md)).
- **The rider's place for the rules on the Horse and the Riding Dog** is one declared place since [0.3.4](RELEASE-NOTES-0.3.4.md), after every mounting ([cause and checks](HORSE-RULES-POINT.md)). On a Horse or Mammoth that grows, riders keep
  their own size, seat and distance from the animal's point ([growing mounts](GROWING-MOUNTS.md)).
- **Medium riders on the Mammoth** sit at one declared place since [0.3.3](RELEASE-NOTES-0.3.3.md), whatever the animal's back does while they mount. The game measures their line of sight, and which enemies they threaten, from there; an ordered melee attack is measured from the mount.
- **Companions that other mods add to the Ranger's list are kept since [0.3.2](RELEASE-NOTES-0.3.2.md).** Before, one such addition (Sir Maximus of Evocation Plus) removed the Horse, the Riding Dog
  and the Cavalier. The added companion is not a mount. Checked offline, not in the game with Evocation Plus ([rule and limits](RANGER-LIST-OTHER-MODS.md)).
- **Riding in turns works again since [0.3.1](RELEASE-NOTES-0.3.1.md).** 0.3.0, 0.2.30 and probably earlier versions could refuse it: "The mount has no movement
  available in this paired activation." Seen with Mounted Combat alone and with Tabletop Expansion, not with Bag of Tricks installed.
- **Mounted Charge:** always available while the mod is enabled (no switch since [0.2.2](RELEASE-NOTES-0.2.2.md)). The
  rider charges; the mount pays its travel along a clear straight line; the game's Charge requirements apply.
- **[Mounted Pounce](CHARGE-INTERACTIONS-SURPRISE.md#mounted-pounce) (since [0.3.10](RELEASE-NOTES-0.3.10.md)).** A mount with
  Pounce automatically uses its full attack against the charged target. The rider needs Pounce separately to do the same. Played with the grown Smilodon on turns
  and in real time, and with the Leopard in real time. [Some special cases](CHARGE-INTERACTIONS-SURPRISE.md#not-seen-in-the-game) are checked offline only.
- **Since [0.2.26](RELEASE-NOTES-0.2.26.md) (offline-tested, not played):** the mount normally makes one natural attack with its own
  Standard action, if it can reach. Up to 0.2.30 it does so after the rider's charge attack and has no charge bonus. Since
  [0.3.0](RELEASE-NOTES-0.3.0.md) (played inside the Cavalier alpha 5, and in guarded runs on two machines) it strikes together with the rider, or after the charge when it
  cannot at that moment; it gets the charge's +2 and the mount takes its -2 to Armor Class. Mounted Charge also works on a
  turn-based surprise turn. **Since [0.2.27](RELEASE-NOTES-0.2.27.md) (offline-tested, not played)** it can also
  [open a turn-based fight](CHARGE-INTERACTIONS-SURPRISE.md) from exploration, with the rider alone selected.
- **Rider falls:** a ridden mount that dies, collapses or falls prone throws its rider once (Mobility DC 15; failure
  1d6 and prone) ([0.2.0](RELEASE-NOTES-0.2.0.md)).
- **Since 0.2.12:** a same-target click after a finished attack is a fresh request with its own answer (A01); terminal
  messages describe the actual end, so a Stop beside a dazed rider is no longer "cannot act" (A02).

### Real-time combat

- **Since [0.2.24](RELEASE-NOTES-0.2.24.md)** the horse holds its heading when turning would carry a rider
  inside Proper Flanking 2's minimum reach during an ordinary melee attack. The rider can still aim.
  An opening Mounted Charge already accepted before combat can start after initiative, including on unpause.
- A rider's attack order that the rider cannot carry out **waits natively** until the rider can act; the mount does not
  attack in the rider's place for that order. Native interrupts the attacks of a `CanNotAttack` actor. This is intended
  and unchanged ([0.2.11](RELEASE-NOTES-0.2.11.md), [Sprint 6 A04](KNOWN-ISSUES-SPRINT6-HANDOFF.md#a04--automatic-proposal-churn-established-corrected)).
- **Since 0.2.12:** with AI on, the party brain's automatic attack proposals for a rider that cannot attack are refused
  instead of being admitted and interrupted every 0.3–0.4 s (A04); only a genuine approach failure marks an automatic
  target unreachable (A05).
- Since 0.2.23, [shooting from the saddle](#shooting-from-the-saddle-and-mounted-archery) uses the last six
  seconds of combat to measure normal movement. The real-time penalty is absent from release 0.2.22.

### Saving and loading

- **Since [0.2.26](RELEASE-NOTES-0.2.26.md) (offline-tested, not played)** the mount carries the rider to every object, corpse and
  conversation that needs an approach, whatever it does on completion. An order that nobody can carry is cancelled with a message.
- **Since 0.2.23** a mounted rider can approach a merchant or the throne-room table with one click.
  Kingdom management and settlement visits keep eligible pairs ready to remount after Exit.
  Saving and reloading in management preserves a moved or deliberately removed Mount / Dismount shortcut.
  If you downgrade to 0.2.22 while in management, the pair may load dismounted. Keep a pre-upgrade save.

- Manual, Quick and Auto saves work while mounted ([0.2.0](RELEASE-NOTES-0.2.0.md)). Loading during mounted combat from
  a running game works; a load is refused, with a message, while a save is being written or queued or while a pair is
  finishing a charge ([0.2.5](RELEASE-NOTES-0.2.5.md)).
- A pair waiting to remount (during an event, camp or world-map travel) is saved in the `kmc-retained-intent` member
  and restored after loading ([0.2.3](RELEASE-NOTES-0.2.3.md)).
- **Since 0.2.12:** after an area arrival whose views are not yet active (a world-map arrival), the pair waits unattached
  and remounts once ordinary play has settled, instead of being dismounted (S02). Its arrival placement survives a save
  and load through retained-intent version 2 (see [Rollback](#rollback-and-downgrade)).
- **Unresolved:** a saving failure reported after the Ratnook door in 0.2.4 has no established cause (S01). Diagnostics
  were added on main; no save behaviour changed.
- **Since 0.2.15 (offline-tested, not played):** a held save names what it waits for and why it stopped (a menu, dialog,
  cutscene, loading screen, replaced world or the 30-second limit), and the log records each held save
  (`Mounted save wait`). Opening a menu while a save waits ends that attempt; the previous complete save is unchanged.
  New actions, doors included, are held only while a save waits. **Unresolved:** the post-combat save and door lock (X05)
  has no confirmed cause.
- **Since [0.2.25](RELEASE-NOTES-0.2.25.md) (offline-tested, not played):** an attack left behind by a unit that was killed for
  good no longer holds a save, and a battle that begins while an exploration save waits cancels that save and is not held.
  This corrects the most likely cause of X05, which stays open until it is confirmed in the game
  ([handoff](X05-HUNTING-GROUNDS-SAVE-REPAIR.md)). Versions through 0.2.24 still have the defect.

### Settings and diagnostics

- No options page ([0.2.2](RELEASE-NOTES-0.2.2.md)). The mod's UMM entry (Ctrl+F10) shows UMM's own controls and,
  since 0.2.16, one maintenance section, **Horse Trip repair**: it lists each party Horse made before 0.2.16 that still
  carries the stock "Tripping Bite" fact and removes exactly that fact from the Horse the player chooses, after
  confirmation ([0.2.16 notes](RELEASE-NOTES-0.2.16.md)). The Mounted Combat reaction has its own in-game toggle.
- The other configuration values are fixed for the supported preset (`DiagnosticSettings`: paired activation, Mounted
  Charge and transport movement on; the legacy unified turn, the paired command scheduler and the diagnostic overlay
  off).
- **Ordinary play versus automation:** the binary contains the repository's diagnostic scenario code. It runs only
  when the game is started with the guarded runtime request argument (`RuntimeAutomationHost`). Native qualification
  evidence came through those paths; they are not a player feature, and their command-line options are not settings.

## Retained adaptations and intentional limits

### Cutscenes, dialogues and scene staging

Final accepted behaviour ([0.2.8 notes](RELEASE-NOTES-0.2.8.md), [Sprint 4](KNOWN-ISSUES-SPRINT4-HANDOFF.md)):

- Dialogue, camera moves and input locks keep riders seated. Mount, Dismount and attack orders wait until normal play
  resumes. A hostile dialogue into combat enters the fight mounted.
- Only a scene that actually moves, hides, teleports or animates the rider temporarily dismounts that one pair; the
  scene's placement stands and the pair remounts afterwards without a Mount action.
- **Since 0.2.12 (C02):** a scene's rider-only placement of 3 m or less is honoured when it is attributable to the exact
  scene operation. Before, it could leave the rider on the horse (a limit listed in the 0.2.8 notes). An action run by
  another handler inside a cutscene's open scope counts as the cutscene's.
- **Safe limits kept (C03):** a pair still staged when combat starts fights unmounted and remounts after combat, with
  one notice per custody and encounter (the notice is since 0.2.12). Restore needs the rider within 2 m of the mount;
  regrouping walks the mount at most twice, 20 s of game time each, up to 30 m, in the same navigation area, out of
  combat only; a scene that keeps control for 60 s of settled play drops the pair with one message. Nothing teleports
  across a navigation boundary.
- **Unsupported (C01):** a scripted movement command on a seated rider **during combat** waits for the scene's own
  timeout; the rider then returns to the saddle once. The staging lifecycle cannot take an actively participating pair
  out of combat while preserving restoration intent ([blocker](KNOWN-ISSUES-SPRINT4-HANDOFF.md#c01--scripted-rider-movement-during-combat)).
- **Unsupported (designer `RunCommand`):** a designer action that moves a seated rider outside any scene cannot complete
  while mounted. It is in the same class as C01 and is unexercised ([Sprint 3 closeout](KNOWN-ISSUES-SPRINT3-CLOSEOUT.md)).

### Shooting from the saddle and Mounted Archery

[Turn-based combat](KNOWN-ISSUES-SPRINT5-HANDOFF.md#the-final-ranged-movement-rule-r02) has used this rule since
0.2.10. [Real-time combat](../src/KingmakerMountedCombat/Integration/MountedRangedMovementService.cs) uses it from
0.2.23. Both were seen in the game on 25 December 2026, on the repaired code with Proper Flanking 2: one shot each with the -4. Not seen in the game: the -2
with Mounted Archery, a full attack with several shots, and other ranged weapons.

- **Scope** covers the active rider of a mounted pair. Riders without either feat take the full penalty.
- **Attacks:** ranged weapon attacks with a ranged, non-natural weapon the rider wields: bows, crossbows, slings,
  thrown weapons and firearms, including Gunslinger firearms and Dead Shot, with no Gunslinger dependency. Excluded:
  spell rays, touch spells, kinetic blasts, bombs, melee, natural attacks and the mount's own attacks.
- **Turn-based combat** counts normal movement in the pair's current shared activation. The calculation subtracts
  forced movement and five-foot steps from the mount's total movement time.
- **Real-time combat** counts the time the mount actually moved in the past six seconds of combat. Short trips add
  up. Stopping to shoot keeps recent movement in the count. Pausing freezes the clock. Unpaused cutscenes
  let old movement expire. A background scene's scripted movement adds nothing and its scripted shots take
  no penalty. Other pairs can still move and shoot normally. The rider or mount leaving combat individually
  keeps the count. Ending party combat, switching modes, disabling the mod or remounting starts a fresh window.
- **Saving during real-time combat** preserves recent movement for each mounted pair in a separate optional
  `kmc-ranged-travel` entry. Loading time does not count. Once combat resumes, the six-second window advances
  even if a scene delays reattaching the rider. The main mounted save stays at schema 4. Older saves and saves
  with a missing, invalid or mismatched entry start with no recent movement. Older versions ignore the extra entry.
- **Both modes** ignore charges, forced movement, five-foot steps and movement without the current rider.
  Each ranged attack takes **−4**, or **−2** with Mounted Archery (Mobility 1 rank and Mounted Combat), once normal
  movement exceeds **3.25 seconds**. A move action lasts three seconds. The same quarter-second allowance covers
  turn-based path completion in both calculations. Earlier rolls stay final.
  Up to 0.2.30 an ordinary attack roll does not get this penalty while Proper Flanking 2 is active, although the log says so. Corrected in 0.3.0.
- Kingmaker has no Run action. The mod does not implement PF1 midpoint resolution or Mythic Mounted Archery.
- **Native attack floor:** the game's difficulty-based floor on player attack rolls can absorb part of the penalty
  for a low-bonus rider.
- **Initiative (R01):** as in [Turn-based combat](#turn-based-combat): while mounted, the mount's independent turn
  candidate is suppressed and the pair acts through one shared activation, so there is no separate-slot carried
  travel to count. Closed as not reproducible; no product change.

### Presentation (since 0.2.12, no screen viewed)

All four are projections of current state onto native UI. None changes an action, cost, grant, save, initiative or
selection ([Sprint 7](KNOWN-ISSUES-SPRINT7-HANDOFF.md)). No screen was viewed and no physical input was used.

- **Post-Charge movement display (U01):** after forced Charge travel the mount's Move and Standard slots show 0 usable
  distance and no five-foot step for that activation. Presentation only.
- **Targeting-slot glow (U02):** the public slot whose click handed targeting to a hidden delivery ability is drawn
  selected while it targets. Presentation only.
- **Paladin class panel (U03):** the class panel on the character screen omits the six Weapon Bond upgrades for a
  Divine Mount character or a bond not yet chosen. Per-level tooltips and the console screen are not changed.
- **Mounted badge and tracker hover (U04):** a mounted rider's party portrait carries a saddle badge; hovering a folded
  mount in the world highlights its rider's existing turn-tracker entry. A portrait hover does not reach the tracker,
  by the game's design.

### Paladin Divine Mount

- Divine Bond at Paladin level 5 offers Weapon Bond or Divine Mount ([0.2.0](RELEASE-NOTES-0.2.0.md)). A Paladin already
  past level 5 keeps the stock bond; the native respec is the route to change.
- A Divine Mount is an ordinary persistent companion with celestial defences, not a full celestial template. Celestial
  Smite has one current target per mount and lasts one day.

## Removal and save dependencies

### Which campaigns need KMC

KMC treats a save containing registered KMC content as dependent on KMC. Removing KMC from that campaign is
unsupported while those references remain. Loading such a save without KMC was not tested; its exact outcome is
unknown. The removal preparation refuses to certify the campaign, naming each reference, when any of these is
present (`MountedRemovalPreparation`):

- a KMC Horse or Riding Dog unit, or a character with the KMC Horse or Riding Dog companion or advancement feature;
- the KMC Divine Bond choice (whether Weapon Bond or Divine Mount was taken through it), the Divine Mount bond, Divine
  Mount benefits on a mount, or a Celestial Smite mark on any unit;
- a level of Cavalier, Cavalier as the favored class, or any feature, ability or effect that comes from a Cavalier (since 0.3.0);
- the Mounted Combat feat;
- the Mounted Archery feat;
- the Mounted Shield feat (since 0.2.16);
- a suit of KMC barding in the party's bags, worn or in the shared stash, and in the files of areas the party left one that a player laid into a container (not released yet);
- a place where a named suit lies, if the container still remembers the suit from an older draft build (not released yet); one more visit with the present build clears that. A suit nobody has touched is no reason
  to refuse: it is left out of the cleanup save. The note that a container had its find names only the game's own container and is no reason either;
- the Barding Training feat (not released yet).

KMC barding on Oleg's or the capital smith's table (opened, delivered as the story goes on, or sold to them) is no reason to refuse: these goods are left out of the cleanup save and
go back on the tables of the running game. Every *other* save of such a campaign still names them, also if the player never bought a suit. Keep a save and the matching package from
before the first use of a build with barding: such a build calls itself 0.3.10 as the release it rests on (older drafts: 0.3.8), and the published ones have no barding. The way back from a draft
is that older save with that package; no older build can load a save that names a suit.

After writing the cleanup save it also scans every member of that save for any registered KMC blueprint reference and
refuses if one remains.

### Cleanup save versus a campaign with KMC content

- **Reference-free cleanup save:** Ctrl+Shift+F11 in game, then confirm ([README](../README.md#before-removing-the-mod)).
  KMC dismounts every pair, writes a new save named `KMC_CLEANUP`, and reports "Prepared: …" only if that written save
  holds no mounted pair, no combat participation, no KMC control binding and no KMC blueprint reference. Only then
  delete `Mods\KingmakerMountedCombat\` and load that save. Historical native evidence: a mounted stock-Mammoth
  campaign was cleaned and loaded with KMC absent (Chunk 7 F7 rows 31–32). The Ctrl+Shift+F11 shortcut itself was not
  tested in game ([0.2.2 notes](RELEASE-NOTES-0.2.2.md)).
- **A campaign still containing KMC content:** removing KMC is **not supported**. KMC does not remove its features,
  feats, companions or bond choices, and no tool strips them. Never edit a save to strip mod data. Loading such a save
  without KMC was not tested; its exact outcome is unknown, so keep KMC installed for that campaign.
- **Disabling in UMM** dismounts every pair but writes and checks nothing. It is not removal.

### No migration exists for removal

- There is no uninstall migration and no save stripping.
- The only migrations are in-memory reads of KMC's own older metadata: `kmc-mounted-state` schema 1, 2 or 3 is read and
  written back as schema 4 (since 0.2.16; schema 3 before) on the next save (`MountedArchiveCodec`); `kmc-retained-intent` version 1 is read unchanged.

## Rollback and downgrade

**Before any upgrade, back up** `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
Rollback means that pre-upgrade backup plus the matching older package and its dependencies
([0.2.0 notes](RELEASE-NOTES-0.2.0.md#upgrade-rollback-and-removal)). Match the older package by its recorded SHA-256
(on its GitHub release), not by its version label: every release from 0.2.0 to 0.3.10 has assembly version
0.1.0.0, and development builds of main between `v0.2.11` and `v0.2.12` also said 0.2.11.

| Downgrade | What happens | Source |
|---|---|---|
| A save written by 0.2.16 (or 0.2.16-alpha.7 or later), to 0.2.15 or earlier | The older reader meets `kmc-mounted-state` schema 4, reports "Mounted metadata uses an unsupported schema; original data is preserved." and restores no pair from it. Roll back with the save kept from before the upgrade | `MountedArchiveCodec`; [0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback) |
| Any save with Mounted Shield, to 0.2.15 or earlier | Unsafe and untested: the feat needs 0.2.16 or later | [Removal](#which-campaigns-need-kmc) |
| Any save with Mounted Archery, to 0.2.9 or earlier | Unsafe: the save needs 0.2.10 or later | [0.2.10 notes](RELEASE-NOTES-0.2.10.md) |
| Any save with other KMC content, to a build without it (or to no KMC) | Unsafe and untested | [Removal](#which-campaigns-need-kmc) |
| A save written by 0.2.12 (or a development build of main after `v0.2.11`) holding a pair deferred at arrival (`KMC-RETAINED-INTENT 2`), to released 0.2.3–0.2.11 | The older reader refuses the version 2 text by its header; every pair in it loads dismounted. Nothing else in the save is affected by this member. | `MountedRetainedIntentRecord`; [Sprint 2](KNOWN-ISSUES-SPRINT2-HANDOFF.md) |
| A save holding retained intent (any version), to 0.2.0–0.2.2 | The member is ignored; the waiting pair loads dismounted | [0.2.3 notes](RELEASE-NOTES-0.2.3.md) |
| A save written by 0.2.0 or later (schema 3), to a build before Chunk 7 (preview.211 or earlier) | Not supported. Such a reader classifies schema 3 as future data and restores no pair | [0.2.0 notes](RELEASE-NOTES-0.2.0.md), [Chunk 7 guide](CHUNK7-MIGRATION-ROLLBACK-REMOVAL.md) |
| Between 0.2.0 and 0.2.12 otherwise | The `kmc-mounted-state` format is unchanged across these releases | Each release's notes |
| A save holding a mounted Bear or Boar pair (0.2.30, or the Bear and Boar alphas), to 0.2.29 or earlier | The older version does not know the pair's profile and refuses the saved mounted state. Dismount before saving for an older version | [Bear and Boar](BEAR-BOAR-MOUNTS.md#saves) |
| A save with a Cavalier who chose a Bear, Boar, Mammoth, Dog, Wolf, Elk, Smilodon, Leopard or Monitor Lizard, to 0.3.6 or earlier | Does not work: those versions do not know the nine choices. Use the save kept from before the upgrade | [Eleven companions](CAVALIER-MOUNT-INVENTORY.md) |
| Any save with a Cavalier, or with Cavalier chosen as the favored class, to 0.2.30 or earlier | Unsafe and untested: the class needs 0.3.0 or later. Use the save kept from before the upgrade | [0.3.0 notes](RELEASE-NOTES-0.3.0.md#install-and-rollback) |
| 0.2.15 to 0.2.14 | The save format is unchanged; 0.2.14 reads 0.2.15 saves | [0.2.15 notes](RELEASE-NOTES-0.2.15.md) |

A current reader that meets a newer `kmc-mounted-state` schema reports "Mounted metadata uses an unsupported schema;
original data is preserved." and restores no pair from it (`MountedArchiveCodec`).

## Still unresolved

The same set as the [ledger](CURRENT-KNOWN-ISSUES.md#every-id):

- **S01:** the saving failure reported after the Ratnook door in 0.2.4; cause not established.
- **M04's original incident:** the reported extra green marker is not attributable, though every identified marker
  defect is repaired (since 0.2.12).
- **C01:** in-combat scripted movement of a seated rider, an unsupported path (see
  [Cutscenes](#cutscenes-dialogues-and-scene-staging)).
- **X01 (after release 0.2.12):** fixed in 0.2.13; native verification beside 0.0.191, the reported save and
  gameplay remain open (see [Game, loader and dependencies](#game-loader-and-dependencies)).
- **X02–X04 (after release 0.2.13):** released in 0.2.14 and not played in the game. X04's original report, a mounted
  ranged rider unable to attack a *prone* enemy, is unreproduced; only an explicit attack on an already-unconscious
  enemy is corrected ([ledger](CURRENT-KNOWN-ISSUES.md#after-release-0213)).
- **X05 (after release 0.2.14):** the post-combat save and door lock. 0.2.15 adds its diagnostics and accurate save
  messages; the cause is not established and nothing was played in the game
  ([ledger](CURRENT-KNOWN-ISSUES.md#after-release-0214)).
- **T04–T08:** stale developer test harnesses (open correction). **T09:** a harness that needs retained native
  evidence (open investigation). Neither affects play.

## Not supported, and excluded from the epic

Not implemented, and not a commitment:

- enemy mounted AI; borrowed, summoned, flying or exotic mounts; a full celestial template;
- Run and Mythic Mounted Archery.
- general removal of KMC content from dependent saves;
- six-pair combat qualification.

Kept visible as evidence gaps, outside the epic (no sprint task): WORLD-02 mounted trap disarm; turn-based doors;
Paladin and Riding Dog gameplay without Call of the Wild; prone-rider save/load and unusual fall combinations; physical
UI, other resolutions and the cleanup shortcut ([UI polish handoff](UI-POLISH-REVIEW-HANDOFF.md)); the owner's full
personal mod stack; native acceptance of the released 0.2.3–0.2.11 repairs.

## Reporting a problem

The mod writes to UMM's log, `<Kingmaker install>\Kingmaker_Data\Managed\UnityModManager\Log.txt`, each line prefixed
`[KingmakerMountedCombat]`. Copy it before the next launch, keep the save, and note the version, turn-based or real
time, and the steps ([README](../README.md#logs-and-problems)).
