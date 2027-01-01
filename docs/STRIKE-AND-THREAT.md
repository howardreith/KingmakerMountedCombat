# Why a rider can strike an enemy without threatening it

Remediation II, KI04A, 31 December 2026. **No product change.** No game was started for this note.

## What happens

The mod measures an ordered attack of a seated rider from the **animal's** body, with 5 cm to spare. The game measures whom the rider **threatens** from the rider's own seat and own, narrower body. On foot
both are one measure: whoever strikes also threatens. In the saddle the strike reaches farther by the difference of the two bodies, less what the seat is ahead of the animal's centre.

| Animal and rider | Body beyond the rider's | Seat ahead of the centre | Strike beyond threat, enemy ahead | Enemy behind |
|---|---|---|---|---|
| Large Horse, Medium rider | 0.40 m | 0.47 m | None: whom the rider strikes, the rider threatens | 0.87 m |
| Huge Horse, Medium rider | 0.86 m | 0.47 m | **0.40 m** | 1.33 m |
| Huge Horse, Large rider | 0.61 m | 0.47 m | 0.14 m | 1.07 m |
| Medium Riding Dog, Small rider | 0.20 m | 0.08 m | 0.12 m | 0.28 m |
| Large Bear, Medium rider | 0.56 m | 0.15 m | 0.41 m | 0.71 m |
| Large Dog, Elk, Smilodon, Medium rider | 0.56 m | 0.08 to 0.23 m behind | 0.64 to 0.79 m | 0.33 to 0.48 m |
| Large Mammoth, Wolf, Boar, Medium rider | 0.56 m | 0.23 to 0.46 m behind | 0.79 to 1.02 m | 0.10 to 0.33 m |

The last two columns are **calculated** from bodies and seats, without the 5 cm. Bodies and seats come from game runs; the animals were Large at those strikes, the Riding Dog Medium. Game runs show riders who
strike without threatening on each of these animals but the Large Horse; the Large rider on a Huge Horse did not threaten the enemy struck straight ahead. Not measured: a Medium rider on a Huge Horse with the enemy ahead (only straight
behind), Small or dwarf riders on a Huge animal, the Leopard (one Pounce, not counted), and enemies at the side. A pair walks or charges until the weapon reaches, so it usually stops inside that gap.

## How often

The old sample was two misses in three charges and none in twenty ordinary attacks. [Records of earlier game runs](evidence/known-issues-2/rider-threat-by-order.txt) hold the game's own answer. Counted are single
orders of a seated rider with a sword, without Pounces and failed runs; [each is listed](evidence/known-issues-2/rider-threat-orders.txt) with its run and build. Since 0.3.4 the rider threatened the enemy just struck

- on a Large Horse in 27 of 27 orders, on a Huge Horse in 0 of 7,
- on all other animals in 5 of 64,
- in 8 of 25 charges and 24 of 73 ordinary attacks: a matter of which animal was ridden and how it stood, not of charging.

Before 0.3.4 the seat on the Horse varied with the mounting; there it was 339 of 392. The game's rule, with the size of each body at that moment, gives the recorded answer in all 519 orders whose bodies were recorded.
An [earlier count](evidence/known-issues-2/rider-threat-at-strikes.txt) had nine exceptions: those enemies had just been enlarged. These runs were made for other tests and are no sample of ordinary play.

## What it means in play

Such a rider makes no attack of opportunity against that enemy and does not count there as a threat for flanking. Demanding Challenge, the Order of the Cockatrice's bonus for the only one who threatens, and the Order
of the Shroud's reaction ask the same question of the same body, so they do not apply either. The animal threatens by its own reach and reacts.

## Checked offline

`scripts/Test-ChargeScenarios.ps1` runs whole Mounted Charges and ordinary attacks in the game's own rules, in real time and in turns. All 79 cases pass on released main, and
[every measured value](evidence/known-issues-2/charge-reach-scenarios.txt) is printed. Only completed attacks with a die count, bound to actor, target, order and kind; planted wrong ones are refused.

- **Same place, same answer.** Horse, Smilodon and Wolf: a charge, then an ordinary order from the same place, then the same rider on foot with the same gap, weapon and direction. The rider on the Horse threatens every time, on the
  Smilodon and Wolf never, on foot always.
- **The animal beside its rider's strike.** In a charge and in turns it never takes a step for its own attack. It strikes once if its weapon reached at that moment (in a charge up to 5 cm beyond), otherwise it neither strikes nor pays.
- **On an ordinary order in real time the animal rides on.** If its rider's strike landed and its own weapon does not reach yet, it goes on under the same order until it does, then bites. Measured: 0.18 to 1.27 m. With a 10-foot spear
  this takes the rider in to a gap of about half a metre. It costs no movement, as real time has none. This is how the mod is built, not a side effect of the charge.
- **A real provocation after the charge.** The enemy shoots a bow. The rider reacts once on the Horse and not on the Smilodon; the animal once if it threatens.
- **The Cavalier's features after the charge**, with the mod's own handlers. On the Horse, Demanding Challenge lowers the enemy's AC by 2 against the others, the Cockatrice's rider does 4 more damage, and the Shroud's rider answers a hit
  on the animal once with +2. On the Smilodon, and on the Horse without a challenge, none of it happens.

## Verdict and proposal

The threat agrees with the final place under the game's rule, and the mod's own features read that rule. By this epic's default that stays. It is still a disadvantage that a player cannot see. **For the owner to decide:**

1. **Leave it** (as now).
2. **Measure the rider's threat from the animal's body, as the ordered attack is.** Then whoever strikes also threatens, as on foot, and by the tabletop rule the rider is in the animal's whole space. Riders of all animals but the
   Horse would make more attacks of opportunity, also behind them. Recommended, as a change of its own with its own tests.
3. **Stop closer**, so that the seat is near enough. This costs movement, brings the pair into more reaches, and spoils the use of a spear. Not recommended.

## Not shown

- **Physical clicks (KI04A4): incomplete.** The runs and the offline table give the order to a chosen enemy, after the game has decided what the pointer hit. Which enemy a real mouse picks in a crowd was tried neither in real time nor in
  turns, nor while riding away. Blocker: no test here may send real mouse input, so it needs a person at the screen, or a guarded input fixture with an independent record of the click
  ([the conditions](CROWDED-INPUT-EXPERIMENT.md)). In short: a crowd, one enemy partly behind another, one click on the far one, once in real time and once in turns; then the same riding away. Keep the log of that session.
  Until then the owner decides whether this part stays open.
- **The exact Proper Flanking 2 boundary: incomplete.** The [real-time run of December 22](CROWDED-ATTACKS.md) used assigned targets. It showed the corrected attack from the old failing place and a safe turn at 2.38 m; it did not
  retest the boundary at 2.12 m, and nothing was run in turns or while riding away.
- **The features in the game after a charge.** Game runs show Demanding Challenge, Cockatrice and Shroud after ordinary attacks on the Horse only. Offline, the features were put on stand-in characters, not gained by Cavalier levels.
- The threat to the side and behind was measured in the game only straight behind a Huge Horse and Mammoth. By the rule it is shorter than ahead on the Horse, Bear, Leopard and Riding Dog, and longer behind on the others.
