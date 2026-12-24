# Sprint 08C · What must have been seen

The 151 points include 139 for the charter's matrix and 12 for its class and order combinations. The 51 negative controls are included in those totals. Each row starts with the charter's wording. The ledger names any missing evidence. A mapped assertion earns credit only from a qualified observation on the candidate.

A point needs a passing route with **every** named assertion. A failed alternative takes precedence over a pass. `case ...` is a case of that plan. `identity`, `hires`, `steps`
and `arithmetic` are what a plan's reader asserts of every plan. Where a scenario's reader names no assertions, the names are observations, and the last section says which values of the record they
look at. How the evidence itself is judged is in [SPRINT-08C-VERDICT.md](SPRINT-08C-VERDICT.md), section 2.

The [private qualification record](SPRINT-08C-QUALIFICATION.md) reports what was shown on the reviewed build. Its two ownership writers and four cold runs passed. The route descriptions below specify the evidence required for each point.

## Q01 · creation

> **Setup.** Create human base Sword and halfling Gendarme Paw. Recruit the other as mercenary. Inspect the pet level-up screen, switch Paw to another order and back in preview, then commit.
>
> **Must be seen.** One class and legal order, one correct pet, correct skills, no illegal animal class or orphan. Illegal race and occupied pet give a clear explanation.

- **Q01.sword** (base Sword): a human Sword with his Horse, from the public class list.
  - `cavalier-public-create`: the human Sword
- **Q01.paw** (Gendarme Paw): a halfling Gendarme of the Paw with one Riding Dog.
  - `cavalier-public-create`: the halfling Gendarme of the Paw
- **Q01.skills**: the class skills of both, by name, on their own sheets.
  - `cavalier-public-create` verifies the exact class skills on both sheets at creation and save, including the Paw after leveling. The new creation also compares the native grant counts for all eleven skills to those names. The human check still covers presentation.
  - step M1: the skills of both
- **Q01.hire**: the other one recruited in the same campaign through the game's own hiring.
  - step M1: the other one hired
- **Q01.window**: the native level-up window of a hire lists the class once and takes it.
  - `cavalier-public-cold`: the class rows of the native window, opened for the loaded human's next level on the full mod list. It must open on its rows by itself. A blank window or a click on the Class tab is not shown.
- **Q01.petscreen** (negative control): on the animal's own level-up screen the Cavalier cannot be chosen.
  - step M1: the animal cannot take the Cavalier
- **Q01.switch** (Gendarme Paw): the order changed and changed back in the preview, every state whole, then committed.
  - `cavalier-public-create`: the order changed and changed back
- **Q01.orphan** (negative control, Gendarme Paw): no second animal, of either order, is left in the world or the party after the change and the commit.
  - `cavalier-public-create`: no second animal
- **Q01.race** (negative control, base Paw): a human is refused the Paw with a reason.
  - `cavalier-public-create`: the human refused the Paw with a reason
- **Q01.occupied** (negative control): the refusal of an occupied or unsuitable companion says why.
  - step M1: the occupied pet explained

## Q02 · companion

> **Setup.** Advance an existing supported companion before and after Cavalier, try existing incompatible pet, Paladin bond and a level 20 save. Travel from world map into an encounter.
>
> **Must be seen.** One owner, correct effective rank and pair after cold load, no duplicate advancement, no regression in normal remount or prepared actions.

- **Q02.before** (base Paw): a companion from before the Cavalier level goes on as the same animal at the joint rank.
  - `cavalier-isolated-paladin`: the older companion goes on
- **Q02.after** (base): a companion class taken after Cavalier raises the same animal.
  - Run `plan/bond-after` and require the following observations.
    - case Q02.after Paladin levels advance the Cavalier's original Horse once at the joint rank
- **Q02.duplicate** (negative control): a second settlement adds nothing.
  - `cavalier-isolated-paladin`: a second settlement adds nothing
- **Q02.unsuitable** (negative control, base Paw): an unsuitable companion is refused, and the cancelled preview leaves the Paladin's bond as it was.
  - `cavalier-isolated-paladin`: the unsuitable companion refused
- **Q02.cold**: owners, animals and ranks after a cold load, and the next level raises the rank.
  - `cavalier-public-cold`: both pairs after a cold load; the next level after a cold load
- **Q02.twenty**: a level 20 pair after a cold load.
  - **Pending.** The mark/reload assertion `mounted at cap` requires the same level 20 rider, animal, native ownership, pair ID, generation and seat after mark-save.
- **Q02.travel**: a mounted pair from the world map into an encounter.
  - step M2: the pair in the encounter
- **Q02.remount**: dismounted and mounted again after the arrival.
  - step M2: dismounted and mounted again
- **Q02.prepared**: the actions the pair had prepared are still its own after the arrival.
  - step M2: the prepared actions

## Q03 · marks

> **Setup.** Two riders mark one foe near a third attacker. Move out of reach, drop one caster, end combat and rest. Use a bystander and an unmounted Cavalier.
>
> **Must be seen.** Separate marks and daily counts, L12 AC delta follows threat. No bonus for pet or bystander and no stale penalty.

- **Q03.two** (real time): two riders mark one foe, each with his own mark, use and damage.
  - plan `marks-l12`: case Q03 two riders, each on his own horse, mark one foe, each with his own mark, one daily use and the swift action alone; case Q03 each adds 12 damage against the shared mark, the Sword's rider 4 to his attacks, and neither has anything of the other's
- **Q03.threat** (real time): the penalty goes and comes with the threat of the casters who stand.
  - plan `marks-l12`: case Q03 with both marks and both casters near, a third attacker meets one penalty of 2 and gains nothing else, and before the challenges none; case Q03 the penalty follows threat: the caster on foot keeps it alone, with him fallen and the other out of reach it is gone, and it returns with the other's return
- **Q03.rest** (real time): no use comes back with a fall, all of them with a rest.
  - plan `marks-l12`: case Q03 the fallen caster's mark stays to the end of the fight, and no use comes back with the fall or with that end; case Q03 after a rest the uses are full, and against the next foe no bonus or penalty of the old marks is left
- **Q03.pet** (negative control, real time): the caster's own mount has none of his damage.
  - plan `marks-l12`: case Q03 on foot his mark and its damage stay and his riding bonus goes, and his own horse has nothing of either
- **Q03.bystander** (negative control, real time): a third attacker has nothing of the casters' damage, and meets only the one penalty of the armor class.
  - plan `marks-l12`: case Q03 with both marks and both casters near, a third attacker meets one penalty of 2 and gains nothing else, and before the challenges none
- **Q03.foot** (real time): on foot his mark and its damage stay.
  - plan `marks-l12`: case Q03 on foot his mark and its damage stay and his riding bonus goes, and his own horse has nothing of either
- **Q03.stale** (negative control, real time): nothing of the old marks after the fight and the rest.
  - plan `marks-l12`: case Q03 after a rest the uses are full, and against the next foe no bonus or penalty of the old marks is left
- **Q03.turns** (turn-based): the same marks in turn-based combat.
  - plan `marks-l12`: case Q03 in turn-based combat the penalty comes with the first mark for everybody but its caster, and once with both

## Q04 · charge

> **Setup.** L2/3 and 11 charge, cancel, miss, follow with Pounce and interrupt with an AoO. Run TB both initiative orders, RT and an ordinary rider control.
>
> **Must be seen.** One spend and travel, one eligible strike, no extra threat range, Trip or Bull Rush on any later hit. Original controls unchanged.

