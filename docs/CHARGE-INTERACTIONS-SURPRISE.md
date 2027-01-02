# Mounted Charge follow-through, carried interactions and the surprise round

## Mounted Pounce

**30 December 2026, development branch, unreleased. Played in both combat modes; some special cases are not.** The earlier [companion tests](COMPANION-MOUNTS.md)
recorded a grown Smilodon biting and clawing four times on its own charge (52008288081) but only biting once
while ridden (51957461180). Both ways of starting the mount's attack required a single strike.

The mount now uses its own Pounce automatically. The rider and mount qualify independently. The pair still
needs a legal charge, a target in reach and the mount's available Standard. Without Pounce the mount attacks once.

- The joint strike and the delayed strike both check the primary weapon and reach first. At attack start,
  `MountedPairAttackCommand.StartNativeAttack` reads the mount's current Pounce feature and asks Kingmaker for
  the full routine against the original target. A staggered mount gets no exception.
- In a paired turn the forced ride can make the game limit the attack to one swing. The game's own charge ignores
  its actor's travel there, and the attack mode chosen with the cursor, by ignoring cooldowns. The mount's command must
  pay, so it uses the game's switch for a full attack (`ForceFullAttack`) for its own start only, only on a turn and only
  while it holds the mount's Standard slot. A lost move action still allows one swing.
  In real time the switch stays off: a ride restricts nothing there, and what does restrict (a move action such as
  drinking a potion) is left to the game. The shared movement check is unchanged. The travel and the native cost of the
  attack stand. No second attack command or charge effect is added.
- Each swing against the charged enemy gets the normal +2 once. The charge marker used for planning ends before
  delivery. The existing rule handler checks each attack's identity, target and opportunity flag. A joint Mighty
  Charge bull rush waits for the last swing or the command's end.
- If the mount has begun striking, its remaining charge attacks end when the enemy falls. If the rider kills
  the enemy before the mount strikes, the existing fallback can still deliver one ordinary attack to another
  enemy in reach, if the mount's action is back by then. A mount that still recovers attacks nobody and pays nothing. The charge summary reports the last roll of the mount's command.

The single-attack examples and checklist below describe mounts without Pounce. For Pounce, run these guarded
plans against a surviving enemy and check each mount's weapon rolls on one paid command.

| Plan | Expected result |
| --- | --- |
| `chosen-pounce` | A level 7 Cavalier's own Smilodon charges more than 3 m in the rider's turn. One rider strike, one bite and four claws. |
| `bearboar-smilodon-charge` and `bearboar-leopard-charge` | In real time the grown cats use all five and three natural attacks respectively. |
| `bearboar-elk-charge` and `charge-tb` | The Elk gets just its gore. Pounce on the rider alone still gives the Horse one attack. |
| `pounce-late` | Real time, an Elk that still recovers when its rider strikes. Its late strike is one gore, or gore and two hooves with Pounce lent by the plan. Pounce taken or given while the strike waits decides. |
| `pounce-cases` | Level 11 Smilodon. Real time: the charged foe dies before the first blow, with a second foe in reach (one ordinary bite at it if the mount's action is back when the rider's attack ends, nothing while it still recovers) or after three blows (the other claws are lost), a reaction in the middle, an opening charge, Stop, Pounce on both, a staggered mount, a bull rush. Turn-based: the mount first in initiative, Pounce on both, an ordinary attack after a ride. Replaces `pounce-loss` and `pounce-turns`. |

The mount's command records at each blow the feature it had when its strike began, whether it was staggered, and the
plan the game made, weapon by weapon (`plan` on the `act` rows). The reader judges by that, not by what the mount had at the order.
Every present build must show that plan. Only the named builds from before the mount's Pounce (`KmcPlanUnplannedMounts` in
`scripts/runtime/CavalierPlan.ps1`) may leave it out; a branch that adds records of an older build adds that build there.
`scripts/Test-MountedPounceSelection.ps1` runs the offline checks of this feature together, the harness of the real attack command among them.
A blow redirected to another unit is refused by the rule handler and covered offline only. Read archived cat runs
with their original readers. They predate the mount's Pounce observation.

### Played on 30 December 2026

All on DATA, on one unchanged DLL (`d4816f06`, product source `02760bd2`). Every run was restored exactly.
The first four ran with Mounted Combat alone, the others beside 16 other mods, Call of the Wild among them.
"First reader" is the verdict of the live run. "Now" is the same unchanged record judged by the present reader.

| Run | Seen | Game | First reader | Now |
| --- | --- | --- | --- | --- |
| `cav08-plan-chosen-pounce-01` | Turn-based, level 7. Smilodon: bite hit, claws hit, hit, miss, hit, one command, one Standard. Rider: one sword blow. | PASS | PASS | PASS |
| `cav08-plan-bearboar-smilodon-charge-01` | Real time. Bite hit, claws hit, miss, miss, hit; one sword blow; nothing more in the 8 s after it. | PASS | **FAIL** | PASS |
| `cav08-plan-bearboar-leopard-charge-01` | Real time. One bite and two claws; one sword blow. | PASS | PASS | PASS |
| `cav08-plan-bearboar-elk-charge-01` | Real time. One gore, no hooves; one sword blow. | PASS | **FAIL** | PASS |
| `cav08-plan-charge-tb-11` | Turn-based and real time. The Horse bites once every time, also when only its rider has Pounce (his three sword blows). | PASS | PASS | PASS |
| `cav08-plan-pounce-late-01` | Real time, Elk. Delayed strike without Pounce: one gore. With Pounce lent: gore and two hooves on one Standard. Pounce lost while waiting: one gore. Gained while waiting: all three. | PASS | PASS | PASS |
| `cav08-plan-pounce-loss-01` | Real time, Smilodon. See below. | PASS | **FAIL** | **FAIL** |
| `cav08-plan-pounce-loss-02` | Stopped at its second charge. See below. | **FAIL** | **FAIL** | not judged, incomplete |
| `cav08-plan-pounce-cases-01` | Refused before the game started: the wrong branch was checked out. | not started | | |
| `cav08-plan-pounce-cases-02` | Smilodon, 13 of the 14 cases below. See below for the other. | PASS | **FAIL** | **FAIL** |
| `cav08-plan-pounce-cases-03` | Smilodon, all 14 cases below. | PASS | PASS | PASS |

