# Ordinary attacks: the target, who acts and the roll

Remediation II, KI06B, 1 January 2027. Unreleased. **Checked offline in the game's own rules only; no game was started.** An arrow's flight is stood in for: it lands at once.
The animal is the mod's own Horse with its bite and two hooves. Scenarios: `tests/MountedInteractions/Archery.cs` and `ArcheryCover.cs`, run by `scripts/Test-ArcheryScenarios.ps1`.
[On main c24da019b](evidence/known-issues-2/archery-scenarios.txt), which is newer than release 0.3.9, 46 of 200 fail, all for the three faults below. [On this branch](evidence/known-issues-2/archery-scenarios-now.txt) all 200 pass.

## Repaired: the rest of an attack on an enemy that has just been knocked out

When an enemy falls unconscious in the middle of a full attack and no conscious enemy is in reach, the game goes on striking it until it is dead. The pair's own target check ended the attack instead. The rider had paid for a full attack and
lost the remaining shots or blows; the animal lost the rest of its own. The pair now follows the game's rule. Before every further strike a conscious enemy in reach still comes first. When the target dies, the attack goes on with another
conscious enemy in reach, or ends if there is none. Mounted and on foot are the same in this. A charge and the animal's Pounce are left as they were. The other of the two starts nothing new on an enemy that has fallen; a new click does.

The scenarios put the enemy into each state directly after a strike; the damage that leads to it is not played.

## Repaired: the animal misses its chance and the archer stops (real time)

The archer still recovers, the animal is sent to bite an enemy beside it, and the enemy steps away: before the bite begins, while the animal winds up, or between two of its blows. The animal may not ride after it for a bow order, so its
attack ended, and the player's whole order ended with it. Now the archer's order stands and the archer shoots when ready. The same holds when a wall comes between, and when the animal is stunned. An animal that cannot act is not sent at all,
where before the archer waited for it. If it is stunned after it was sent and before it begins, the game lets its attack wait until it can act again; the pair now takes that attack back, unpaid, and the archer does not wait. A rider with a melee weapon still does; that is unchanged. An animal that is thrown down puts the pair on foot, and the order ends with that, as before. The animal is sent again only to a strike it can make, so it is not sent over and over at the edge of its reach. An attack without a blow costs neither a standard nor a move action; one that has begun
to strike was paid for and is not made up for. Stop ends the order as before. Turns, orders to strike in melee, the animal's own orders and automatic attacks are unchanged: an automatic attack is still sent by the quick look at the distance.

## Repaired: another weapon between two attacks of one order (real time)

An order to shoot goes on until the player ends it. When the rider took a melee weapon between two of its attacks, the pair rode off to the enemy and struck, which nobody had ordered. The other way round, an order to strike became shots.
Now the order ends as soon as the weapon in hand is of the other kind, also while the animal attacks, the pair still rides or the inventory is open, and the next click says what is wanted. Taking the first weapon back does not bring the order back.

- An attack the animal has begun it ends by itself. A ride for that order, or an attack that was only sent, ends with the order, also when the change comes in the very moment before it begins.
- A click while the hands still change the weapon is an order for the new weapon. It begins when the hands are done. If the player changes back before that, it ends.
- A bow that is put away or struck from the hand ends the order to shoot. An order to strike with the weapon gone ends when the next attack is due: the pair has no attack with the bare fist and says so.
- Another weapon of the same kind carries on: a crossbow for a bow, a second weapon in the other hand. The first weapon the game finds decides, by the game's own mark for weapons that shoot; thrown weapons carry that mark and were not played.
  This game has no ammunition.