- **Q04.two** (negative control, base, real time): at level 2 the charge has nothing of the Cavalier's.
  - `cavalier-strike-low`: a delivered charge at level 2
- **Q04.three** (base, real time): at level 3 one order, one journey of the mount and one strike, the rider's, with the benefit.
  - `cavalier-strike-base`: a delivered charge at level 3
  - plan `charge-tb`: case Q04 at 3 the first strike of a delivered charge has the feature's 2 over the stock 2, the native threat range and no maneuver; case Q04 each charge is one admission, one ability that pays the whole full-round action, one order that pays nothing, and one ride of the mount with the rider on it
- **Q04.eleven** (base, real time): at level 11 the doubled threat range and one maneuver of the charge strike.
  - plan `mighty-l11`: case C04A-1 level 11 doubles it for the charge strike; case C04A-2 Trip knocks a legal target down once; case C04A-2 Bull Rush pushes the target, moves nobody else and returns no action
  - plan `charge-tb`: case Q04 at 11 a charge with Pounce is one command of three complete swings; only the first has the doubled threat range, the feature's bonus and the trip, and each total is the ordinary one with its own terms
- **Q04.cancel** (negative control, real time): a stopped charge strikes nobody and leaves nothing behind.
  - `cavalier-strike-stop`: a stopped charge
- **Q04.miss** (negative control, base, real time): a miss attempts no maneuver.
  - plan `mighty-l11`: case C04A-2 a miss attempts nothing
- **Q04.pounce** (real time): in the full attack of a Pounce only the first strike is the charge's.
  - `cavalier-strike-pounce`: a Pounce after the charge strike
  - plan `charge-tb`: case Q04 at 11 a charge with Pounce is one command of three complete swings; only the first has the doubled threat range, the feature's bonus and the trip, and each total is the ordinary one with its own terms
- **Q04.later** (negative control, base, real time): an ordinary attack of the same rider later keeps its range and attempts nothing.
  - plan `mighty-l11`: case C04A-1 an ordinary attack of the same rider keeps its range and attempts nothing
- **Q04.follow** (negative control, real time): at level 11 the further strikes of a Pounce have no wider range, trip or bull rush.
  - plan `charge-tb`: case Q04 at 11 a charge with Pounce is one command of three complete swings; only the first has the doubled threat range, the feature's bonus and the trip, and each total is the ordinary one with its own terms
- **Q04.aoo** (real time): an opportunity attack on the charge, which then goes on or ends by its own rules.
  - plan `charge-tb`: case Q04 a hostile whose reach the pair leaves makes one opportunity attack for it, and the charge still ends in its one strike
- **Q04.rider** (turn-based): turn-based, the rider first in initiative.
  - `cavalier-strike-rider`: the rider first in initiative
  - plan `charge-tb`: case Q04 in turn-based combat, with the rider first in initiative, the charge takes his whole turn and leaves the mount its standard action for its own one attack; case Q04 each charge is one admission, one ability that pays the whole full-round action, one order that pays nothing, and one ride of the mount with the rider on it
- **Q04.mount** (turn-based): turn-based, the mount first in initiative.
  - `cavalier-strike-horse`: the mount first in initiative
  - plan `charge-tb`: case Q04 with the mount first in initiative it is the same one charge in the rider's turn; case Q04 each charge is one admission, one ability that pays the whole full-round action, one order that pays nothing, and one ride of the mount with the rider on it
- **Q04.ordinary** (negative control, real time): an ordinary rider's charge on a Cavalier's mark is the game's own.
  - `cavalier-strike-ranger`: an ordinary rider

## Q05 · capstones

> **Setup.** L20 base and Gendarme Sword, ordinary weapon and longspear, confirmed and failed threats, precision and energy. Include a rider with a non-Sword order.
>
> **Must be seen.** Pre/post-defense packet breakdown matches 04. Only base can stun or stagger. Sword contribution occurs once.

- **Q05.ordinary** (base Sword, real time): the base capstone with the ordinary weapon: hit, confirmed and failed threat, with precision and energy.
  - plan `supreme-l20`: case C04B-1 a hit doubles the weapon's own damage, precision and energy once; case C04B-1 a confirmed critical multiplies it by 3; case C04B-1 an unconfirmed threat stays at 2; arithmetic
- **Q05.longspear** (base Sword, real time): the base capstone with the longspear: hit and critical.
  - plan `supreme-l20`: case C04B-1 a longspear hit triples; case C04B-1 a longspear critical multiplies by 5; arithmetic
- **Q05.defense** (base Sword, real time): the packets of a base capstone strike before and after damage reduction.
  - Run `plan/capstone-defense` and require the following observations.
    - case Q05 the Sword rider has Supreme Charge and adds Mounted Mastery once on an exposed target
    - case Q05 identical physical, fire and precision rolls lose five physical damage once against DR 5/bludgeoning
    - arithmetic
- **Q05.gordinary** (Gendarme, real time): the Gendarme's capstone with the ordinary weapon: hit, confirmed and failed threat, with precision and energy.
  - plan `gendarme-l20`: case C04C-3 a hit triples the weapon's own damage, precision and energy once; case C04C-3 a confirmed critical multiplies it by 4 and rolls the weapon dice once more; case C04C-3 an unconfirmed threat stays at 3; arithmetic
- **Q05.glongspear** (Gendarme, real time): the Gendarme's capstone with the longspear: hit and critical.
  - plan `gendarme-l20`: case C04C-3 a longspear hit quadruples; case C04C-3 a longspear critical multiplies by 6 and rolls the weapon dice once more; arithmetic
- **Q05.stun** (base, real time): a confirmed base critical stuns on a failed save and staggers on a passed one.
  - plan `supreme-l20`: case C04B-2 a failed save stuns for the rolled rounds; case C04B-2 a passed save staggers for the rolled rounds; case C04B-2 only a confirmed critical is resisted
- **Q05.nostun** (negative control, Gendarme, real time): no strike of a Gendarme stuns or staggers.
  - plan `gendarme-l20`: case C04C-3 no strike stuns, staggers or asks for a save
  - plan `orders-gendarme`: case Q05 a longspear hit without a mark multiplies by 4 with the mount's Strength in it and no more dice, and neither charge stuns or asks for a save
- **Q05.once** (base Sword, real time): the Sword's own part once under Supreme Charge.
  - plan `sword-l20`: case Q05 at 20 Supreme Charge multiplies the same terms once
- **Q05.gonce** (Gendarme Sword, real time): a Gendarme of the Sword: the order's own part once, in a critical with the ordinary weapon and in a hit with the longspear.
  - plan `orders-gendarme`: case Q05 a confirmed critical charge on his mark multiplies weapon, challenge and the mount's Strength together by 4 and rolls the weapon dice once more; case Q05 a longspear hit without a mark multiplies by 4 with the mount's Strength in it and no more dice, and neither charge stuns or asks for a save; arithmetic
- **Q05.gpackets** (Gendarme Sword, real time): a Gendarme of the Sword: an unconfirmed threat, and a strike with precision and energy damage beside the order's own part.
  - Run `plan/capstone-gpackets` and require the following observations.
    - case Q05 an unconfirmed Sword Gendarme threat triples weapon and Mounted Mastery with fire and precision once
    - case Q05 a confirmed Sword Gendarme critical counts the weapon four times and adds one extra die without a save or stun
    - arithmetic
- **Q05.other** (negative control, any order but Sword, real time): a capstone strike of a rider without the Sword has nothing of its part.
  - plan `gendarme-l20`: case C04C-3 a hit triples the weapon's own damage, precision and energy once; arithmetic
