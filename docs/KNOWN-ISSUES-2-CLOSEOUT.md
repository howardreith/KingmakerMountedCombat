# Known issues, second round: what is done and what is not

31 December 2026. Sprint 15 (KI15A) of the epic of that day. The first epic's closeout of November stays as it is: [KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md](KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md).

## In short

- Of the 80 groups of open issues, these are 22 repaired, 9 repaired or answered in part, 22 checked and kept as they are, 2 without a fault, 7 for you to decide, 8 still open, 10 handled by other work.
- **Nothing here is merged, released or installed.** Every change is a draft for the owner to review. The released version is 0.3.10; it holds none of these drafts.
- Nearly everything was checked **outside the game**, with the game's own rules on a test table. The few game runs are named below.
- No draft is known to lose data, to spend an action twice, to leave a fight that cannot end, or to restore something wrongly.
- What to play first: [the play sheet](KNOWN-ISSUES-2-PLAY-SHEET.md).

## Which drafts are ready

Base of all drafts: main `c24da019b` (0.3.9 with #164 and #179). 0.3.10 is the same program with a new number, so the comparisons with "released main" hold for it too. [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205), ground, [#208](https://github.com/howardreith/KingmakerMountedCombat/pull/208) and fit already contain 0.3.10. Each draft names its own checks and limits. "Ready" means: checked outside the game and reviewed as the table says; a short look in the game before a release is still wise.

| Drafts, in order | What a player notices | Advice | Smallest next check | Without it |
| --- | --- | --- | --- | --- |
| [#195](https://github.com/howardreith/KingmakerMountedCombat/pull/195) then restart | Rider and animal share their turn again after one of them left a fight and came back, or after a scene started the next fight during a charge | Ready | One fight in which the rider alone is taken out and returns | Dismount and mount again |
| [#198](https://github.com/howardreith/KingmakerMountedCombat/pull/198) then divine | A Paladin's smite helps only the attacks it should, and no longer comes back with each level of the animal | Ready | A smiting animal levelled up without Call of the Wild | None needed |
| [#200](https://github.com/howardreith/KingmakerMountedCombat/pull/200) then waits | A save that cannot be made says why, in every case | Ready | One quicksave in the middle of an attack outside a fight | Save again |
| [#201](https://github.com/howardreith/KingmakerMountedCombat/pull/201) then charge | A ridden Elk's charge does its full damage | Ready | None: seen in one game | None |
| [#202](https://github.com/howardreith/KingmakerMountedCombat/pull/202) then casting | No attack of opportunity because the animal turned on the spot. Casting beside an enemy at the animal's side can now fail or provoke, as on foot | Ready. The second is a real disadvantage for casters | One spell cast in the saddle beside an enemy | None |
| [#203](https://github.com/howardreith/KingmakerMountedCombat/pull/203), attacks, input | Steps and full attacks do what the cursor shows. An attack goes on when its target is knocked out. **A pair can attack with a pad** | Ready. For the pad: only after someone has used one | Ten minutes with a real pad | Mouse and keyboard |
| [#204](https://github.com/howardreith/KingmakerMountedCombat/pull/204) then objects | Nothing; tests only | Ready | See WORLD-02 below | - |
| [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205) then ground | A pair loaded from the arrival autosave of an encounter starts it mounted. A rider no longer hangs in the air after a change of body | Ready | Load such an autosave once; one wild shape in the saddle | Mount, and get off again |
| [#206](https://github.com/howardreith/KingmakerMountedCombat/pull/206), responses, orders | The Order of the Lion works right beside Call of the Wild | Ready | None for Redirect Attack: seen in one game | None |
| [#207](https://github.com/howardreith/KingmakerMountedCombat/pull/207) then interop | Cavalier can be taken right after a retraining; the Mount button returns by itself. A changed Ranger list no longer costs the Cavalier | Ready | One retraining in the real level-up window | Close and open the window; place the button by hand |
| [#208](https://github.com/howardreith/KingmakerMountedCombat/pull/208) then fit | Small riders sit a little wider and steadier on the Riding Dog, and their boots stay out of its coat | Hold until the owner has seen it | Look at a Halfling on the Riding Dog for a minute | It is cosmetic |
| [#209](https://github.com/howardreith/KingmakerMountedCombat/pull/209) then regressions | Nothing; tests only | Ready | - | - |

**Together.** All twelve chains were merged in the order of this table into one tree that was not published. They overlap only in documents, tests and lists. The combined build (DLL SHA-256 `8de93877…2c22eb`, on this development PC, no game) passes all 1,156 scenarios of the offline table, 1,855 component tests and 167 source checks. It is not a release candidate and was not packaged.

## What still blocks an answer

| What | Why it matters | What would settle it |
| --- | --- | --- |
| The palace fight against Irovetti | The repairs around restarted fights were made for it and never seen there | A save just before that fight that may be used for tests |
| X04, a mounted archer and a prone enemy | Not reproduced in any form | A log of the next time |
| S01 and X05, saving at Ratnook Hill and in the Hunting Grounds | Not seen since 0.2.27, but neither place was replayed | A save from just before each, or one playthrough on a current release |
| M04, a second green marker | Not reproduced | A picture or a log |
| A click in a crowd that struck the wrong one | A test cannot stand in for a hand on the mouse | Item 6 of the play sheet |
| WORLD-02, a trap disarmed from the saddle | Its plan has run once and failed in its own preparation, before a trap was laid; the next run is due | Your word whether a trap laid by a test may count |
| The recording r05 and five of `c6a` | Two old test programs need them. `Test-Chunk6aEligibilityEvidence.ps1` therefore fails in every release check; [#209](https://github.com/howardreith/KingmakerMountedCombat/pull/209) makes it say that its recordings are missing, no more | The recordings, or new ones, or your word to retire the program |

## Decisions for the owner

None of these holds up a draft. The first choice of each row is what the drafts do now.

| Question | Now | Instead | What it costs |
| --- | --- | --- | --- |
| Whom a rider threatens | Measured from the rider's seat: a rider on most animals does not threaten the enemy just struck | Measure from the animal's body, like the strike (recommended) | More attacks of opportunity for riders |
| A ray cast beside an enemy at the animal only | Provokes once, by the cast | Also by the roll, as on foot | A second risk for casters |
| The last 0.4 m of a 5-foot step | The animal rides and loses its second attack | Offer a step there | The cursor of the game would disagree |
| One attack against rider and one against animal when a pair leaves | Both allowed | One for the pair | Less risk when riding off |
| Saving with the mod switched off during an attack (X06) | Refused | Allowed | The unfinished attack is missing in that save |
| Blaze of Glory with Charisma +1 or less | Cannot help a charge in turns | Last to the end of the next turn | A stronger ability |
| Blaze of Glory on foot | No start in difficult terrain | Allow it | A stronger ability |
| A ridden dog's bull rush | Not in the shared turn | Allow it, with Canine Ferocity's bonus | A new action to build and test |
| Mount / Dismount on the animal's side (UI-01) | On the rider only | Also on the animal | New controls |
| A saddle for the Mammoth | None | Make one | New art |
| How riders look on a Huge Horse and on a trumpeting Mammoth | Kept | Fit them anew | Risk for seats that are right today |

## Every reported issue

"Checked, kept" means that the behaviour was tested and is the game's rule, or a limit that is written down. "In part" means that the row holds several things with different answers. Merged, released and installed are the same for all rows: only the rows of #164 and #179 are merged and released, in 0.3.9 and 0.3.10.

### Deferrals

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 1.1 | Riding Dog left boot | Repaired | The rider's feet now belong to the seat and turn with the Dog's back. Offline at most 0.15 of a boot is covered, where 0.25 is allowed. | The plans `dog-alert` and `small-enlarged` passed in test games on OLD LAPTOP (recovered results). | [#208](https://github.com/howardreith/KingmakerMountedCombat/pull/208) |
| 1.2 | WORLD-02 | Open | No fault found offline. A native plan lays a real armed trap and judges one Trickery attempt. | The first run of its plan failed in the plan's own preparation, before a trap was laid; the next one is due. | [#204](https://github.com/howardreith/KingmakerMountedCombat/pull/204) |
| 1.3 | UI-01 | Your decision | Mount / Dismount stays on the rider. | Owner: a control on the animal's side, or not. | - |
| 1.4 | Mammoth saddle | Your decision | No saddle was made for the Mammoth. | Owner: a Mammoth saddle, or not. | fit |
| 1.5 | Two Cavalier rules | Your decision | Both restrictions stay and are explained. | Owner: a ridden dog's bull rush; Blaze of Glory on foot in difficult terrain. | orders |
| 1.6 | Four performance regression tests | No fault found | All four situations have a test now. No fault was found. | The bar and the markers were not seen on a screen. | regressions |
| 1.7 | Further performance work | Other work | Taken over by the performance work of the same day. | See 8.1 and 8.2. | [#212](https://github.com/howardreith/KingmakerMountedCombat/pull/212), [#213](https://github.com/howardreith/KingmakerMountedCombat/pull/213) |

### Open PRs

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 2.1 | Turn-based fight never ends after reload | Other work | Merged with #164, released in 0.3.9. | - | - |
| 2.2 | Size-changing spells prevent mounting | Other work | Merged with #164, released in 0.3.9. | - | - |
| 2.3 | Dead Horse and Riding Dog fail to revive on rest | Other work | Belongs to draft #174. | - | - |
| 2.4 | Mount’s own Pounce ignored | Other work | Merged with #179, released in 0.3.10. | - | - |
| 2.5 | Hiding an animal can also hide its rider | Other work | Belongs to draft #190. | - | - |

### Saves and scenes

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 3.1 | S01 · Ratnook Hill | Open | Not repeated: every request recorded by a later build was completed, except those of X05. | Cause unknown, and the door itself was not replayed: it needs a save from in front of it. | [#200](https://github.com/howardreith/KingmakerMountedCombat/pull/200) |
| 3.2 | X05 · Save, door and combat lock | In part | The dead-attacker repair of 0.2.25 worked in one of the owner's own sessions; 50 of 50 requests were completed. A save that the game drops now ends by name, and no longer takes the old one's place in the list. | Hunting Grounds itself was not replayed: it needs a save from just before the wyvern scene. | [#200](https://github.com/howardreith/KingmakerMountedCombat/pull/200) |
| 3.3 | X06 · Disabled mod | Your decision | Unchanged: refused, and the player stays in the game. | Owner: keep refusing a save during an unfinished action with the mod switched off, or allow it. | waits |
| 3.4 | Waiting saves and opening actions | Checked, kept | Every wait and refusal is played and listed; nothing waits longer than 30 seconds. An attack that failed after it was taken no longer strikes. | A refused save must be asked for again. | waits |
| 3.5 | Autosaves during loading | Checked, kept | The refusals were right: nothing half written, the old saves stay. A request dropped by the game now ends by name in the log. | The two requests of the player's log are not on this machine; the case was built offline. | [#200](https://github.com/howardreith/KingmakerMountedCombat/pull/200) |
| 3.6 | Other save edge cases | Repaired | The extra pause, the misleading window message and unloading with a queued save are repaired. A reaction in the very tick that admits a save still refuses it. | Ask again in that case. | waits |
| 3.7 | Challenge and saving | Checked, kept | Unchanged and listed: a Challenge starts combat, so the waiting save is refused with a message. | Ask again after the fight has begun or ended. | waits |
| 3.8 | Random encounter arrival autosave | Repaired | A pair loaded from the encounter's own arrival autosave starts the fight mounted when the save proves it. | Not tried in a game. | [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205) |
| 3.9 | C01 · Scripted movement | Checked, kept | A walk that a scene orders in a fight ends at the game's own 20 seconds, and the rider is seated once. | The wait itself stays. | [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205) |
| 3.10 | First World and scene placement | Checked, kept | Placements at every distance are played: seated again, or both on foot with orders working. | The full Candlemere and First World sequences were not run. | [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205) |
| 3.11 | C03 · Regrouping limits | Checked, kept | Two walks at most, then on foot. No one is teleported. | Accepted limit. | [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205) |
| 3.12 | Polymorph leaves a floating rider | Repaired | The rider is set down once in the next frame of play. | Not tried in a game. | ground |
| 3.13 | Dismounting under roofs | Checked, kept | No new bad landing found; ambiguous places are refused as before. | Only simulated roofs. | ground |

### Combat and interaction

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 4.1 | Combat restarts during Charge | Repaired | The pair shares its turn from the first round of the next fight. | The palace fight needs a save of that scene. | restart |
| 4.2 | One partner leaves combat | Repaired | The pair shares its turn again as soon as neither has acted in the round. | Not run in a game. | [#195](https://github.com/howardreith/KingmakerMountedCombat/pull/195) |
| 4.3 | Rider strikes but does not threaten | Your decision | Explained and measured: ahead, the Horse's rider threatens whom they strike (67 of 67), other animals' riders mostly not (5 of 107). | Owner: measure the rider's threat from the animal's body (recommended), or leave it. | [#201](https://github.com/howardreith/KingmakerMountedCombat/pull/201) |
| 4.4 | Reach weapons and the mount’s attack | Checked, kept | The animal neither steps nor pays when a spear stops the pair beyond its bite. | The game's rule, kept. | [#201](https://github.com/howardreith/KingmakerMountedCombat/pull/201) |
| 4.5 | Other missed charge attacks | Checked, kept | The animal strikes once when ready, up to 6.5 s later, or loses the attack at no cost. | The push that does not wait is covered by the older test only. | charge |
| 4.6 | Charge effect and display | Repaired | An Elk's Powerful Charge counts in a Mounted Charge. The -2 to Armor Class is applied to the animal but not shown on its sheet. | The animal's -2 is lost on reload if the rider got off before the save. | charge |
| 4.7 | Opening a turn-based fight | Checked, kept | Who notices what and when is recorded for turns and real time; each strikes once. | A chosen opener with surprise was not played in a game. | charge |
| 4.8 | Opportunity attacks while leaving reach | Repaired | A foe provokes only when it walks away, not when the animal's turn took it out of reach. | One attack against each partner stays the rule. | [#202](https://github.com/howardreith/KingmakerMountedCombat/pull/202) |
| 4.9 | Crowded clicks and reach | Open | The reach rules are explained and tested. | The physical click in a crowd needs a person. | [#201](https://github.com/howardreith/KingmakerMountedCombat/pull/201), [#202](https://github.com/howardreith/KingmakerMountedCombat/pull/202) |
| 4.10 | X04 · Prone target | Open | Not reproduced: a conscious prone enemy is shot like a standing one. A related fault is repaired: the rest of an attack on an enemy just knocked out. | A log of the original case. | attacks |
| 4.11 | Attack timing and extra turn | In part | A ready animal bites at once. The animal's AI switch in the pad's window no longer throws the rider off. The extra turn of 0.2.16-alpha.8 was not reproduced. | The old extra-turn report stays unconfirmed. | [#195](https://github.com/howardreith/KingmakerMountedCombat/pull/195), attacks, input |
| 4.12 | Interrupted archer or moving target | Checked, kept | Played: nobody takes over a stunned archer's attack, the volley goes on while in range, nobody shoots through a wall. | The cursor may lag up to 14 frames; the click does not use that answer. | attacks |
| 4.13 | Ranged reactions and spellcasting | Repaired | Casting beside an enemy that reaches only the animal asks for defensive casting, as on foot. | Owner: a ray's own second chance. An enemy that cannot see the animal is still not counted. | casting |
| 4.14 | Full attack and movement previews | Repaired | The step cursor no longer stays after an attack, and a detour no longer eats the step. | Owner: the last 0.4 m of a step. | [#203](https://github.com/howardreith/KingmakerMountedCombat/pull/203) |
| 4.15 | Five-foot step | Repaired | A step whose first point is where the animal stands is made. Rounding matters only beyond 2 km. | The one interrupted step of an old run is not explained. | [#203](https://github.com/howardreith/KingmakerMountedCombat/pull/203) |
| 4.16 | M04 · Extra green marker | Open | Not reproduced. | A log or picture of the original case (M04). | [#203](https://github.com/howardreith/KingmakerMountedCombat/pull/203) |
| 4.17 | Gamepad | Repaired | Released versions refuse every attack of a pair played with a pad. That, Stop, Hold, following and the stick during a charge are repaired. The repeated error is the game's own. | No real pad was ever used. | input |
| 4.18 | Interactions in progress | Checked, kept | No fault found. After a use that throws an error the automatic attack waits about nine seconds, as on foot. | - | objects |

### Classes and compatibility

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 5.1 | Retraining | Repaired | The new companion is linked before the next level opens, and the Mount button returns to its place. | The plan waits for its game run; the level-up window needs a person. | [#207](https://github.com/howardreith/KingmakerMountedCombat/pull/207) |
| 5.2 | Horse at 15,000 XP | Other work | Belongs to draft #174. | - | - |
| 5.3 | K06 · Celestial Smite | Repaired | Each attack gets only the bonus it earns itself. | Not run in a game. | [#198](https://github.com/howardreith/KingmakerMountedCombat/pull/198) |
| 5.4 | Paladin pet updates | Repaired | Without Call of the Wild a spent smite no longer comes back with each new Hit Die. The benched pet and the old mark are harmless. | A Paladin of level 11 without Call of the Wild was never played. | divine |
| 5.5 | Rider and mount abilities | Repaired | The last two displays that promised Weapon Bond upgrades are corrected. Other active abilities of the animal still need a dismount. | The screens were not looked at. | divine |
| 5.6 | K05 · Lion’s Call | Repaired | Under Call of the Wild's Unbreakable Heart one die and no bonus. | A fright the game cannot identify still gets no second die. | [#206](https://github.com/howardreith/KingmakerMountedCombat/pull/206) |
| 5.7 | Shield of the Liege | Repaired | The shield is settled at the end of the calculation, so nothing is taken or added twice. | No icon and no sheet entry, by design; the attack log names it. | [#206](https://github.com/howardreith/KingmakerMountedCombat/pull/206) |
| 5.8 | Post-charge damage | Checked, kept | Each is the documented rule. | - | orders |
| 5.9 | Sword and Armor Focus choices | Checked, kept | An illegal step is refused, and going back resolves it. | Two Armor Focus picks at one level show the same text in both tabs: the game's own display. | [#207](https://github.com/howardreith/KingmakerMountedCombat/pull/207) |
| 5.10 | Cockatrice | Checked, kept | Tested against the game's rules and kept. | - | responses |
| 5.11 | Native and modded reactions | Repaired | One lawful response per event. A removed hook or a reaction of unknown origin is named in the log, and nothing is guessed. | - | responses |
| 5.12 | Shroud | Checked, kept | Same as the game's own rule for such damage; the three-second wait stays. | - | responses |
| 5.13 | Paw | Your decision | Documented rules. A lost ward answers nothing. | Owner: see 1.5. | orders |
| 5.14 | Flame | Your decision | One round per point of Charisma modifier. After a load the chain comes back with its mark and no spent use returns. | Owner: Blaze of Glory at Charisma 0 or +1 cannot help a charge in turns. | orders |
| 5.15 | Tactician and Banner | Checked, kept | The game's own rules for buffs and areas. | A feat from another mod during a share was not played. | orders |
| 5.16 | Proper Flanking 2 and archery | Checked, kept | Cover from the partner is removed in both load orders, all other cover stays. The penalties are read from the rolls. | Holds for the installed build of Proper Flanking 2. | attacks |
| 5.17 | Class and companion registration | Repaired | An unknown Ranger list costs at most the Ranger's own two options. The blank window is Dice Roller's fault. | Dice Roller should guard its call. | interop |
| 5.18 | Rare cross-mod cases | In part | A removed Redirect Attack hook is noticed before payment. A faulting engagement refresh leaves the game's answer. | The five callback sequences stay hypothetical. | casting, [#206](https://github.com/howardreith/KingmakerMountedCombat/pull/206), interop |
| 5.19 | Two cases set aside in #169 | No fault found | Neither can be reached by play. | - | interop |

### Visuals

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 6.1 | Horse and Mammoth | Checked, kept | Gathered and judged: one real difference, a left-handed human standing on the Horse, 3.2 cm. No safe change for the others. | - | fit |
| 6.2 | Huge Horse and Mammoth | Checked, kept | Measured. The trumpeting Mammoth and the straight legs on a Huge Horse are looks. | Owner: whether they look right. | fit |
| 6.3 | Bear, Boar, Dog and equipment | Checked, kept | Measured. None justifies a change that is safe for the seats that pass. | The place beside a Large Boar after a dismount. | fit |
| 6.4 | Saddle visibility | Checked, kept | Intended: checked twice a second; saddles stay until a restart when the mod is switched off. | - | fit |
| 6.5 | Barding branch only | Other work | Belongs to the barding drafts #176 to #199. | - | - |

### Evidence gaps

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 7.1 | 0.3.8 | In part | 0.3.8 was never started in a game before its release and is not marked as played. The performance work has since compared matched runs on one base. | The personal mod stack and the recommended Tabletop Rules Expansion beside the present version. | - |
| 7.2 | Exploration | In part | Doors, chests, ways that shut and reopen, charge, Stop, Hold, dismount and death around a use: offline. | In a game only the older recorded runs. | [#204](https://github.com/howardreith/KingmakerMountedCombat/pull/204), objects |
| 7.3 | Real encounters | Open | Models and offline runs only. | The palace fight, Ratnook Hill, Hunting Grounds, the crossings and the First World in a game. | restart, [#200](https://github.com/howardreith/KingmakerMountedCombat/pull/200), [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205) |
| 7.4 | Combat | In part | Offline: full attack after each kind of approach, reach retreats, Mounted Archery's -2, several shots, a crossbow. | A pointer in a crowd; three to six pairs in one fight. | [#195](https://github.com/howardreith/KingmakerMountedCombat/pull/195), [#201](https://github.com/howardreith/KingmakerMountedCombat/pull/201), charge, [#203](https://github.com/howardreith/KingmakerMountedCombat/pull/203), attacks |
| 7.5 | Characters and recovery | In part | Offline. | A save and load of a lying rider; a Paladin without Call of the Wild. | divine, ground |
| 7.6 | Cavalier | In part | Redirect Attack for an ally on foot in turns passed in a game (OLD LAPTOP). | The choice screens, and a level 20 from a real campaign. | [#206](https://github.com/howardreith/KingmakerMountedCombat/pull/206), orders, [#207](https://github.com/howardreith/KingmakerMountedCombat/pull/207) |
| 7.7 | Animals | Open | Eight native plans seat the missing riders. | They wait for their game runs. Ekundayo with their own wolf: no permitted save. | [#205](https://github.com/howardreith/KingmakerMountedCombat/pull/205), fit |
| 7.8 | Controls and compatibility | Open | Offline only. | A real pad, other resolutions, tooltips, the cleanup shortcut, an older save. | input, [#207](https://github.com/howardreith/KingmakerMountedCombat/pull/207), interop |

### Performance and tools

| Report | Issue | State | What came of it | What is left | Draft |
| --- | --- | --- | --- | --- | --- |
| 8.1 | Walking hitch | Other work | Measured in 18 games with and without #172. The regular stops of about 0.22 s are still there. They come less often with #172, on foot every 28 s and not every 20 s. The mod itself takes 0.53 ms a frame and not 1.04. | Mounted Combat was the only mod, so the stutter beside many mods is not judged. Mounted there were more frames of 33 to 50 ms with #172, not explained. | [#212](https://github.com/howardreith/KingmakerMountedCombat/pull/212) |
| 8.2 | Remaining audit | Other work | One check of the feat lists creates 0 bytes and not 1,896, measured without the game. The quiet cost of saves was measured: 12 to 15 millionths of a second a frame. | Not run in the game. Not measured: the length of a save, a completed charge, portraits, button checks, refused clicks and reactions. | [#213](https://github.com/howardreith/KingmakerMountedCombat/pull/213) |
| 8.3 | Older named tests | Repaired | T06 and T07 run again. T09 says that its recording is missing. | The recording r05 is not on this machine. | [#209](https://github.com/howardreith/KingmakerMountedCombat/pull/209) |
| 8.4 | Two failures on the 0.3.8 release selection | In part | The city, toolbar and prone script runs again. The eligibility check only says that its recordings are missing. The 62 scripts are sorted by cause. | Owner: new recordings for the eligibility check, or retire it. | [#209](https://github.com/howardreith/KingmakerMountedCombat/pull/209) |
| 8.5 | Other older tooling | Repaired | The two compile errors, the attack policies and the fourteen options are repaired. A refused settlement names the changed settings. | - | [#209](https://github.com/howardreith/KingmakerMountedCombat/pull/209) |

## Runs in the game

All on the old laptop, with that machine's own mods, on disposable copies of a test save. The runner put the installation back and checked it. GitHub could not keep results that day, so its own verdict is "unknown"; the verdict here was read from the laptop itself, and the plan's reader was run again on that result.

| Run | What it shows | Verdict |
| --- | --- | --- |
| 52999635309, `bearboar-elk-charge` at `722de995` | A grown Elk's Powerful Charge in a Mounted Charge, in real time | GitHub: unknown. Laptop: PASS |
| 53048810647, `liege-foot` at `1e7af96b` | Redirect Attack for an ally on foot in turns, also in the Lion's own turn | GitHub: unknown. Laptop: PASS, all 16 general checks and 4 cases |
| 53052296241, `dog-alert` at `bcb8cbd8` | A Halfling's boots stay out of the Riding Dog's coat while it looks about, at both sizes: at most 0.12 covered, 0.25 allowed | GitHub: unknown. Laptop: PASS, all 16 general checks and 2 cases |
| 53056489019, `small-enlarged` at `bcb8cbd8` | The same boots, and the Horse, when rider and mount grow and shrink | GitHub: unknown. Laptop: PASS, all 16 general checks and 4 cases |
| 53058632290, `trap-use` at `054f7c97` | Nothing about the mod: the plan found no room for two party members and laid no trap | FAIL |

Still due: `trap-use` again ([#204](https://github.com/howardreith/KingmakerMountedCombat/pull/204)), `retrain-next` ([#207](https://github.com/howardreith/KingmakerMountedCombat/pull/207)) and the eight seat plans of fit.

## Work that others own

#71 (coordination), #174 (recovery of animals), #176 to #199 (barding) and the performance drafts [#212](https://github.com/howardreith/KingmakerMountedCombat/pull/212) (sprint 13) and [#213](https://github.com/howardreith/KingmakerMountedCombat/pull/213) (sprint 14) were not touched. [#212](https://github.com/howardreith/KingmakerMountedCombat/pull/212) holds the measuring tool and its record and is not for merging as it is. [#213](https://github.com/howardreith/KingmakerMountedCombat/pull/213) changes the program, can be merged and reverted by itself, and was not part of the combined build above.

## Limits that stay true

- A save in which a Cavalier has one of the nine animals that 0.3.7 added needs **0.3.7 or later**.
- A campaign that has the mod's classes, animals or feats needs the mod. The cleanup save (Ctrl+Shift+F11) is only for a campaign that is free of them.
- 0.3.8 was never played before its release, and this round does not change that. What was played since is named with its own version.
- Six pairs were tried in exploration only. Fights were tried with one and two pairs.
