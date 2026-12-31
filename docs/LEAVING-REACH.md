# Leaving reach: who provokes when a pair is involved

Remediation II, KI05A, 31 December 2026, unreleased. **Checked offline in the game's own rules only; no game was started.**

## The fault

The game asks once a tick whether two fighters still reach each other, and gives an attack of opportunity when they no longer do. A rider sits ahead of the animal's middle, so an animal that turns on the spot carries its
rider's reach away from a foe. Since 0.3.0 a foe that stood still no longer provoked by that. A foe that moved did, whichever way it went. The [scenarios](evidence/known-issues-2/leaving-reach-scenarios.txt) on released main,
in real time, with 32 combinations each of turning speed, walking speed and distance:

| The foe, while the animal turns | Reach lost, club / spear | Attacks before | Attacks now |
| --- | --- | --- | --- |
| stands | 30 / 30 | 0 / 0 | 0 / 0 |
| walks towards the animal | 23 / 22 | 23 / 22 | 0 / 0 |
| circles the animal | 29 / 29 | 29 / 29 | 0 / 0 |
| walks away | every loss of reach | one each | one each |

Each such attack also cost the rider the reaction, so the real exit that followed was free.

## The rule now

It concerns a seated rider whose animal stands. If the foe would still be in reach had the seat not swung since the last check, its own step did not take it out. Then it provokes only if it is walking away from the
animal, which means that at least a quarter of its step leads outward. In every other case the earlier rule and the game's answer stay. The mod only ever refuses an attack here; it grants none.
The log names the reason: `only the attacker's seat turned away from it`.

Unchanged, and covered by the same scenarios:

- A foe that leaves the rider's reach and the animal's provokes each of them once, and each pays with its own reaction, with one reaction or three, club or spear, in both modes. On foot it is the same for one.
- When the pair rides off, a foe with Combat Reflexes can strike the rider and the animal once each in turns. In real time the game lets a unit that has long fought two strike only the one it aims at.
- With two foes, or with another pair whose animal turns as well, only the foe that walks away provokes, and only the rider it walks away from.

## Limits

- The quarter is a choice. A foe that passes at a flatter angle in the very ticks of the turn gives no attack, unless its own step took it out.
- The other side is as before: a foe gets its attack on a rider whose animal moved, also when the seat's swing did more than the step.
- Proper Flanking 2 adds its minimum reach to both of the game's questions of reach, also to the one asked here. So a foe whose own step crosses that minimum still provokes, and one that the turn alone brings too close does not, unless
  it is walking away. This was read in that mod's code, not played.
- One attack against each of the two partners is the current rule. Allowing one for the pair would be an owner decision.
- The table turns the animal by setting its heading. Which command turns it in a crowd is not covered.