- **Q05.turns** (turn-based): a capstone charge in turn-based combat.
  - plan `charge-tb`: case Q05 in turn-based combat a critical capstone charge multiplies by 3, asks for a Will save against 10 and his base attack, and really stuns for the rounds it rolled

## Q06 · Lion, shares

> **Setup.** Base Lion shares a feat with another trained ally and untrained pet. Add Gendarme Lion. Cross 30/60 ft and adjacency, overlap calls, expire and retrain.
>
> **Must be seen.** Permanent feats and other sources survive. Native descriptor results, costs and durations match 03 and 05. Gendarme lacks the share command.

- **Q06.share** (base Lion, real time): a Lion's shared feat on an ally who has it himself and on an untrained animal.
  - plan `lion-share`: case Q06 his share costs one use and reaches every ally within 30 feet, the trained one at the edge and untrained horses, for 5 rounds, and not the one beyond; case Q06 when the last share ends the horses lose the feat, and the trained ally and the cavalier keep their own
- **Q06.survive** (negative control, real time): the end of one share leaves the permanent feat and the other source.
  - `cavalier-tactician-share`: share permanent owner; share second keeps first; share expiries; share recipient expiries
  - plan `lion-share`: case Q06 a second cavalier's share of the same feat stands beside the first, and his one use spent he cannot share again; case Q06 when the shorter share ends a horse keeps the feat by the other one and the late ally loses it; case Q06 when the last share ends the horses lose the feat, and the trained ally and the cavalier keep their own
- **Q06.thirty** (negative control, real time): the share reaches inside 30 feet and not outside.
  - plan `lion-share`: case Q06 his share costs one use and reaches every ally within 30 feet, the trained one at the edge and untrained horses, for 5 rounds, and not the one beyond; case Q06 who leaves the 30 feet keeps the share, and who comes in afterwards has nothing of it
- **Q06.sixty** (negative control, base Lion, real time): Lion's Call reaches just inside 60 feet and not just outside.
  - Run `plan/lion-edge` and require the following observations.
    - case Q06 Lion's Call reaches the visible ally just inside 60 feet and leaves the visible ally just outside untouched
- **Q06.adjacent** (base Lion, real time): Shield of the Liege beside him and away.
  - plan `lion-shield`: case C05B-3 an adjacent ally has 3 more armor class and a distant one has not; case C05B-3 a stronger real shield keeps its own value
- **Q06.call** (base Lion, real time): each Lion's Call alone and both together, and the shorter one ends alone.
  - plan `lion-call`: case C05B-1 each Lion's Call reaches every ally in its range and sight once, and no enemy, for a round per level; case C05B-1 each Lion's call alone gives his own Charisma and the better of two dice to a save that could frighten; case C05B-1 under both calls such a save has the greater Charisma once and still two dice, and the shorter call ends alone
- **Q06.other** (negative control, base Lion, real time): a save that cannot frighten, or an ally who cannot be frightened, rolls one die.
  - plan `lion-call`: case C05B-1 a fear save that cannot frighten gets the bonus and one die; case C05B-1 an ally who cannot be frightened rolls one die
- **Q06.turns** (base Lion, turn-based): the call's cost and duration and the end of For the King in turn-based combat.
  - plan `lion-call`: case C05B-1 the call costs a standard action and lasts in turn-based combat; case C05B-2 For the King ends at the start of the Lion's next turn
- **Q06.expire** (real time): a share ends at its own time for everyone who has it.
  - `cavalier-tactician-life`: life expiry time; life expiry recipients
  - plan `lion-share`: case Q06 when the shorter share ends a horse keeps the feat by the other one and the late ally loses it; case Q06 when the last share ends the horses lose the feat, and the trained ally and the cavalier keep their own
- **Q06.retrain** (negative control, real time): a retraining ends his shares and leaves what others gave.
  - `cavalier-tactician-life`: life respec revoke; life respec own share; life respec facts
- **Q06.banner** (real time): the Banner's own morale bonuses on fear saves and charges, and of two Banners the higher one, beside nothing of Lion's Call.
  - `cavalier-banner-aura`: P1 values; P2 max morale; P3 restored once
- **Q06.bannerrange** (negative control, real time): the Banner reaches a unit just inside 60 feet and not one just outside, and nobody beyond it.
  - `cavalier-banner-aura`: placement P1; edges straddle; main outside
- **Q06.gendarme** (negative control, Gendarme Lion): a Gendarme of the Lion has no share command.
  - plan `gendarme-l20`: case C04C-1 the Gendarme path holds Transfixing Charge alone, from level 20, and no Tactician
  - plan `lion-share`: case Q06 retrained as a Gendarme of the Lion the second has no share command and no Tactician

## Q07 · Cockatrice

> **Setup.** Base and Gendarme Cockatrice. Pet and third-party threat, demoralize, critical from another actor, Outflank or Seize, exhausted AoOs, Triumph.
>
> **Must be seen.** Sole-threat exception applies only to own mount. No duplicated retaliation, critical loop or bypassed immunity.

- **Q07.alone** (base Cockatrice, real time): the bonus of the only threat with the mount he rides beside the foe, and none beside the same animal unridden.
  - plan `cockatrice-l8`: case C05C-1 alone with the mount he rides, or on foot with his mount away, he has the damage bonus, and beside the unridden mount he has not
- **Q07.third** (negative control, base Cockatrice, real time): a third party who threatens ends the bonus, and one who only stands near does not.
  - plan `cockatrice-l8`: case C05C-1 a threatening ally ends it and a near one that does not threaten does not
- **Q07.demoralize** (base Cockatrice, real time): Braggart's display, a standard action that asks for no weapon or earlier feat, and the bonus against the demoralized foe.
  - plan `cockatrice-l8`: case C05C-1 he has the Dazzling Display feat and the free display, which gives 2 on melee attacks against the demoralized foe and not against one shaken otherwise
- **Q07.glory** (base Cockatrice, real time): one answer, paid with one opportunity, to an ally's critical hit.
  - plan `cockatrice-l8`: case C05C-2 an ally's confirmed critical gives one opportunity attack and spends it
- **Q07.once** (negative control, base Cockatrice, real time): two critical hits are answered once each, and nobody makes another.
  - plan `cockatrice-l8`: case C05C-2 two criticals close together are each answered once and spend two; case C05C-2 the rider has no other opportunity attack in the whole run and nobody else of the party has one
- **Q07.native** (negative control, Cockatrice, real time): one answer where Outflank or Seize the Moment answers the same critical hit.
  - plan `orders-gendarme`: case Q07 an ally's critical hit for which Outflank gives another holder an attack gives him one, Steal Glory's, and spends one
- **Q07.loop** (negative control, Cockatrice, real time): his own critical hit on an opportunity attack gives him no further one, with opportunities left.
  - plan `orders-gendarme`: case Q07 his own critical hit on an opportunity attack gives him no second one, with opportunities left
- **Q07.recursion** (negative control, Cockatrice, real time): Steal Glory never answers the critical hit of another Steal Glory. A native teamwork feat that earns its own attack for that hit still gives it, once and for one opportunity.
  - plan `glory-pair`: case Q07 without a teamwork feat an ally's critical hit gives each of the two one answer, and the critical hit of one answer gives the other nothing; case Q07 then the critical hit of each answer gives the other one more attack for one more opportunity, and nobody anything after that