The two first-reader failures that pass now were wrong clocks in the reader: it dated the return of an action from the end of the step, not from the payment.

`pounce-loss-01` stays a failed run. Its second foe stood outside the Smilodon's 2.37 m reach, so three cases could not happen as planned. Its second charge
also could not have shown the bite at another enemy: the mount still recovered when the rider's attack ended. Its record shows
that after three blows on a foe that then died the last two claws were lost, and that a foe killed by the rider's blow, with nobody else in reach, cost the mount nothing.
`pounce-loss-02` placed the foe 4.70 m away where this charge needs 4.81 m, so the charge was refused. Its first charge was complete: five blows at the charged enemy, none at a
second enemy in reach.

`pounce-cases-02` missed one case by its plan's timing. The staggered charge before it runs at half speed, so the Smilodon's action came back 0.25 s after the
end of the rider's attack, and a mount that still recovers then attacks nobody. For `-03` that charge was shortened from 7.6 m to 5.5 m; nothing else changed.

### The special cases, as `cav08-plan-pounce-cases-03` played them

Level 11 Smilodon with its own Pounce. "Five blows" is one bite and four claws at the charged enemy on one command and one Standard.

| Case | Seen |
| --- | --- |
| Second enemy in reach | five blows, none at the second enemy |
| Mount still recovering at the rider's strike | the rider strikes first, then the same five blows |
| Charged enemy dies after three blows, second enemy in reach | three blows, the other two claws lost |
| Charged enemy falls to the rider's blow, mount still recovering, second enemy in reach | no attack, nothing paid |
| The same, but the mount's action is back when the rider's attack ends | one bite at the second enemy, an ordinary attack without the charge's bonus, one Standard |
| Opportunity attack between two claws | one bite at the other enemy without the charge's bonus; all five blows still go to the charged enemy |
| Opening charge, mount still waiting for its initiative | five blows |
| Stop after three blows | three blows, nothing more in the 10 s after it, nothing given back |
| Pounce on rider and mount, real time and turn-based | three sword blows and five blows, each paid once |
| Staggered Smilodon | one bite |
| Turn-based, mount first in initiative | one sword blow and five blows, all in the rider's turn |
| Turn-based, attack after a ride | one ordinary bite |
| Bull rush of Mighty Charge | five blows, then one bull rush |

### Not seen in the game

A blow redirected to another unit is offline only and in no plan. `bearboar-smilodon-strikes` (on foot) and `charge-joint` were not repeated on this build.

While a mount that is charging still waits for its initiative, the game plays its five blows faster (about 0.6 s apart, not 1.25 s). Their number and price are the same.

## A charge from its order to its end

Remediation II, KI04B, 31 December 2026 and 1 January 2027, unreleased. **One repair, checked offline and in one game.** Everything else here is offline only.

**Repaired: the Elk's Powerful Charge.** The grown Elk companion has this feature: two more dice and one and a half times its Strength more, at the first blow of its charge. The game looks for the Charge
effect on the striker, and in a Mounted Charge only the rider holds it, so a ridden Elk got nothing. Two recorded games show its gore in the charge with the ordinary 2d6. The mount's part in a charge now counts the
feature for the mount that has it (`MountedChargeMountService`), under the game's own conditions. Nothing is put on the mount. A rider's feature does not help the mount, nor the mount's the rider.

The scenarios run whole charges in the game's own rules, [on this build](evidence/known-issues-2/charge-scenarios-now.txt) and, unchanged, [on main at `c24da019b`](evidence/known-issues-2/charge-scenarios.txt), which 0.3.10 releases with no other change of the mod's source than its version number. There only the Elk's fail. [Faults planted in a copy](evidence/known-issues-2/charge-planted-faults.txt) show what the scenarios notice. The
rest shows, without a change of the mod:

| Question | Answer |
| --- | --- |
| +2 to hit, -2 Armor Class | Rider and animal each once. The combat log's lists name the effect for both, the +2 in the roll and the -2 in Armor Class, for the animal in its maneuver defense too. The rider's sheet shows the -2, the animal's does not |
| How long the -2 lasts | As long as the rider's effect, one round. In turns it ends when the rider's next turn begins. It ends for both at once: ridden, dismounted, or taken away early, also twice |
| How long the +2 and Powerful Charge last | They belong to the animal's one attack of the charge, not to the effect, and not to its reactions. With Pounce every blow has the +2 and the first alone Powerful Charge. An animal that holds a charge's effect of its own gets each of them once. An attack that comes 7.2 s after the charge, when the effect and the -2 are over, still has both |
| Mod switched off | The rider's -2 is the game's and stays to its end. The animal's ends at once |
| What it costs | The rider the full round for the ability (in turns a Standard and a Move action, in real time the Standard recovery), nothing for the strike. The animal one Standard for its own attack, at the strike or later (with Pounce, in turns, a full round, as the game takes for any full attack); nothing if no attack comes |
| Animal still recovering at the rider's strike | It begins its one attack in the frame in which it is ready or the next one; the scenario would notice a start more than about 0.15 s later. If it is not ready 6.5 s after the charge is over, the attack is lost. The limit is looked at once in a frame, so an animal ready in the next frame (6.55 s here) still attacks, and one ready at 6.6 s does not |
| Reactions meanwhile | One or two of the rider's or the animal's happen once each and cost the animal nothing |
| Orders during the ride | The last one waits and is given once after the charge. An order against an enemy that is dead by then makes no attack, but like any waiting order it still takes the place of the animal's late attack (read in the code, not played). Stop drops the order, not the charge. In turns both have acted by then, so an attack is refused and not kept for a later turn |
| An order while the animal still recovers | It takes the place of the animal's late attack, whether it was given during the ride or after the rider's strike: another enemy, the same enemy again, or a walk. The attacks it asks for are ordinary ones, each paid. A reaction of the rider that waits replaces nothing |
| Opening a fight in turns | The enemy is told three times: of the request, before anything moves, then of each strike. It is surprised, and the rider alone acts in that round. Both strike once and pay as always |
| Opening a fight in real time | The enemy is told twice, of each strike. Nobody pays: the game takes nothing for what opens a fight, from a companion's own attack neither |
| Hidden or invisible rider | In turns seen from the request on. In real time a hidden one is seen when the ride begins, an invisible one only after both strikes |
| Another unit selected | Refused in turns with the reason, allowed in real time |
| A companion attacks first | The companion's own attack lands first, then both strikes of the charge, once each. In real time the animal then pays, because the fight is open |
| Bull Rush of Mighty Charge | One maneuver check of the rider against the charged enemy, in the frame of the rider's hit if the animal's one blow has fallen by then, or if the animal still recovers or does not reach. If the animal's attack beside it still has blows to come, the push waits for the last one; here that was a Pounce, 4 s after the hit in real time |

