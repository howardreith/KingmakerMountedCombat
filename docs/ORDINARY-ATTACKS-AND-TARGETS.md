# Ordinary attacks: the target, who acts and the roll

Remediation II, KI06B, 31 December 2026. Unreleased. **Checked offline in the game's own rules only; no game was started.** An arrow's flight is stood in for: it lands at once.
Scenarios: `tests/MountedInteractions/Archery.cs`, run by `scripts/Test-ArcheryScenarios.ps1`, with the [verdicts on released main](evidence/known-issues-2/archery-scenarios.txt): 4 of 67 fail there, all for the fault below. [On this branch](evidence/known-issues-2/archery-scenarios-now.txt) all 67 pass.

## Repaired: the rest of an attack on an enemy that has just been knocked out

When an enemy falls unconscious in the middle of a full attack and no conscious enemy is in reach, the game goes on striking it until it is dead. The pair's own target check ended the attack instead. The rider had paid for a full attack and
lost the remaining shots or blows; the animal lost its second bite. The pair now follows the game's rule. Before every further strike a conscious enemy in reach still comes first, and a dead target still ends the attack. A charge and the
animal's Pounce are left as they were. The other of the two starts nothing new on an enemy that has fallen; a new click does.

## X04: a mounted archer and a prone enemy

| The enemy that is clicked | Mounted, turns and real time | On foot, turns |
| --- | --- | --- |
| standing | three shots, three arrows | the same |
| prone and conscious | three shots, three arrows | the same |
| unconscious, alive | three shots, three arrows (repaired in 0.2.14) | the same |
| dead | nothing happens, nothing is paid | the same |

The same holds with a club. So the reported refusal does not occur for an enemy that is only prone. An enemy knocked down by the first arrow, with the rest of the volley lost, may be what was seen; the report does not say. X04 stays unreproduced.

## Who acts

- **The rider recovers, the animal is ready (real time):** the animal bites at once if it reaches the enemy, and does not ride if it does not. The rider's full attack follows when ready. Each pays once.
- **The archer is stunned after the first shot:** the attack ends and is not made up for. The animal does not take it over.
- **The enemy leaves the animal's reach but stays in bow range:** the rest of the volley is shot. Nobody rides after it.
- **Another weapon set:** in turns the game locks the button during an attack. In real time the change ends the attack after the current shot, mounted as on foot. The next click attacks with the new weapon.

## The cursor's sight and the click

The cursor over an enemy can lag by up to 14 frames when both stand still. The click does not use that answer. If a wall has come between, nobody shoots through it: the pair rides to where it can see and pays for the ride. On foot the
order does nothing. An enemy that has come into sight is shot from where the pair stands.

## The applied roll

Read from every attack roll, not from the log, for a rider with base attack 11 and three shots.

| The animal's ride before | Without the feat | With Mounted Archery |
| --- | --- | --- |
| 3.0 s, 3.2 s | 0 | not run |
| 3.35 s, 5 s | -4 on each shot | -2 on each shot (5 s) |

A crossbow has the same -4, a club none. In real time the ride counts for six seconds, so later shots of the same attack can be free of it. With the difficulty option that lets fallen companions rise after combat, the game raises a total
that is more than 2 below base attack and the shot's own penalty: -4 then costs only 2, and -2 costs 2.

## Proper Flanking 2

`Test-ProperFlankingCoverCompatibility.ps1` passes 129 checks against the installed build (ProperFlanking20 1.0.0.0), with this mod's part absent and present. Only the cover that rider and mount give each other is removed, in one method
(`hasCoverFrom`). Cover from anybody else stays, before and after the partner in either order. Coordinated Shot asks another method and is not touched. The patch order in both load orders is part of the check. This says nothing about other builds.