- **Q07.spent** (negative control, base Cockatrice, real time): no answer without an opportunity left.
  - plan `cockatrice-l8`: case C05C-2 without an opportunity left there is none
- **Q07.immune** (negative control, Cockatrice, real time): a foe immune to opportunity attacks is not answered, and nothing is paid.
  - plan `orders-gendarme`: case Q07 an ally's critical hit on a foe immune to opportunity attacks gives him none and costs nothing
- **Q07.critimmune** (negative control, Cockatrice, real time): Moment of Triumph confirms nothing against a foe immune to critical hits.
  - Run `plan/cockatrice-immune` and require the following observations.
    - case Q07 Moment of Triumph confirms the matched ordinary threat but never bypasses native critical immunity
- **Q07.triumph** (base Cockatrice, real time): Moment of Triumph: its bonuses, its confirmed threat, once a day.
  - plan `cockatrice-l15`: case C05C-3 in real time the moment costs no movement or other action; case C05C-3 it adds Charisma to his attack and damage rolls and on the sheet to saves, armor class and Persuasion; case C05C-3 it confirms his threat without a roll; case C05C-3 a second use is refused and a rest returns it
- **Q07.turns** (base Cockatrice, turn-based): one answer in an ally's turn.
  - plan `cockatrice-l15`: case C05C-2 Steal Glory answers in an ally's turn
- **Q07.gendarme** (Gendarme Cockatrice, real time): a Gendarme of the order has the same bonus and one answer.
  - plan `orders-gendarme`: case Q07 the Gendarme of the Cockatrice adds 8 of the challenge and 3 of the only threat to his damage; case Q07 an ally's critical hit for which Outflank gives another holder an attack gives him one, Steal Glory's, and spends one

## Q08 · Shroud

> **Setup.** Base and Gendarme Shroud. Undead with DR, living target, adjacent ally, marked undead hit and critical threat.
>
> **Must be seen.** DR and deflection limited to relevant packets and rolls, no duplicate deflection. Legitimate AoO only.

- **Q08.base** (base Shroud, real time): attack and deflection against the marked undead, and the reduction it no longer has against him alone.
  - plan `shroud-l15`: case C06A-1 he has 4 on attacks against the marked undead inside the minute, and none against an unmarked undead, a marked living foe or after the minute; case C06A-1 Spiritual Shield adds 4 deflection against the marked undead, still after the minute, and none against an unmarked undead or a marked living foe; case C06A-2 damage reduction holds before the challenge and for another fighter, and is ignored against the marked undead
- **Q08.living** (negative control, base Shroud, real time): a marked living foe and an unmarked undead keep their reduction.
  - plan `shroud-l15`: case C06A-2 against an unmarked undead his own alignment overcomes the reduction that good overcomes and no other, and a marked living foe keeps all of it; case C06A-1 he has 4 on attacks against the marked undead inside the minute, and none against an unmarked undead, a marked living foe or after the minute
- **Q08.hit** (base Shroud, real time): a hit of the marked undead gives one paid opportunity attack.
  - plan `shroud-l15`: case C06A-3 a melee hit of the marked undead on him gives one opportunity attack with 2 on its roll and spends his opportunity
- **Q08.ally** (base Shroud, real time): a hit on an ally beside him gives one, on a distant one none.
  - plan `shroud-l15`: case C06A-3 a hit on an adjacent ally gives one too, and a hit on an ally who stands away gives none
- **Q08.critical** (negative control, base Shroud, real time): his deflection counts once on a roll to confirm.
  - plan `shroud-l15`: case C06A-3 his deflection counts once on a roll to confirm against him, and an ally has none
- **Q08.spent** (negative control, base Shroud, real time): none without an opportunity left, and no other in the whole run.
  - plan `shroud-l15`: case C06A-3 with his opportunity spent there is none, and that ordinary opportunity attack has no bonus; case C06A-3 neither he nor another of the party makes another opportunity attack in the whole run
- **Q08.gendarme** (Gendarme Shroud, real time): a Gendarme's attack bonus, deflection and damage against his own marked undead.
  - plan `shroud-l15`: case Q08 a Gendarme of the order has the same attack bonus, deflection and damage against his own marked undead
- **Q08.turns** (base Shroud, turn-based): Stand Against Darkness in the undead's own turn, beside the bonuses of the mark.
  - plan `marks-l12`: case Q08 in turn-based combat the Shroud cavalier has his attack bonus, his deflection, once on the confirmation too, and no damage reduction against him with the mark, and none of it before; case Q08 in the undead's turn its hit on him gives him one opportunity attack, and the challenge's higher morale bonus covers the 2 on its roll

## Q09 · Paw

> **Setup.** Base and Gendarme Paw, threat changes, all Ward saves, simultaneous defenses, dog maneuver, size gap 1/2, crit and respec.
>
> **Must be seen.** Dog AC, recipient reroll and swift debt, bonus feat, maneuver and critical contribution all attributed to the correct unit.

- **Q09.dog** (Gendarme Paw, real time): the dog's dodge with its threat on the mark and without it.
  - plan `paw-l15`: case C06B-1 the ridden dog has 4 dodge against every attacker while it threatens the mark, and none while the mark is out of its reach
- **Q09.wards** (Gendarme Paw, real time): each of the three wards rerolls one failed save of its kind, for him and for an ally, and the second die counts.
  - plan `paw-l15`: case C06B-2 each of the three wards rerolls the first failed save of its kind once at 4 more, for him and for an ally; case C06B-2 the second die counts even if it is worse, and the spell takes effect once; case C06B-2 each ward is a standard action and one daily use, and reaches him and every ally within 30 feet for a minute
- **Q09.debt** (Gendarme Paw, real time): the recipient pays with his immediate action, and can answer again later.
  - plan `paw-l15`: case C06B-3 the reroll costs the recipient an immediate action, and a second failed save within six seconds is not answered and costs nothing; case C06B-3 six seconds later the next ward answers again
- **Q09.turns** (base Paw, turn-based): the wards in a hostile's turn and the swift action owed in the next one.
  - plan `paw-turns`: case C06B-2 in a hostile's turn each ward rerolls the first failed save of its kind once at 4 more, for him and for an ally; case C06B-3 the immediate action is owed at once, and while it is owed a second failed save is not answered; case C06B-3 the debt is paid with the swift action of the next turn, once, and the next ward can answer after it
- **Q09.defenses** (negative control, Paw, turn-based): a ward and Mounted Combat's own defense wanted in one round, in either order: the first one answers, the other does not, and one immediate action is paid.
  - plan `paw-reaction`: case Q09 a hit on the dog is checked first and negated, and his failed save afterwards keeps its one die, takes effect and leaves him the same ward; case Q09 the failed save comes first and that ward answers it, and a hit on the dog afterwards stands, refused for the action already owed and for nothing else; case Q09 nothing is paid when he reacts, and each debt is paid once with the swift action of his next turn alone, the dog paying nothing
- **Q09.trip** (Gendarme Paw, real time): the dog's tripping bite has Canine Ferocity.
  - plan `paw-l15`: case C06B-4 the dog's tripping bite has 4 more from Canine Ferocity and succeeds with a die that fails without it
- **Q09.notrip** (negative control, Gendarme Paw, real time): the rider's own maneuver has no part of it.
  - plan `paw-l15`: case C06B-4 the rider's own Mighty Charge trip has no part of it
- **Q09.feat** (Gendarme Paw): the bonus mounted feat is his.
  - plan `paw-l15`: case C06B-4 he has the bonus mounted feat