- What the animal is still owed after a charge does not depend on the rider's weapon and is kept, also when the charged enemy has fallen and another one stands within
  reach of an animal that is ready by then. An animal that still recovers when that enemy falls attacks nobody, as before (checked on the charge's own code, not in this table).
- An automatic attack is not touched: the game renews it by itself.

## X04: a mounted archer and a prone enemy

| The enemy that is clicked | Mounted and on foot, turns and real time |
| --- | --- |
| standing | three shots, three arrows |
| prone and conscious | three shots, three arrows |
| unconscious, alive | three shots, three arrows (repaired in 0.2.14) |
| dead | nothing happens, nothing is paid. In real time the game still takes the click; the pair drops that order at once |

The same holds with a club. Each click on a living enemy asks the pair once and begins one order, and so does a click on a dead one in real time. In turns a click on a dead enemy asks nothing and begins nothing. So the reported refusal does not occur for an enemy that is only prone. An enemy knocked down by the first arrow, with the rest of the volley lost, may be what
was seen; the report does not say. Whether the click on a body lying on the ground finds it as easily as one standing is a question of the picture, which this check does not have. X04 stays unreproduced.

## Who acts

Each attack was followed by its own command and by the game's own call that charges for it: begun once its owner was ready, paid once at the game's price if it struck, and never repeated. Between those calls nothing was spent or given back
except steps and the time that goes by. Real-time cases run on until the archer has been ready again: the order then goes on with a second attack or has ended.

- **The rider recovers, the animal is ready (real time):** the animal bites at once if it reaches the enemy, and does not ride if it does not. The rider's full attack follows when ready. Each pays for its own.
- **The archer is stunned after the first shot:** the attack ends and is not made up for. The animal does not take it over.
- **The enemy leaves the animal's reach but stays in bow range:** the rest of the volley is shot. Nobody rides after it.
- **Another weapon set:** in turns the game locks the button while neither a standard nor a move action is left. That begins with the first paid shot of a full attack; a change before it was not played. In real time the change ends the
  attack after the current shot, mounted as on foot. The next click attacks with the new weapon.

## The cursor's sight and the click

The cursor over an enemy that only the animal can still attack asks about the way being free again after 15 frames when both stand still. So its answer can be up to 14 frames old, in either direction. The click does not use that answer: with
a wall between, clicked after 0, 7 or 14 frames, the animal does not strike, and once the wall is gone it does, whatever the cursor shows. An archer with a wall in between does not shoot through it: the pair rides to where it can see and pays
for the ride, while on foot the order does nothing.

## The applied roll

Read from every attack roll, not from the log, for a rider with base attack 11 and three shots. The ride is measured from the animal's positions, apart from the mod's own count.

| The animal's ride before | Without the feat | With Mounted Archery |
| --- | --- | --- |
| 3.0 s | 0 | not run |
| 3.2 s | 0 | 0 |
| 3.25 s | 0 | not run |
| 3.3 s | -4 on each shot | not run |
| 3.35 s, 5 s | -4 on each shot | -2 on each shot |

A crossbow has the same -4, a club none. In real time the same limit holds, and the ride counts for six seconds, so later shots of the same attack can be free of it. With the difficulty option that lets fallen companions rise after combat,
the game raises a total that is more than 2 below base attack and the shot's own penalty: -4 then costs only 2, and -2 costs 2. Here the pair's first real-time strike
came 0.95 s later than on foot, on main as on this branch: 1.05 s after the start against 0.10 s. This table has no animations. The pair's command says that it has one to wait for, and the game then waits one second in its place; on foot
the game's own command strikes at once. The time between strikes is approximately equal: 2.10 and 1.95 s mounted, 2.00 and 2.00 s on foot. With real animations both wait for the blow in the animation; that was not measured.

## Proper Flanking 2

The same attacks were played with the installed Proper Flanking 2 (1.2.3-2.1) and without it. Its own hooks and settings decide; its feats are not loaded.

| The attack | Without it | With it |
| --- | --- | --- |
| a shot, nobody between but the archer's own animal | armour class 10 | 10, the same on foot |
| a shot, a friend between, mounted or on foot | 10 | 14 (+4) |
| a shot, a friend partly between, mounted or on foot | 10 | 12 (+2) |
| a shot on foot, the animal nobody rides between | 10 | 14 (+4) |
| an enemy beside the archer, when the archer shoots | one attack of opportunity, the enemy's only one | one, mounted and on foot |
| the same with a friend standing near the line | one | none, and the enemy keeps its own, mounted and on foot |
| Coordinated Shot, a friend beyond the enemy | +1 | +1 |
| Coordinated Shot, that friend between | +1 | 0, mounted and on foot |
| Coordinated Shot, the archer's own animal fights the enemy | +1 | +1, with the enemy before or behind |

So only the cover that rider and animal give each other is taken out. Cover from anybody else keeps its full effect, also that of an animal nobody rides. The mod changes one method of the other one, `hasCoverFrom`. Coordinated Shot asks another
method, which is not touched: the bonus stays here because the saddle lies nearer to the enemy than the animal's middle once the pair has turned. A pair that cannot turn was not tried.

Both mods hook the game's decision about an attack of opportunity. Harmony runs the two in the order in which the mods started. The reactions in the table are the same in both orders. Armour class, attack bonus and
Coordinated Shot are hooked by Proper Flanking alone. `Test-ProperFlankingCoverCompatibility.ps1` adds 129 checks on the installed build.

**Open:** a game with both mods started by the mod manager. Call of the Wild hooks the same four methods of the game and was loaded here but not started, so the order among all three is not shown. Other builds are not covered.
