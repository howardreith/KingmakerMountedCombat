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
| walks away | 32 / 32, in 22 / 22 by its own step | 32 / 32 | 22 / 22 |

Each such attack also cost the rider the reaction, so the real exit that followed was free.

## The rule now

It concerns a seated rider whose animal stands. **The foe provokes when its own step crosses the edge of the rider's reach.** Turn and step happen in the same moment, so both orders are asked:

- Step first, with the seat where it was: does the step lead out of reach?
- Turn first: was the foe still in reach after the turn, and out of it after the step?

If neither is so, the turn alone took the foe out of reach, and there is no attack. Otherwise the earlier rule and the game's answer stay. Reach is the game's own question each time. The mod only ever refuses an attack here; it
grants none. The log names the reason and what the rider had left: `only the attacker's seat turned away from it; reactions left=1`.

The first version of this draft asked instead whether at least a quarter of the step led outward. The review found it wrong both ways, and the scenarios show it: a foe that took 3 cm outwards and stopped, while a turn of 60 degrees
had already lost it, was struck; one that crossed the new edge at a flat angle was not. Ten of the 32 places with a foe walking away were wrong as well, with the club and with the spear.

Unchanged, and covered by the same scenarios:

- A foe that leaves the rider's reach and the animal's provokes each of them once, and each pays with its own reaction, with one reaction or three, club or spear, in both modes. On foot it is the same for one.
- When the pair rides off, a foe with Combat Reflexes can strike the rider and the animal once each in turns. In real time the game lets a unit that has long fought two strike only the one it aims at.
- With two foes, or with another pair whose animal turns as well, only the foe whose own step crosses the edge provokes, and only the rider it leaves. With three reactions, and with the second pair, the refused rider still had a reaction left. In the case with one reaction it had none left
  (`reactions left=0`): that case is a control for a spent reaction, not proof of the refusal.
- A foe that is **ordered** to walk away, by the game's command and movement, provokes each of them once: club and spear, both modes, on foot too, and with the spear also while the animal turns.

The [list for this draft](evidence/known-issues-2/leaving-reach-now.txt) has, in its single cases, for each loss of reach the places before and after the deciding update, the reactions before and after, each attack with hit or miss, and each refusal. The sweeps of 32 places give totals
only, and the pair that rides off gives attacks and payments without the places. No reaction is handed out by the test except in the sweeps of 32 places: the game gives them back itself, in real time when their time is over and in turns at each one's own turn.

## Limits

- A foe that walks away while the animal turns away faster gets off free, if the turn lost it before its step did. That is the rule's own consequence: it was no longer threatened when it left.
- Combat Reflexes is built from the game's own parts with the shipped feat's values, which were [read from the installed game](evidence/known-issues-2/combat-reflexes-contract.txt): Dexterity's bonus is added to the number of
  reactions a round, and the unit may react before its first turn. It was not played in the game.
- The other side is as before: a foe gets its attack on a rider whose animal moved, also when the seat's swing did more than the step.
- Proper Flanking 2 adds its minimum reach to both of the game's questions of reach, also to the one asked here. So a foe whose own step crosses that minimum still provokes, and one that the turn alone brings too close
  does not. This was read in that mod's code, not played.
- One attack against each of the two partners is the current rule. Allowing one for the pair would be an owner decision.
- The table turns the animal by setting its heading. Which command turns it in a crowd is not covered.