- **Q09.size** (Gendarme Paw, real time): Giant Slayer against the mark two sizes larger, multiplied by a critical hit, and nothing at one size.
  - plan `paw-l15`: case C06B-4 Giant Slayer adds 7 against his mark once it is two sizes larger than he, multiplied by a critical hit, and nothing against a Medium mark or another large foe
- **Q09.respec** (base Paw, real time): retrained into the base Cavalier with a new dog; a ward of before answers no more.
  - plan `paw-base`: case Q09 the retraining keeps the order and its abilities, takes the Gendarme away and brings another Riding Dog; case C06B-2 a ward of the Gendarme's grant no longer answers after the retraining, and costs nothing
- **Q09.base** (base Paw, real time): the base Cavalier's own ward and his dog's dodge and trip.
  - plan `paw-base`: case C06B-2 the base Cavalier's own ward answers once the ally agrees again, at 4 more and for his immediate action; case C06B-1 the new dog has 4 dodge while it threatens the mark; case C06B-4 the new dog's tripping bite has Canine Ferocity, and the base Cavalier has Giant Slayer

## Q10 · Flame

> **Setup.** Base and Gendarme Flame. Initiative 10/11, independent vs shared kill, third chain, expiring offer, demoralization, terrain and obstruction.
>
> **Must be seen.** No free swift or second activation. L5 totals match 07. No auto-target or lasting penalty. Barriers remain effective.

- **Q10.initiative** (base Flame, real time): Foolhardy Rush on a natural 11, and not on a natural 10 with the higher total.
  - plan `flame-l15`: case C07B-1 a natural 11 gives the Rush and a natural 10 with a higher total does not
- **Q10.kill** (negative control, base Flame, real time): on a shared mark only the one who brought it down is offered the next, and a kill by an ally or his mount offers nothing.
  - plan `flame-kills`: case C07A-3 on a mark two cavaliers of the order share only the one who brought it down is offered the next foe, which both could have been; case C07A-3 a kill of his mark by an ally or by his own mount offers nothing, though another foe could have been offered
- **Q10.chain** (base Flame, real time): the opener and three continuations with their damage and armor class.
  - plan `flame-l5`: case C07A-2 the opener's blow and those of three continuations do 5, 7, 9 and 11 more damage to the mark than a blow at a foe without one; case C07A-2 at the third continuation his armor class is 6 lower against the mark and 8 lower against another foe, whom his blow hurts no more than before
- **Q10.swift** (negative control, base Flame, real time): every continuation costs its swift action.
  - plan `flame-l5`: case C07A-2 the opener costs one daily use, a continuation none, and each one swift action and nothing else
- **Q10.again** (negative control, Gendarme Flame, turn-based): no second Rush and no second Blaze of Glory in one fight.
  - plan `flame-pair`: case Q10 the Rush comes once: in the next turn no move has it and no roll gives it again; case Q10 Blaze of Glory takes the standard action and the fight's one use, and a second use with the action free is refused
- **Q10.oneturn** (negative control, Gendarme Flame, turn-based): in a fight with the Rush, Blaze of Glory and the charge the pair has one turn a round and the mount none of its own.
  - plan `flame-pair`: case Q10 the pair has one turn a round in the whole fight, his, and the mount none of its own
- **Q10.activation** (negative control, base Flame, turn-based): neither a continuation nor Daunting Success gives the pair a second turn in the round.
  - plan `flame-turns`: case Q10 the mounted pair has one rider turn per round through Daunting Success, the continuation and their next turn
- **Q10.expire** (negative control, base Flame, real time): an offer he does not use goes to nobody and runs out.
  - plan `flame-kills`: case C07A-1 an offer he does not use runs out after six seconds of game time, a pause costs it nothing, and the ability is refused then
- **Q10.lasting** (negative control, base Flame, real time): after the kill the bonus and the penalty are gone, and a paid Challenge starts without them.
  - plan `flame-l5`: case C07A-3 while the next offer stands his armor class and his damage are as before the first Challenge; case C07A-3 a paid Challenge ends that offer and starts again at 5 damage and without a penalty
- **Q10.demoralize** (base Flame, real time): Daunting Success once for a swift action, and nothing with its preference off.
  - plan `flame-l15`: case C07B-2 with it on a critical demoralizes both foes once for one swift action and the fight's one use; case C07B-2 with the preference off a critical demoralizes nobody and costs nothing
- **Q10.terrain** (base Flame, real time): a mounted charge through difficult terrain with Blaze of Glory and without.
  - plan `flame-blaze`: case C07B-3 in difficult terrain a mounted charge without it has half its range and runs half as fast, and with it has all of both
- **Q10.obstruction** (negative control, Flame): a creature where the charge would end refuses it under Blaze of Glory, and it costs nothing.
  - plan `flame-pair`: case Q10 a creature on the landing point stops the mounted charge with Blaze of Glory and without it, and costs him nothing
- **Q10.barrier** (negative control, Flame): a wall in the way still refuses the charge under Blaze of Glory.
  - Run `plan/flame-barrier` and require the following observations.
    - case Q10 a native barrier blocks a mounted charge under Blaze of Glory while the same foe on a clear line is chargeable
- **Q10.turns** (base Flame, turn-based): offer, continuation and Daunting Success in turn-based combat.
  - plan `flame-turns`: case C07A-1 he uses that offer in his very next turn for that turn's swift action, nothing of it is left, and the chain counts one; case C07A-1 mounted, an unused offer stands through the others' turns and all of his next turn, and is gone when the very next turn begins; case C07B-2 his critical that fells the mark demoralizes the standing foe once for that turn's swift action, and the offer stands beside it; case C07B-2 a critical off his turn demoralizes both foes, and his next turn starts without its swift action
- **Q10.rushturns** (Flame, turn-based): the Rush and the charge through difficult terrain in turn-based combat.
  - plan `flame-pair`: case Q10 a natural 11 gives the mount 10 feet for its first move of his first turn; its second move in that turn has not; case Q10 in the same turn, with the point free, the charge goes through the difficult terrain at the mount's whole range
- **Q10.gendarme** (Gendarme Flame, turn-based): a Gendarme of the Flame with the Rush, Blaze of Glory and the charge under it.
  - plan `flame-pair`: case C12 the hire is a Gendarme of the Flame without Tactician; case Q10 a natural 11 gives the mount 10 feet for its first move of his first turn; its second move in that turn has not; case Q10 Blaze of Glory takes the standard action and the fight's one use, and a second use with the action free is refused

## Q11 · saves, removal

> **Setup.** Cold-start pre-Cavalier KMC save. On a disposable new save restore spent uses, feats, pet, mount, preference, timed effect and a pending mark where permitted. Respec, bench, transfer, recover and try removal.
>
> **Must be seen.** Existing content unchanged. No duplicated use, missing reference, drift, leaked fact or unsafe uninstall. Use the actual teardown and cold-load path.

- **Q11.older**: a save of an earlier build, from before any Cavalier, loads as it was.
  - `cavalier-public-pre`: a save of an earlier build
  - step M3: the older campaign as it was
- **Q11.oldpair** (negative control): a mounted pair of that older build is the same pair after the load.
  - step M3: the older pair as it was
- **Q11.feats**: every feature and every choice of a new save, the game's own and the mod's, with its level and rank, is there after a cold start.
  - `cavalier-public-cold`: nothing lost over the load
  - `cavalier-own-cold`, after plan `own-save` has passed with all its cases: persistence; continuity