**Saves.** The effect is saved with its end and with the charge it came from. The scenarios write the effect in the middle of its round with the game's own serializer, read it back in the place of the old one, and compare with the same charge that is not
saved: for the rider it lasts to the same moment, and for an animal that is ridden too. An animal whose rider had dismounted before the save loses its -2: to keep it would need a new entry in every such save, for a few seconds. That is left as it
is. This is the effect alone. A whole save file with an animal's -2 in it is missing: there is none, and no run on record wrote or loaded one. In game run `cav02-strike-cold-05`, older than the animal's -2, the rider's effect kept its end
through a save and ran out.

**The Elk in a game.** One game, in real time, with a grown Elk: `bearboar-elk-charge` at `722de995`, run 52999635309, OLD LAPTOP. GitHub's verdict is "unknown", because no result arrived there; the result recovered from the laptop says pass. The gore did
6d6+15 in the charge, and the two games of the same plan before the repair had 2d6+7 there; the rider's sword had 1d8+7 in all three ([records](evidence/known-issues-2/elk-charge-in-game.txt)). That is the game's own sum: 1d8 and two more dice are
3d8, one size larger 6d6, and 5 for Strength counts one and a half times twice. The scenarios find the same 2d6+7 and 6d6+15 for a Large Elk with a gore of 1d8, and compare them with its own charge. In turns the repair was not seen in a game.

**Not shown.** The table has no animations and no drawn path. Where the enemy goes when it is pushed is not played. An earlier game saw the push after five Pounce blows (the bull rush row of `cav08-plan-pounce-cases-03` above). A reaction of the animal that is still queued when the charge ends costs it the late attack; that is covered only by the
attack-path harness, with one queued reaction. A companion who cancels the opener is covered only by the simulated battle start of `Test-OpeningChargeCallbacks.ps1`. None of the answers in the table above was looked for in a game for this
change.

## Earlier charge changes

Later change, 25 December 2026: the mount strikes together with the rider. When the rider's charge strike starts, the mount gets
one native attack command of its own. It pays the mount's own Standard action when it lands. In real time it does not wait for the
mount's initiative, as the rider's strike does not. The attack after the charge, described below, stays for the cases where the
mount cannot strike at that moment: it is still recovering, it has another command, or the rider's blow felled the target first.
The mount never gets both. Either blow may land first, as with any two attackers: if the
mount's blow fells the target, the rider's strike ends without a target. A bull rush of Mighty Charge waits until the mount's blow
has landed, so it does not take that attack away. If the mount cannot strike beside the rider, the bull rush comes at once. The charge summary line has a new field, `together=True|False`.

Repairs for three reports against 0.2.24, from the owner's logs of 23 December 2026. Branch
`codex/mounted-charge-interactions-surprise`. **The three repairs below are proven offline only.** The mount's strike and its charge bonus
have run in the game inside the Cavalier alpha 5 diagnostic build `c32bcc6a` (`cav08-plan-charge-tb-10`, `cav08-plan-charge-joint-05`,
25 December 2026); no other part has. The owner's checklist is at the end.

The logs were written by 0.2.24 (tag `v0.2.24`, `5cd93d2c`), which contains #118 and #119. Line numbers under "Cause" are
those of main `88df9138`, before this change.

## 1. The mount did not attack after a Mounted Charge

**Cause.** `TryExecuteMountedCharge` (`Integration/MountedCombatController.Charge.cs:290`) retires the pair's ordinary order
(line 321) and queues only the rider's strike (line 371). When the charge ends, `TryDrainChargeOwnership`
(`MountedCombatController.ChargeCleanup.cs:454`) releases its ownership and nothing else. No order was left that could give
the mount its attack. The bite seen later in the log came from a second click.

**Why 0.2.24 did not fix it.** #119 repaired a different fault: a real-time opening charge that vanished when initiative
arrived. It made the rider's strike reliable and added nothing for the mount.

**Change.** The drained charge hands on an ordinary pair order whose rider has struck and whose mount is owed its attack.
This is the state an order carried past a fallen target already has, so dispatch, reach, spending and completion are the
existing ones. The old behavior was a qualified rule, not an omission: `Diagnostics/Sprint7ChargeScenario.cs:639` reads "The
mount keeps its own Standard action and its own ordinary attack", and the player had to click for it. The owner's report
replaces that rule. The mount spends its own Standard from where it stands. The Pounce exception is described above.

- The hand-over runs in the next pair update, never inside the drain, because a drain can run during another order's
  admission, a save or a Stop.
- Stop, a newer player order, dismounting, a save boundary, an area change or the end of the turn drops the attack.
- After it the rider's and the mount's Standard are spent and the charge has closed the mount's movement, so one more hostile
  click is refused.
- The charge's travel is still recorded on the mount, but the record can no longer grow past one Move action (3 s). Above
  that, the game counts the Standard as spent and the mount could not have attacked after a long charge.

**The target falls to the rider's strike.** The mount's attack is carried to an enemy already within its reach, as for any
pair order. If there is none it is skipped, the order ends and the log gives the reason.