- **Q11.parameter**: what a chosen feat was chosen for, for example the weapon of Weapon Focus, is the same after a cold start.
  - `cavalier-own-cold` requires persistence and the weapon parameter. Check the level 15 Lion's Weapon Focus against the committed character sheet, the Manual write and all four cold samples. Both modes on each profile must agree with their own producer.
- **Q11.bond**: order, bond and animal of a new save after a cold start.
  - `cavalier-public-cold`: both pairs after a cold load
- **Q11.uses**: spent uses stay spent.
  - `cavalier-own-cold`, after plan `own-save` has passed with all its cases: lineage; persistence
- **Q11.mount**: the mounted pair and its preferences come back.
  - `cavalier-own-cold`, after plan `own-save` has passed with all its cases: persistence; pair
- **Q11.timed**: a running effect comes back with the time it had left, and ends at that time.
  - `cavalier-own-cold`, after plan `own-save` has passed with all its cases: persistence; ends
- **Q11.mark**: a pending mark restored; or the game's refusal to save kept, with the nearest legal save and the serializer tested apart.
  - **Pending.** The mark/reload assertion `restored paid sources` follows mark-save through a fresh process. Check two distinct paid sources on one durable foe, remaining uses, native damage and AC terms, replacement refusal and exactly one closure each. If the game refuses the write, preserve its reason and the nearest legal save alongside the separate serializer results.
- **Q11.peace**: a Challenge paid before any fight comes back with its use still spent, goes into the fight that follows and ends with it.
  - **Pending.** The peace/reload assertion `marks paid at peace` follows peace-mark through a fresh process. Both marks, both spent uses and the mounted pair are there after the load while nobody fights. The fight then starts by the game itself, both marks are still bound in it, and each ends once when the foe falls.
- **Q11.respec**: two Cavaliers retrained by the game leave nothing of the class behind.
  - `cavalier-removal`: both retrained
- **Q11.bench**: a Cavalier and his animal left behind and taken back.
  - Run `plan/bond-after` and require the following observations.
    - case Q11.bench the same rider and Horse leave the party, return and mount
- **Q11.transfer**: the pair through a change of area.
  - `transfer/reload`: the mounted pair in the next area. The run loads the save of its own passing mod-present OWN writer, and the latest such writer must have passed too (`cav08-transfer-cold-01` reads `cav08-plan-own-save-15`, `cav08-transfer-cold-02` reads `cav08-plan-own-save-17`), finishes the ordinary cold checks, then enters one area with the pair mounted. It writes no save.
- **Q11.recover**: the pair after an interrupted session.
  - **Open.** Nothing ends a session by force under the guards. A run that only cancels its own observer interrupts nothing, so it cannot answer this point. Qualify a reviewed, guarded interruption procedure on a disposable session before testing cold recovery. Never interrupt a human session.
- **Q11.remove**: the preparation accepted once nothing is left, with one clean save.
  - `cavalier-removal`: the preparation accepted
- **Q11.refuse** (negative control): the preparation refused by name while a Cavalier remains, and nothing written.
  - `cavalier-removal`: the preparation refused
- **Q11.absent**: that save opened by the game without the mod.
  - `cavalier-removal-absent`: the save without the mod

## Q12 · other mods

> **Setup.** Compare minimal supported install, CotW pet/charge path, PF2 own-partner cover/AoO, and Gunslinger alongside Cavalier. Test applicable load orders and ordinary mounted and unmounted controls.
>
> **Must be seen.** Record exact versions. No hard dependency, doubled class, changed cover from unrelated units, regression to old pairs or broken optional integration.

- **Q12.minimal**: the mod alone with its loader: the class once, and both characters made.
  - `cavalier-public-base`: the mod alone
- **Q12.versions**: the exact version of every active mod, recorded by the run.
  - `cavalier-public-create` reports **all active UMM versions**. The ordered IDs and Info.Version strings from the hire must match every active entry in the native loader inventory. A missing or conflicting version leaves this point open.
- **Q12.cotw**: a pet and a charge on Call of the Wild's own paths beside the Cavalier's.
  - Run `plan/cotw-charge` and require the following observations. An ordinary Ranger with his own Horse is the comparison.
    - case Q12 the mixed companion choice accepts the Ranger and the Sword with their own Horses before and after combat and refuses the fighter
    - case Q12 the Ranger uses the same augmented Charge with no Cavalier acting and against the Sword's mark without borrowing either bonus
    - case Q12 the Sword rides his own Horse through the same augmented Charge and alone receives the Cavalier bonus and armor exemption
- **Q12.partner**: the pair's own cover and opportunity attacks under Proper Flanking 2.
  - Run `plan/partner-cover` and require the following observations.
    - case Q12 neither partner gives cover in any of the four directions, and rider and Horse each take an opportunity attack past the other
  - For the rider's attack and both attacks of the foe, this mod's own count of removed partner contributions must rise by one. Without that the partner was never asked, and nothing is shown. For the Horse's attack Proper Flanking 2 itself gives no cover of the smaller rider, so there nothing may be removed.
- **Q12.cover** (negative control): cover from a unit that is no partner is the same as without a Cavalier.
  - Run `plan/partner-cover` and require the following observations.
    - case Q12 the same unrelated Horse contributes the same cover against the stock and unmounted Cavalier targets
    - case Q12 an unrelated Horse between a mounted pair and its foe keeps its whole cover in all four directions
- **Q12.gun**: the Gunslinger's class and the Cavalier once each in one list.
  - `cavalier-public-create`: the Gunslinger beside him
- **Q12.order**: the one load order the mod manager gives the installed partners.
  - `cavalier-public-create`: the installed load order. The manager sorts the mods by their declared requirements and gives one order for one installation. The run must record Call of the Wild, Gunslinger, this mod and Proper Flanking 2 in that order, each active once in its known build. Another installation can have another order; this point does not speak for it. The charter asks for the applicable load orders; the owner approved this narrower wording on 23 December 2026.
- **Q12.mounted** (negative control): an ordinary mounted pair on the candidate.
  - `cavalier-strike-ranger`: an ordinary rider
- **Q12.unmounted** (negative control): an ordinary fighter on foot on the candidate.
  - `plan/marks-l12` checks the ordinary foundation fighter before and after both native attacks. He must have zero Cavalier levels, no active pair, unchanged attack and damage bonuses, and only the expected target AC change. A separate earlier mounted rider dismounting would be additional coverage.
  - `plan/marks-l12` requires the new assertion `case Q12 the foundation fighter is unpaired and has no Cavalier levels on both sides of the two attacks` together with the two-mark attack comparison.

## C12 · every pair of path and order played once

> Exercise each combination at least once in a playable setup.

- **C12.base.Sword** (base Sword): played once.
  - plan `mighty-l11`: hires; steps
  - plan `supreme-l20`: hires; steps
  - plan `sword-l20`: hires; steps
- **C12.base.Lion** (base Lion): played once.
  - plan `lion-call`: hires; steps
  - plan `lion-shield`: hires; steps
  - plan `lion-share`: hires; steps
  - plan `charge-tb`: hires; steps
- **C12.base.Cockatrice** (base Cockatrice): played once.
  - plan `cockatrice-l8`: hires; steps
  - plan `cockatrice-l15`: hires; steps
- **C12.base.Shroud** (base Shroud): played once.
  - plan `shroud-l15`: hires; steps
  - plan `marks-l12`: hires; steps
- **C12.base.Paw** (base Paw): played once.
  - plan `paw-turns`: hires; steps
  - plan `paw-base`: hires; steps
  - plan `paw-reaction`: hires; steps
- **C12.base.Flame** (base Flame): played once.
  - plan `flame-l5`: hires; steps
  - plan `flame-kills`: hires; steps
  - plan `flame-l15`: hires; steps
  - plan `flame-turns`: hires; steps
  - plan `flame-blaze`: hires; steps
- **C12.Gendarme.Sword** (Gendarme Sword): played once.
  - plan `marks-l12`: hires; steps
  - plan `orders-gendarme`: hires; steps
- **C12.Gendarme.Lion** (Gendarme Lion): played once.
  - plan `gendarme-l20`: hires; steps
- **C12.Gendarme.Cockatrice** (Gendarme Cockatrice): played once.
  - plan `orders-gendarme`: hires; steps
  - plan `glory-pair`: hires; steps
- **C12.Gendarme.Shroud** (Gendarme Shroud): played once.
  - plan `shroud-l15`: hires; steps
- **C12.Gendarme.Paw** (Gendarme Paw): played once.
  - plan `paw-l15`: hires; steps
  - plan `paw-base`: hires; steps
- **C12.Gendarme.Flame** (Gendarme Flame): played once.
  - plan `flame-pair`: hires; steps

## What a passing run leaves behind

That a record exists is never enough. It is tied to the run as the third column says, and it says of itself what the last one asks.

| Record | Left by | Tied to the run by | Must say of itself |
| --- | --- | --- | --- |
| `runtime-request.json` | every run | run, build, scenario or plan, transaction; its hash is in the display receipt | it has no outcome |
| `runtime-game-result.json` | every run | run, build, transaction; its hash is in the launcher's result | PASS, no error; the candidate's own reader accepts it again |
| `runtime-result.json` | every run | run, build, transaction, start | PASS, no error, Mods and saves put back; the candidate's own reader accepts it again |
| `orchestration.json` | every run | run, scenario, start, combined receipt, process | PASS, restored, no error of the launcher |
| `cavalier-profile-settled.json` | every run | run | the profile restored and verified |
| `profile-cache-changes.json` | every run | run; the digest of its profile snapshot | every byte as before, or each accepted change listed |
| `isolated-campaign-root.json` | every run | run; its own save root | no save in it that should not be there |
| `cavalier-display-start.json` | every run but `cavalier-isolated-paladin`, whose run IDs the launcher does not declare | run, transaction, scenario, build, request, snapshot; its hash is in the orchestration | it has no outcome |
| `startup-smoke-quarantined-write.json` | every run whose combined receipt names a file that the launcher put back | the same record as in the combined receipt | it has no outcome |
| `runtime-artifacts.json` | every run with the mod in the game, that is all but `cavalier-removal-absent` | run, scenario; lists every file of the game with its hash | it has no outcome |
| `runtime-loader-inventory.json` | every run with the mod in the game, that is all but `cavalier-removal-absent` | run, scenario, build, process; its hash is in the list of the game's files | PASS, no error, taken inside the game's process |
| `base-game-isolation-admission.json` | `cavalier-public-base` | run, transaction; the same dependencies as in the result | the minimal way of staging |
| `base-game-isolation-result.json` | `cavalier-public-base` | run; the hashes of the loader inventory and of the staging receipt | the minimal way of staging, and all eight proofs true |
| `observer-request.json` | `cavalier-removal-absent` | run, transaction, observer package; its hash is in the composed record | it has no outcome |
| `observer-result.json` | `cavalier-removal-absent` | run, transaction, process; its hash is in the composed record | PASS, no error; the candidate's own reader composes the record again |
| combined receipt | every run, outside its evidence folder | run, transaction, scenario; prepared within the launch | restored, every flag true, no error, Mods and saves as before |
| staging receipt | every run, outside its evidence folder | run, transaction, package; prepared within the launch | restored, the Mods folder as before, the way of staging of its kind |
| profile snapshot | every run, outside its evidence folder | run, transaction | its digest is the one that was compared at the end |
| staging owner record | every run, outside its evidence folder | run, transaction, scenario, package, DLL | it has no outcome |

Besides those, the budget entry says "completed" and has its start, end and batch. `launcher-failure.json` and `profile-recovery.json` are records of a failure, and a pass has neither. The run records
lie in `runtime-evidence/<run>`, the receipts in `runtime-state/run-transactions` and `runtime-state/transactions`, the snapshot in `runtime-backups/profile-<run>` and the owner record in
`runtime-staging/persistence-<run>`.

## What the named observations look at

Each is a value of the run's game record, read only after the candidate's own reader has accepted that record.