**Charge bonus.** Up to 0.2.29 the mount's attack was an ordinary natural attack without the charge's +2. The owner decided on
25 December 2026: "Yes, the mount is also charging and gets a +2." Since then, in every Mounted Charge:

- The mount gets +2 to hit on each charge attack, shown in the combat log under the rider's Charge effect.
  A Cavalier's Banner helps it. Attacks of opportunity, ordinary attacks and attacks carried to another enemy get nothing.
- The mount takes the charge's -2 to Armor Class, and to its combat maneuver defense, for as long as the rider's Charge effect
  lasts. A Cavalier's exemption is the rider's alone. The combat log shows it at each attack on the mount; the Armor Class on
  the mount's character sheet does not.
- The rider keeps the Cavalier's Charge, Mighty Charge, Supreme Charge, lance damage and the rider's own Pounce.
- Nothing is put on the mount or saved with it (`Integration/MountedChargeMountService.cs`). After loading a save made in that
  round the mounted pair is recognized again and the mount keeps the -2; if the pair had dismounted before the save, it does not.
- The game's Powerful Charge reads the Charge effect on the attacker itself, so up to 0.3.10 it did nothing for a mount. Now the mount's own counts ([below](#a-charge-from-its-order-to-its-end)).

## 2. Some interactions were never carried

**Cause.** `MountedCarriedInteractionClassifier.SkillCheckRefusal` (`Domain/MountedCarriedApproachPolicy.cs:131`) allowed a
skill check to be carried only when everything it does on completion was on a list of 15 ordinary actions. Any other check was
left to the native approach (`MountedCombatController.cs:5470`), which the carried rider's disabled agent cannot walk. The
order waited forever.

**Why the filter existed.** It came with the Mudleaf repair (0.2.22), as a deliberate limit: carry only what had been
verified. No failure of a scripted outcome was behind it. The outcome runs after the native command has started in range, just
as when the rider already stands there, and dialogs, cutscenes and party teleports keep the pair through their own paths.

**Why 0.2.24 did not fix it.** It did not touch this code.

**Change.** What an interaction does on completion is logged and no longer decides anything. The rule is now: a player's
interaction order while mounted is carried, acts from where the rider is, waits for a pair operation that will end, or is
cancelled with a message. None is left waiting on the rider's own approach.

| Order | Treatment | Reason |
| --- | --- | --- |
| Chest, loot container | Carried | As before |
| Skill check, any outcome | Carried | The outcome no longer matters |
| Kingdom table | Carried | As before |
| Button, device, lever, dialog, bark, aggro button that must be approached | Carried | New |
| Derived chest, loot, check and door types that must be approached | Carried | New |
| Trap | Carried | As before |
| Standard door | Own mounted door route | As before. A refused door click now shows its reason |
| Direct interaction (rest object, some checks and buttons) | Native | Acts at once from any distance, without a command |
| Proximity object (buffing area, hidden object) | Native | Acts when somebody comes near. It is never ordered |
| Corpse loot, talking to a unit | Carried | As before. A gamepad conversation order is now carried too |
| An order a cutscene issues (none in the game) | Carried or native | Corpse, object and door orders are handled like the player's, a conversation is left to the game. An order that is refused or cannot arrive ends without a message |
| Ranged and touch abilities | Carried | As before |
| Area transition | Mount's own native group member | As before |
| Camp and rest group commands | Pair suspended and restored | As before |
| Party AI's own order | Native | Not a player order |
| Rider already in range | Native | No approach needed |
| Another pair operation owns the mount | Deferred, then decided again | The order is not lost |
| Any other interaction out of range | Declined | Cancelled with a message |

**Orders without the player's mark.** The game marks a scenery or unit click as the player's (`CreatedByPlayer`), but not every
player input. A scan of the whole installed assembly finds these sites that issue an interaction order, and no others:

| Order | Marked | Not marked |
| --- | --- | --- |
| Object | `ClickMapObjectHandler.TryInteract` | `InteractiveObjectOvertipController.OnClick` (the object's icon), `EntityOvertipVM.Interact` (gamepad label) |
| Conversation, corpse | `ClickUnitHandler.OnClick` | `InGameInputLayer.OnInteract` (gamepad) |

All are player input. No cutscene, etude or script issues one, so an unmarked order is a player's order. In case another mod
issues one from a cutscene, the game's own mark for that (`UnitCommand.Cutscene`) keeps every message away from the player.

A declined order is interrupted and explained once. The game marks a command finished before anything in its ending can throw,
and a second interrupt does nothing. Both are pinned.

A carried order that cannot arrive also tells the player: when the path is exhausted, when a door approach fails, and in
turn-based combat when the mount's movement ends short. While an order is deferred nothing is shown.

## 3. Mounted Charge was unavailable in the surprise round

**Cause.** The mod refused a surprising rider twice, in `Domain/MountedChargePolicy.cs:160` and
`Integration/MountedChargeSafetyService.cs:56`. Behind these, the game's own slot check (`MechanicActionBarSlot.CanUseByActionType`)
lets a full-round ability start in the surprise round only if it carries the stock charge component, which the mounted
ability does not.

**Why 0.2.24 did not fix it.** #119 covered only openers ordered in real time, and its notes left the surprise restriction in
place.

**Change.** Both refusals are gone and the mounted ability gets the stock answer from the slot check: the rider's Standard
decides. In a surprise round no Move time is recorded on the mount, because there any Move spends its only action. Everything
else on a restricted turn is as it was.

**The game's checks on that path.** Read from the installed assembly and pinned in
`scripts/Test-ChargeInteractionNativeBindings.ps1`:

| Check | Tests the charge component | Tests the full-round budget | On a surprise turn |
| --- | --- | --- | --- |
| Slot turn check (`CanUseIfTurnBased`) | No | No | The turn is the rider's, nobody is acting, the rider is not prone |
| Slot action check (`CanUseByActionType` 06002F3C) | **Yes** | Move and Standard | The only check that refused the mounted ability. Answered by the patch |
| `IsAvailableForCast` 06002B49 | No | Only a staggered caster | Same for stock Charge |
| Target click (`OnClick` 060093F6) | No | No | Asks only for a valid target |
| Command restriction (`ShouldRestrictCommand` 06009396) | No | Yes | Exempts a surprising unit for **every** full-round ability |
| Unstarted command (`TickCommandTurnBased` 0600911D) | No | Through the restriction | Same two answers as above |
| Start (`ShouldStartCommand`) | Only as a wait for busy hands | Through the restriction | The mounted ability waits until the rider's hands are free. Stock Charge does not wait |
| `OnAction` 06002737 | No | No | Asks for a valid target and availability again. While casting, the game also rechecks the target (read, not pinned) |

The two command checks also require a unit that can act, is not nauseated and has rolled initiative, as on any turn. None of that
depends on the surprise round or the charge component.

The scan finds two more readers of the charge component, neither on this path: the drawn charge path and the activation of a
kinetic blade. The slot check and the patch read the same Standard, that of `CurrentTurn`. The turn check has already required
that turn to be the slot unit's, and the patch requires it again.

**Distance.** Stock Charge has no shorter limit in the surprise round, so the mounted one has none either. The tabletop allows
only a single move then. This is kept for parity and flagged for the owner.

**Opening a fight from exploration.** In turn-based mode 0.2.26 still refuses this, by a different rule. 0.2.27
allows it: see section 4. In real time an opening Mounted Charge works since 0.2.24.

**KingmakerBugfixes 1.3.3.** Its surprise-round patch corrects how elapsed time is compared at the start of combat. It decides
who gets a surprise turn. It does not touch what that turn may do.

## 4. Opening a turn-based fight with Mounted Charge

Since 0.2.27. **Proven offline only, not run in the game.**

**Cause.** The mod refused the order outside combat whenever turn-based mode was on: "Mounted Charge must wait for the rider's
turn in turn-based mode." (`2e536da3`, 21 December). The game stops and restarts a unit's commands when its first turn is
prepared, and nothing had been worked out for a paid charge in between.

**How the ordinary Charge does it.** Its ability command keeps running until the charge has struck. That one fact carries it over:

| The game at the start of the battle | Why the running ability matters |
| --- | --- |
| Chooses who opened the battle (`HandleCombatStart`) | Looks for an unfinished attack or ability, and only while one unit is selected |
| Chooses the next turn (`ChooseNextUnit`) | Passes over an opener whose attack or ability has already ended |
| Prepares the opening turn (`Prepare`) | Keeps the opener's commands, clears the cooldowns once and charges the ability that is still running |

**Change.** A Mounted Charge that opens a turn-based battle now does the same:

1. The ability is paid for and keeps running. Nothing moves yet.
2. The mod raises the notice the game itself raises when a hostile ability reaches its target. The enemy group learns of the
   rider and the game starts the battle, rolls initiative and chooses the turns. The game joins the whole party before it
   announces the battle. Should the rider be missing all the same, the charge waits for them.
3. The game gives the rider the opening turn in the surprise round. If it gives that place to a companion, the charge waits for
   the rider's own surprise turn. The mount is prepared with the rider, as on any shared turn.
4. The ordinary turn-based rules decide the charge again. The mount carries it, the rider strikes, the mount attacks once.
5. The game ends the opening turn by itself, as it does for the ordinary Charge. The mod keeps it open only while the ride or one of
   the two strikes is still under way, and adds 12 s to it at most.

The mod gives no turn, action or initiative and clears no cooldown.

All pairs share one ability component. While one pair's opener waits, the game gets the same "keep running" answer for another
pair's Mounted Charge. That charge then ends one tick later, when its attack has been queued. Once given to a running ability,
the answer stays until that ability has ended, so the end of the opener cannot leave it hanging.

**When it does not open the battle.** Each case ends the order, shows a message and leaves the pair free. Except in the last
case, a turn that comes later is a full one, because the game clears the cooldowns when it prepares it.

| Case | Message |
| --- | --- |
| Another unit is selected with the rider | Refused before the click: only while the rider alone is selected |
| Paired turns are switched off | Refused before the click: only when the rider and the mount share one turn |
| An enemy notices the party before the ability has started | The battle began before the charge did. Order the charge again on the rider's turn. |
| No battle begins within 3 s | The charge did not start: no battle began. The notice has already been given: stealth and ordinary invisibility are gone and the enemy group remembers the rider |
| There is no surprise round, or it ends without a turn for the rider | The charge did not start: the rider has no turn in the surprise round. Order it again on the rider's turn. |
| A companion acts first and fells the target, or stands in the lane when the rider's turn comes | The rule's own message. The rider's turn stays free |
| A companion or a second pair opens the battle with its own attack, charge or hostile ability | The charge was interrupted before the rider's turn. Order it again on the rider's turn. |
| The charge becomes impossible at the very moment of the rider's turn | The rule's own message. The game has already charged the action by then, so that turn is spent |

Each of these cases shows exactly one message. Anything else that ends the charge before it is delivered, such as a stop, a
dismount or a save, reads "The charge was cancelled." or a general message of the ability.

**Who acts first.** The game gives the first place to one unit: the first in its own list that has an unfinished attack or
ability, or that seems to have just opened a fight. It compares only the seconds of that time, not the minutes, so by itself it
can pick a companion or the mount at least one time in ten, more often if several of them have opened fights since the last load. KingmakerBugfixes corrects the comparison. The charge then waits for
the rider's own surprise turn. If a companion who was already ordered to attack, or the rider of a second pair, opens the battle, the game cancels the pending
abilities of all other party members, the ordinary Charge included. The Mounted Charge ends then too, unspent and with a message.

**Differences from the ordinary Charge.**

- The ordinary Charge starts running at once and the battle begins when somebody notices it, or at the strike. The mounted one
  begins the battle first and then rides. The enemies are surprised in both cases.
- Four systems hear the notice from everybody (auto-pause when a party member is attacked, the cancelling of other commands,
  memory with its aggro filter, stealth) and two from the rider alone (the rider's invisibility, effects that react to an
  offensive action). They hear it a second time at the strike. The ordinary Charge raises it only at the strike.
- The notice also ends stealth and ordinary invisibility, so a hidden rider loses them before the ride, not at the strike.

## Log lines

One line each in the log. `|` separates possible values.

```text
Mounted combat command accepted: … ; origin=player-click|pair-follow-through|charge-follow-through|carried-past-fallen-target|party-brain; orderId=N; frame=N; feedback=…
Mounted charge accepted: riderId=…; targetId=…; queuedFirst=true; ignoreCooldown=true; origin=player-click; orderId=N; frame=N.
Mounted charge summary: orderId=N; riderId=…; mountId=…; targetId=…; turnBased=…; restrictedTurn=…; riderStrike=hit|miss|delivered|not-delivered|none; mountStrike=issued(hit|miss|delivered|not-delivered)|skipped; together=True|False; reason=…; riderStandard=…; riderMove=…; mountStandard=…; mountMove=…; frame=N.
Paired activation prepared: … ;native-preparations=2;riderRestricted=True(surprise round)|False(none);riderSurprising=…;riderActingSurprise=…;riderHasStandard=…;riderHasMove=…;riderHasFullRound=…;mountRestricted=…;mountSurprising=…;mountActingSurprise=…;mountHasStandard=…;mountHasMove=…;mountHasFullRound=….
Mounted player action unavailable: action=MountedCharge; caster=…; shown=…; evaluator=…; inCombat=…; turnBased=…; surprise=…; riderTurn=…; riderStandard=…; riderMove=…; mountStandard=…; mountMove=…; mountMoved=…; mountIdle=….
Mounted charge slot decision: caster=…; ability=stock|mounted; native=…; standardUsable=…; usable=…; surprising=…; actingSurprise=…; frame=N.
Mounted charge slot click: caster=…; mountedAbility=…; available=…; usable=…; targeting=…; turnBased=…; surprising=…; actingSurprise=…; frame=N.
Charge ownership barrier: … ;trigger=…|charge-over-reaction|charge-over-automatic-request|charge-over-new-request|charge-over-successor;committed=…;shellStarted=…;shellResult=…; …
Mounted charge opening: turn-based battle asked for|the battle was joined|waiting for the rider's turn|the rider's opening turn; riderId=…; targetId=…; joined=…; riderInCombat=…; mountInCombat=…; selected=…; round=…; turnUnit=…; turnActing=…; riderSurprising=…; riderActingSurprise=…; riderStandard=…; riderMove=…; shellActed=…; shellFinished=…; shellResult=….
Mounted charge opening: lost; cause=not-live|expired|lost|obstacle|interrupted|battle-first; waited=…; message=…; riderId=…; … (as above).
Mounted charge target rejected: casterId=…; targetId=…; turnBased=…; surprise=…; ownShell=…; riderStandardCooldown=…; distance=…; minimum=…; maximum=…; straight=…; landingBlocked=…; allowed=…; check=…; reason=…; shown=…; frame=N.
Mounted interaction decision: part=…; type=…; command=…; origin=player|party-ai|cutscene|unmarked; decision=carried|deferred|native|declined; reason=…; outcome=…; riderId=…; target=…; targetId=…; distance=…; radius=…; frame=N.
Mounted interaction decision: part=StandardDoor; … ; command=MountedDoorInteractionCommand; … ; outcome=door; …
Mounted interaction decision: … ; type=Direct; command=none; … ; decision=native; reason=acts at once from any distance; outcome=native; …
Mounted interaction terminal: command=…; decision=…; reason=…; outcome=…; riderId=…; target=…; targetId=…; distance=…; elapsedSeconds=…; frame=N.
```

The charge and the mount's attack after it share one `orderId`. The unavailable line is written once per change of reason,
and only when the mod refuses. The slot decision line shows the game's own answer in turn-based combat, once per change, for the
Charge on the bar (`stock`) and for the ability its click runs (`mounted`). The click line is written for every click on Charge,
so a click that does nothing still leaves a line. A second click ends the selection and reads `targeting=False`. The barrier line
shows an order the game ended before it started. If the turn flags cannot be read, the activation line ends after
`native-preparations=2`. The terminal line is written for ordered interactions that were not carried. Carried ones keep "Mounted carried
approach terminal". A refused door click and a Direct interaction end on the spot, so their decision line is their only line.
With a gamepad, a Direct interaction chosen from the object's label is not logged.

## Known limits

- Release 0.2.26 only, corrected in 0.2.27: an attack of opportunity by the rider, made while the charge strike was
  still ending, counted as a newer order, so the mount's attack was skipped with `reason=a newer order`. Now the mount
  attacks, and the reaction stays with the game: it is neither cancelled nor repeated.
- A second reaction of the mount's own, still waiting when the charge is released, does skip the attack: the attack's order
  would clear that reaction. This is rare. The log then reads `reason=the mount's own attack of opportunity waits`.
- An order the player queues during the charge strike can be dropped by the game itself when a reaction then starts. The mount
  attacks in that case. Give the order again.
- With a reach weapon the pair stops at the rider's reach. If the mount is then out of its own reach, its attack is skipped
  with that reason and a message on screen. It does not walk closer.
- Up to release 0.3.2 the same skip could happen with an ordinary sword: the rider may strike up to 5 cm beyond the reach, the mount could
  not. A charge that ended inside those 5 cm left a Bear or Boar (and every other stock animal, whose reach is shorter than the Horse's)
  beside its target without an attack. Seen on a Dog of the companion test build (laptop run 51998280014: 2.418 m away, reach 2.370 m); the Bear and the Boar have the
  same reach and the same code. The mount's one strike in the charge
  now has the same 5 cm as the rider's. Its other attacks keep the game's own reach.
- With both paired turns and the older unified turn switched off, the mount has its own turn and gets no attack here.
- In real time a mount still recovering attacks when ready, for up to 6.5 s. After that the attack is lost.

## Checks

Offline, on the merged code with 0.2.25. "Real code" means the production methods run against simulated game objects.

- `tests/MountedChargeFollowThroughTests.cs` (new): hand-over reasons, travel record, order origins, wait limit.
- `scripts/Test-MountedAlpha2AttackPathHarness.ps1`: 28 new cases run the real hand-over, dispatch, completion and summary line, in
  turn-based and real time: a standing or fallen target, reach, a spent mount, the wait limit, Stop, a save, a newer order, a
  party AI command, the end of the turn. Exactly one strike or none, and nothing more once both actors recover. After 0.2.26,
  twelve more, six kinds each in turn-based and real time: the rider's reaction queued or running, a player's order queued, running or
  told apart only by its slot, and the mount's own reaction queued. The mount attacks only over the rider's reaction, which stays with
  the game.
- `scripts/Test-OpeningChargeCallbacks.ps1` (after 0.2.26): the real request handling names a player's command, a brain command
  and a reaction, each run at once and promoted from the queue.
- `scripts/Test-MountedInteractionOrders.ps1` (new): the real interaction decisions, log lines and messages, a destroyed object
  and every kind of order that must be left alone.
- `scripts/Test-OpeningChargeCallbacks.ps1`: the real cleanup hands the charge over exactly once.
- `scripts/Test-SkillCheckApproachContracts.ps1`: the installed scenes' own skill checks, now carried whatever they do.
- Charge policy, charge safety, order and carried-approach unit tests follow the new rules.
- `scripts/Test-ChargeInteractionNativeBindings.ps1` (new): the three patches that bind native names go through the product's own
  `PatchExact` and the installed Harmony, which builds each replacement. A wrong parameter name fails there, so such a mistake
  would stop the mod from starting. Also the checks of section 3, the order sites of section 2 and how a command ends.
- After 0.2.26, for section 4: `scripts/Test-OpeningChargeCallbacks.ps1` runs the real opener through a simulated battle start and
  opening turn, behind a companion's turn, and through every way to lose it. Since 24 December the request's own rules for an opener (the
  rider alone selected, one shared turn), the battle-start boundary and the hook that keeps the opening turn open run
  there as production code too. Whether the pair is ready is simulated there, so its own conditions (the game's mode, the mount in combat)
  are not tested, and neither are three small branches: a pair that reports not ready at the battle's start, a party not yet in combat, and
  a charge that has already ended when the opening turn asks. `scripts/Test-ChargeInteractionNativeBindings.ps1` pins the game rules in
  section 4's first table and the two notices.
- `scripts/Test-AssemblyContracts.ps1`: the same three members with return type, parameter types and names, and the icon's field.

| Run | Commit | Result |
| --- | --- | --- |
| Fast | `f325845c` | 13 of 13 stages |
| Candidate | `821575ec` | Failed: 61 checks of `Test-Harness.ps1` refuse to run while Kingmaker is running on the computer |
| Candidate | `6edd251e` | 19 of 19 stages in 9.47 min, game closed |
| Candidate, after Pro's review | `840b7b67` | 21 of 21 stages in 12.07 min, game closed |
| Candidate, final code | `00597dc5` | 21 of 21 stages in 9.07 min, game closed |
| Candidate, rider's reaction (after 0.2.26) | `5e462059` | 21 of 21 stages in 13.25 min, game closed |
| Candidate, section 4 (after 0.2.26) | `bed69d49` | 21 of 21 stages in 15.37 min, game closed |
| Candidate, #125 and #126 merged, 0.2.27-alpha.1 | `92f57cb6` | 19 of 19 stages in 6.43 min, game closed |
| Beside it, same commit: attack-path harness, tier selection | `92f57cb6` | 1572/0 and 30/0 |
| Attack-path harness after the last test and wording changes | `7c31d2ba` | 1574/0; no product code changed since `92f57cb6` |
| Candidate, release 0.2.27, with the rider's full attack | `c25e97cd` | 30 of 30 stages in 15.88 min, game closed |

Command: `scripts/Test-Tiers.ps1 -Tier Candidate -BudgetId charge-interactions-20261223` with the focused scripts for these files.

Two independent Claude reviewers went through three rounds on the first version. Pro then reviewed `6edd251e`, and this version
answers that review. A Claude reviewer checked it in three rounds and has no open findings on `00597dc5`. The slot patch is now built offline and its inputs are pinned, but it has not run on a live surprise turn:
checklist step 4 is its first test.

Two independent Claude reviewers checked section 4, one against the game's code and one against the mod's. What each read last:

| Change | Reviewer | Last commit read | Result |
| --- | --- | --- | --- |
| Section 4 (#126) | Claude, mod side, four rounds | `07f00b76` | Ready for a test, small notes only |
| Section 4 (#126) | Claude, game side | `92f57cb6`, the merged tree | Ready for a test |
| Rider's reaction (#125) | Claude, one reviewer | `f8d2e91d` | No blocking fault |
| Rider's reaction (#125) | Claude, game side | `92f57cb6`, the merged tree | Ready for a test; its checklist correction is in `94cb0d3c` |
| Both | Pro, first review | `ba014f01` and `0ed0f446` | #125 approved, changes asked on #126; all ten points answered |
| Both, merged | Pro, second review | `a95e8d92` | Nothing blocks a test; four notes, answered on 24 December |

Between `92f57cb6` and `a95e8d92` no product code changed.

Two older scripts, `chunk7/Test-Chunk7NativeMoveCallback.ps1` and `chunk7/Test-Chunk7ObservationLifetime.ps1`, do not compile on
unchanged main either, with the same errors. `Test-CityAreaAdapterBaseline.ps1` fails on unchanged main as well.

## Next native charge qualification

No native row asserts the new rule yet. Nothing needs to run for this now. Before the next run these must change:

- `Diagnostics/Sprint7ChargeScenario.cs`, row `S7-tb-charge`, steps 6 to 8: the click for the mount's own attack now races the
  automatic strike. Wait for the strike and the summary line instead, then prove that one more click is refused.
- `scripts/runtime/Sprint7ChargeEvidence.ps1:160`: "the mount's Standard is unspent" at the charge's end holds only with `together=False`.
  A strike beside the rider's has spent it by then. Read `together` first; in both cases require exactly one mount attack and, after it,
  a spent Standard. The strike's command has no charge flag; its attack rule has one
  while it is delivered. Line 157 counts the rider's attacks alone and stays.
- `scripts/runtime/Sprint7ChargeEvidence.ps1:159`: `0 < mountMove <= 3.05` stays for a normal turn. A surprise turn needs its own row
  that requires exactly 0.
- `scripts/Test-Sprint7ChargeReaders.ps1`: add rejected cases for no strike, two strikes, and Move recorded on a surprise turn.
- The turn-based opener needs a row of its own: one battle start, the rider's opening turn with Standard 6 and Move 3 charged
  once, one ride, one rider strike, one mount strike, no `opening: lost` line and an end of the turn without input. A second row
  must let a companion open the battle and show `cause=interrupted` with the rider's actions unspent.
- `S7-rt-charge` needs the same single strike, beside the rider's or after the charge ends. The saved-charge case must accept that a save drops the strike.

## Checklist for the owner

Use a disposable save. After each step look for the quoted line in the log.

1. **Charge, turn-based.** On the rider's normal turn, use Mounted Charge on a durable enemy and give no further input.
   *Pass:* the rider strikes, the mount attacks once, beside the rider's attack or right after it, and the summary reads
   `mountStrike=issued(…)`. An attack made after the charge has exactly one accepted line with `origin=charge-follow-through` and
   the charge's `orderId`; one made beside the rider's has none. Click the enemy again: the click is refused.
   *Fail:* `mountStrike=skipped` while the mount stands next to the enemy, or a second mount attack. If the rider uses a reach
   weapon, repeat once with it: either the mount attacks, or a message says that it cannot reach the target.
2. **Charge that kills.** Charge a nearly dead enemy, once with another enemy next to the mount and once without. Either blow may land
   first. *Pass, the rider's blow kills first (`together=False`):* `origin=carried-past-fallen-target` with another enemy there;
   without one, `mountStrike=skipped; together=False; reason=the target fell and the mount reaches no other enemy`.
   *Pass, the mount's blow kills first:* `mountStrike=issued(hit); together=True`, and the rider's strike ends without a target.
   *Pass, the mount strikes first without killing, and the rider's blow then kills:* `mountStrike=issued(hit)` or `issued(miss)`,
   `together=True`, and no carried attack, because the mount has had its one. The turn can be ended normally each time.
3. **Charge, real time.** Repeat step 1 in real time. *Pass:* the same single mount attack, perhaps after a short wait.
   Then, with the fight already under way, charge into a group, so that an enemy next to the rider moves, shoots or casts while the strike lands. A reach weapon makes
   this more likely. *Pass:* the rider makes its attack of opportunity once and the summary reads `mountStrike=issued(…)`. If the
   reaction released the charge, the barrier line reads `trigger=charge-over-reaction`. *In 0.2.26* the same moment reads
   `mountStrike=skipped; reason=a newer order`. That is the known limit, not a new fault. A charge that opens the fight cannot
   show this: the mod holds the rider's reaction back until such a charge has ended, and the reaction is not spent.
4. **Surprise round.** In turn-based mode start a fight so that the rider gets a surprise turn. *Pass:* the activation line
   has `riderRestricted=True(surprise round)`, Mounted Charge can be used, and step 1's summary appears with
   `restrictedTurn=True` and `mountStrike=issued(…)`. *Fail:* `Mounted player action unavailable: action=MountedCharge` with
   `surprise=True`, a `Mounted charge slot decision` line with `usable=False` before the rider has acted, or a Charge that looks
   usable and does nothing. In the last case the `slot click` and `Charge ownership barrier` lines show where it stopped.
5. **Opening a turn-based fight.** In turn-based mode, from exploration, select the rider alone and open the fight with Mounted
   Charge on an enemy that has not noticed you.
   *In 0.2.26:* refused with "Charge must wait for the rider's turn in turn-based mode."
   *Since 0.2.27:* the battle starts, the rider has the first turn, the mount rides, the rider strikes and the mount
   attacks once. The game then ends the turn by itself, whatever Auto End Turn says, if the log reads `riderActingSurprise=True`.
   If it reads `False`, the game gave the first place to somebody else: the turn ends by itself only with Auto End Turn on, and only
   if the mount has used its attack.
   The log has four `Mounted charge opening` lines (asked for, joined, waiting, opening turn), of which the last reads
   `riderStandard=6; riderMove=3`, and step 1's summary. *Fail:* a line with `opening: lost`, a charge that stands still, or a
   second action for the rider. An action left for the mount is a fault only if the summary reads `mountStrike=issued(…)`.
   Do the same on foot with the ordinary Charge and compare. Note whether KingmakerBugfixes is loaded: it changes who gets the
   first turn.
   Then once more with a companion who has already been ordered to attack another enemy, so that both orders run when the battle
   begins. *Pass:* either the charge happens as above, or one message says that it was interrupted (`cause=interrupted`) and the
   rider can charge again on their own turn.
   Two refusals: select the rider together with another unit and try the charge from exploration. *Pass:* a message that it can open a
   turn-based battle only while the rider alone is selected, and nothing is spent. If convenient, do the same with paired turns
   switched off: only when the rider and the mount share one turn.
6. **Rejected target.** Choose Mounted Charge and click an enemy that is too close or behind a wall. *Pass:* a message on
   screen and one `Mounted charge target rejected` line with the same reason.
7. **Interactions.** In the tomb from the report, click each object that did not work, from out of range. Add a lever or button
   and a chest. *Pass:* the mount walks there and the interaction runs. The log has `decision=carried`, then "Mounted
   carried approach terminal" with `satisfied=True` and `moveStarts` of at least 1. *Fail:* the pair stands still, or
   `decision=declined`. Add one skill check that moves the party, for example Candlemere's `FindWay` or a Narlmarches
   bridge. *Pass:* the party arrives and the rider is still mounted. This was left to the game on purpose until now.
8. **No regressions.** An ordinary mounted attack (rider and mount both attack), an opening Mounted Charge in real time, a
   conversation while mounted, a mounted area change, and a save and load while mounted.