- `cavalier-public-create`, **the human Sword**: `cavalierIsolatedCreate.public.sword.created.race` is `Human`; `cavalierIsolatedCreate.public.sword.created.classes` is `["CavalierClass:1"]`; `cavalierIsolatedCreate.public.sword.created.orders` is `["Sword"]`; `cavalierIsolatedCreate.public.sword.created.bonds` is `["Horse"]`; `cavalierIsolatedCreate.public.sword.created.ownedPets` is `1`
- `cavalier-public-create`, **the halfling Gendarme of the Paw**: `cavalierIsolatedCreate.public.paw.created.race` is `Halfling`; `cavalierIsolatedCreate.public.paw.created.classes` is `["CavalierClass:1/CavalierGendarmeArchetype"]`; `cavalierIsolatedCreate.public.paw.created.orders` is `["Paw"]`; `cavalierIsolatedCreate.public.paw.created.bonds` is `["RidingDog"]`; `cavalierIsolatedCreate.public.paw.created.ownedPets` is `1`
- `cavalier-public-cold`, **the class rows of the native window**: `cavalierIsolatedCold.public` is `proved` read by `Get-KmcPublicColdRows`
- `cavalier-public-create`, **the order changed and changed back**: `cavalierIsolatedCreate.public.paw.switch` has this many rows: `3`; `cavalierIsolatedCreate.public.paw.switch[0].orders` is `["Paw"]`; `cavalierIsolatedCreate.public.paw.switch[1].orders` is `["Sword"]`; `cavalierIsolatedCreate.public.paw.switch[2].orders` is `["Paw"]`; `cavalierIsolatedCreate.public.paw.switch[2].complete` is `true`
- `cavalier-public-create`, **the human refused the Paw with a reason**: `cavalierIsolatedCreate.public.sword.ladder[order=Paw].can` is `false`; `cavalierIsolatedCreate.public.sword.ladder[order=Paw].reason` matches `\S`
- `cavalier-public-create`, **the Gunslinger beside him**: `cavalierIsolatedCreate.public.mods` holds `KingmakerGunslinger`; `cavalierIsolatedCreate.public.classesOffered` holds exactly once `abca4797366d4df0831a418eee39069a`; `cavalierIsolatedCreate.public.classesOffered` holds exactly once `a6e90935699aeabbd4a3f3b15fe9f5f0`
- `cavalier-public-create` checks **all active UMM versions**. At the hire and in the native inventory every active ID must have the same nonempty version. KMC must report the version of this build.
- `cavalier-public-create`, **the installed load order**: the native loader inventory lists `CallOfTheWild`, `KingmakerGunslinger`, `KingmakerMountedCombat` and `ProperFlanking2` in that order, each enabled and active once, with the known versions and file identities, and this mod in the version of the build.
- `transfer/reload`, **the mounted pair in the next area**: `cavalierIsolatedCold.party.transfer` has the pair seated before and after, `Mounted` in area `fd1b6fa9f788ca24e86bd922a10da080`, with `1` suspension, `1` resume, `0` failed pairs, `0` save writes and no automatic save.
- `cavalier-public-base`, **the mod alone**: `cavalierIsolatedCreate.public.mods` is `["KingmakerMountedCombat"]`; `cavalierIsolatedCreate.public.classesOffered` holds exactly once `a6e90935699aeabbd4a3f3b15fe9f5f0`; `cavalierIsolatedCreate.public.sword.created.orders` is `["Sword"]`; `cavalierIsolatedCreate.public.paw.created.orders` is `["Paw"]`
- `cavalier-public-cold`, **both pairs after a cold load**: `cavalierIsolatedCold.public.sword.loaded.classes` is `["CavalierClass:1"]`; `cavalierIsolatedCold.public.sword.loaded.rank` is `1`; `cavalierIsolatedCold.public.paw.loaded.classes` is `["CavalierClass:2/CavalierGendarmeArchetype"]`; `cavalierIsolatedCold.public.paw.loaded.rank` is `2`
- `cavalier-public-cold`, **the next level after a cold load**: `cavalierIsolatedCold.public.sword.advanced.classes` is `["CavalierClass:2"]`; `cavalierIsolatedCold.public.sword.advanced.rank` is `2`
- `cavalier-public-pre`, **a save of an earlier build**: `cavalierIsolatedCold.public.older.references` has this many rows: `0`; `cavalierIsolatedCold.public.older.main.cavalierLevel` is `0`; `cavalierIsolatedCold.public.older.main.id` matches `\S`
- `cavalier-removal`, **the preparation refused**: `cavalierIsolatedCold.public.removal.refusal.accepted` is `false`; `cavalierIsolatedCold.public.removal.refusal.state` is `Refused`; `cavalierIsolatedCold.public.removal.refusal.status` matches `\S`
- `cavalier-removal`, **both retrained**: `cavalierIsolatedCold.public.removal.sword.classes` is `["FighterClass:2"]`; `cavalierIsolatedCold.public.removal.paw.classes` is `["FighterClass:2"]`; `cavalierIsolatedCold.public.removal.sword.ofMod` has this many rows: `0`; `cavalierIsolatedCold.public.removal.paw.ofMod` has this many rows: `0`
- `cavalier-removal`, **the preparation accepted**: `cavalierIsolatedCold.public.removal.acceptance.accepted` is `true`; `cavalierIsolatedCold.public.removal.cleanup.state` is `Ready`; `cavalierIsolatedCold.public.removal.cleanup.hits` has this many rows: `0`
- `cavalier-removal-absent`, **the save without the mod**: `kmcDllInstalled` is `false`; `observations.world.kmcBlueprintUnits` is `0`; `observations.world.mainCharacter` matches `\S`
- `cavalier-isolated-paladin`, **the older companion goes on**: `cavalierIsolatedCreate.paladin.caseA.baseline.owner.paladinLevel` is `5`; `cavalierIsolatedCreate.paladin.caseA.afterContinuation.owner.classes` holds `CavalierClass:1`; `cavalierIsolatedCreate.paladin.caseA.afterContinuation.owner.rank` is `6`; `cavalierIsolatedCreate.paladin.caseA.afterContinuation.owner.ownedPets` is `1`; `cavalierIsolatedCreate.paladin.caseA.orders` is `["Paw"]`
- `cavalier-isolated-paladin`, **a second settlement adds nothing**: `cavalierIsolatedCreate.paladin.caseA.secondPass.petCommits` is `0`
- `cavalier-isolated-paladin`, **the unsuitable companion refused**: `cavalierIsolatedCreate.paladin.caseB.preview.CavalierOrderSelectionIllegalAttempts[name=CavalierOrderPawProgression].accepted` is `false`; `cavalierIsolatedCreate.paladin.caseB.afterCancel.owner.rank` is `5`
- `cavalier-strike-low`, **a delivered charge at level 2**: `cavalierIsolatedCold.combatFixture.strike.turns` is `false`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.levels[-1].classLevel` is `2`; `cavalierIsolatedCold.combatFixture.strike.result` is `Success`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].charge` is `true`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].sources` has this many rows: `0`
- `cavalier-strike-base`, **a delivered charge at level 3**: `cavalierIsolatedCold.combatFixture.strike.turns` is `false`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.levels[-1].classLevel` is `3`; `cavalierIsolatedCold.combatFixture.strike.result` is `Success`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].charge` is `true`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].sources` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.travel` has at least rows: `2`
- `cavalier-strike-stop`, **a stopped charge**: `cavalierIsolatedCold.combatFixture.strike.turns` is `false`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.strike.result` is `Interrupt`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `0`; `cavalierIsolatedCold.combatFixture.strike.withoutAttack` is `true`; `cavalierIsolatedCold.combatFixture.strike.revoked` is `true`
- `cavalier-strike-pounce`, **a Pounce after the charge strike**: `cavalierIsolatedCold.combatFixture.strike.turns` is `false`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.strike.fullAttack` is `true`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `2`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].charge` is `true`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].sources` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.rolls[1].sources` has this many rows: `0`
- `cavalier-strike-rider`, **the rider first in initiative**: `cavalierIsolatedCold.combatFixture.strike.turns` is `true`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.strike.result` is `Success`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].charge` is `true`; `cavalierIsolatedCold.combatFixture.strike.riderInit` is above `cavalierIsolatedCold.combatFixture.strike.horseInit`
- `cavalier-strike-horse`, **the mount first in initiative**: `cavalierIsolatedCold.combatFixture.strike.turns` is `true`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.strike.result` is `Success`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].charge` is `true`; `cavalierIsolatedCold.combatFixture.strike.horseInit` is above `cavalierIsolatedCold.combatFixture.strike.riderInit`
- `cavalier-strike-ranger`, **an ordinary rider**: `cavalierIsolatedCold.combatFixture.strike.turns` is `false`; `cavalierIsolatedCold.combatFixture.strike.acts` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.admissions` is `1`; `cavalierIsolatedCold.combatFixture.strike.result` is `Success`; `cavalierIsolatedCold.combatFixture.strike.rolls` has this many rows: `1`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].charge` is `true`; `cavalierIsolatedCold.combatFixture.strike.rolls[0].sources` has this many rows: `0`; `cavalierIsolatedCold.combatFixture.strike.ranger.levels[0].class` is `RangerClass`
- `cavalier-public-create`, **no second animal**: The run lists every animal of the mod in the world and in the party after each commit, with its master. Its reader refuses a mount without a master and any but the two, and compares everything of the mod in the world right before the save. Values: `cavalierIsolatedCreate.public.paw.created.mounts` has this many rows: `2`; `cavalierIsolatedCreate.public.paw.advanced.mounts` has this many rows: `2`.
- `cavalier-public-cold`, **nothing lost over the load**: The reader compares each loaded character with the record the save run made right before the save: every native feature by identity and rank, every choice by its selection, level and feature, uses, abilities, toggles and the animal. A feature may join over a load; none may be lost.
- `cavalier-own-cold`, **lineage**: The cold run reads the very save that plan `own-save` wrote.
- `cavalier-own-cold`, **persistence**: Everything of the seven in the party is as it was right before the save: level, hit points, uses, toggles, effects, features with rank, choices.
- `cavalier-own-cold`, **continuity**: It is still so when the world has settled and three seconds later.
- `cavalier-own-cold`, **pair**: The same rider sits on the same mount, as the same pair.
- `cavalier-own-cold`, **ends**: Every running effect ends at the moment it would have ended without the load, in the combat mode of that run, and takes only its own gifts along.
