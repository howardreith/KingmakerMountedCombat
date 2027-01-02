# Barding, Sprint 06: the whole, as a player has it

From this change on an ordinary game offers the suits (`BardingOffer.Open`). There is no switch, no free suit and no test action in it: the gold, the shelves filled by hand and the marked
suits of the test plans exist only in a game that a test plan started, and the test host shuts the offer again for the older plans, which arrange their own shelf (`BardingOffered`).

*Changed by the review of 2026-12-31:* there are 25 designs in the shops and four named suits, two of them in new places ([catalog](CATALOG.md), [shops](SPRINT-04-COMMERCE.md), [places](SPRINT-05-LOOT.md)). What is said below of three
suits and three places is what was played up to then; the play sheet is today's.

**Decision and evidence:** [EVIDENCE.json](EVIDENCE.json). It names for each of the 44 criteria of Sprints 01 to 06 the runs and tests that carry it, or what is missing.
`scripts/runtime/BardingLedger.ps1` refuses a ledger with a missing criterion, a run that failed or restored nothing, an older run that does not say so, or READY with something open. An older run counts only with a written reason why later changes do not touch it, and READY needs
`barding-life`, `barding-wearers`, `barding-cost`, `barding-trips` and `bearboar-bear-saveplay` played with the finished build, test host and plan themselves, and of every run that carries something the SHA-256 of its result and of
the mod's file (of a save also of its loading run). Which criteria may do without the game, and which plans the whole rests on, is written in the reader and not in the ledger.
A release needs the owner's own decision in any case.

| Part | Decision | Why |
|---|---|---|
| Suits, wearers, training, numbers | HOLD | Everything written is in; some criteria are carried only in part (see the ledger), above all played ones |
| Shops | HOLD | Oleg and, in the capital, **Verdel the smith**, the choice of [Sprint 04](SPRINT-04-COMMERCE.md). No campaign was played up to him by a player |
| The three named suits | HOLD | `barding-sites` passed at all three places, entered by test starts with the enemies out of the way. Nobody has played his way to one |
| Beside other mods | HOLD | Call of the Wild was played; Better Vendors, Bag of Tricks, Tabletop and Craft Magic Items were read or tried alone, and never all together with the owner's own set |
| Seeing the suits | later | Sprints 07 and 08. It holds nothing else up |

Not tried at all, and no word of it should be read as tried: an old campaign of a player, a campaign whose only suits stand at a merchant, a suit whose definition is gone, going back to an older version, the
worn save of a Riding Dog and a Mammoth, Ekundayo's own wolf (its template stands in for it), and a crowded fight.

## The parts of the candidate

| Part | Where | More |
|---|---|---|
| Suits, wearers, the list in the inventory | `BardingService`, `BardingInventoryPanel`, `BardingWearerPolicy` | [Sprint 01](SPRINT-01-PROOF.md), [Sprint 02](SPRINT-02-OWNERSHIP.md) |
| What becomes of a suit when the animal goes | `BardingCustody` | [Sprint 02](SPRINT-02-OWNERSHIP.md) |
| Training, speed, armor class, the comparison | `BardingTraining`, `BardingNumbers`, `BardingComparison` | [Sprint 03](SPRINT-03-RULES.md) |
| Fourteen suits, Oleg, the capital's smith | `BardingSuits`, `BardingMerchants` | [Catalog](CATALOG.md), [Sprint 04](SPRINT-04-COMMERCE.md) |
| Three named suits in three places | `BardingFinds`, `BardingSites` | [Sprint 05](SPRINT-05-LOOT.md) |
| Drawing the suits | not in this candidate | Sprints 07 and 08; no reason to hold the rest |

## How the whole is tested

- `barding-life` (native plan): an ordinary cavalier of level 7 with a Bear just grown large enough to ride, nothing taught or given but gold. Two suits bought of Oleg, compared, one exchanged for the better after the question,
  ridden into a fight in which a real blow meets it, taken to the capital and home, worn by another animal, sold and bought back. The journey uses the game's own test start of the capital.
- `barding-wearers`: all eleven animals a cavalier can choose, each by the game's own retraining, in the one suit: bare, in it, attacking in it, without it.
- `bearboar-bear-saveplay` and its loading run: two suits, the exchange and the one save; after the load the suit goes from the Bear to the Horse, over the counter and back.
- `bearboar-bear-savegifts` and its loading run: the three named suits, The Last Outrider on the Horse, Cartguard on the ridden Bear, Stagrunner in the bags; after the load each gift is there once,
  Cartguard goes from the Bear to the Horse and Stagrunner onto the Bear, and nothing of a gift stays when a suit comes off.
- `bearboar-<animal>-saveworn` and its loading run for the eight other animals, Ekundayo's wolf among them: the grown, ridden animal in a bought suit, over a save and a new process.
- `barding-cost`: what it costs. Three times in turn without and with leather on two animals, in one game: 300 frames standing, 540 while the animal's page is opened again and again and 600 in a fight.
  It fails at a difference a player could notice (a quarter and a millisecond a frame, a wait for the
  page longer by a quarter and ten milliseconds, or many more frames over a tenth of a second) and prints every number. The memory is by how much the game's heap grew, no count of objects. With suits
  and without, nearly two megabytes a frame are asked for in these windows (by the game, this mod or the test host: not looked into), so the suits' own share shows only from about a tenth of that on; there is no
  run of the mod without barding to compare with. The fight is small: the older guard of the
  test plans allows two enemies. A window of 600 frames is short for rare stutters.
- `barding-trips`: the way to the capital and home, twice with both animals in leather and twice without, in one game. It fails if the shorter of the two ways with the suits takes a quarter and a second
  more than the shorter one without.
  Both were one plan with longer windows until `barding-cost-01` ran out of the 480 seconds a plan may take (DATA, `c98dbdd4`, **failed**, everything restored): two of its three rounds were over.
  With 600 frames standing it still ran out of that time twice on 2027-01-01, two steps before its end on DATA while other work went on there (`barding-cost-03`, `8a7dd89c`) and in its second round on OLD LAPTOP (run 53149457892, `2d54731e`), whose frames take twice as long; both **failed**,
  mods, saves and settings restored (what OLD LAPTOP leaves changed stands in [the review](REVIEW-R2.md#played)). On DATA all eighteen windows were over, with other work on the PC and with frames of one kind up to 40 in a hundred longer from one round to the next: standing and the page kept their limits, but
  the fight missed the one for all frames together by a hair (23.3 ms with the suits, 20.7 without, 23.26 allowed). On OLD LAPTOP the one finished fight with the suits took 36.0 ms a frame, the two without 35.1 and 35.0. So the failure on DATA is not only one of time, and the next game had to answer it. Since then the
  six standing windows have half their frames; no limit was changed. OLD LAPTOP is too slow for this plan.
  So shortened it **passed** on DATA (`barding-cost-04`, `7a5d6cd7`, 2027-01-01, 412 of 480 seconds, everything restored), the fight with 18.4 ms with the suits and 19.1 without. Another session built for a minute meanwhile (14:38:30 to 14:39:31), which falls on round three alone: by the times of the pictures, round
  two was over at 14:38:02. Rounds one and two by themselves, two windows of each kind with and two without, keep every limit too: all frames together 17.5 and 18.7 ms standing, 20.2 and 21.5 on the page, 18.8 and 18.6 in the fight (without, with), and a middle frame 1.0, 1.3 and 0.5 ms longer with the suits. Two windows of one kind
  differ by up to 2.1 ms, so that is no proof of a cost and none of its absence below that.
- `scripts/Test-BardingPlayable.ps1`: the readers of all these plans on made-up runs with planted faults, that an ordinary game offers the suits, and the ledger.

No plan that saves may fight or travel; that is an older guard of the test plans and stays. The journey after a load is the loading run of `bearboar-bear-savesuit` that carries its pair to another area.

## Play sheet

About forty minutes. Use a **copy** of a campaign and keep a save and the mod package from before: from the first save or autosave on the campaign may need this build, even if nothing is bought.
You need an animal companion of one of the eleven kinds (or Ekundayo), 140 gold and a way to Oleg; a cavalier with a mount is best. In a very old campaign Oleg may not get the suits: the game adds new goods only to a
table whose history it still has. If they are missing there, please note it.

1. Visit Oleg. *Two Leather and two Studded Leather Barding stand among his goods, with a picture and a text you understand.* Buy one of each.
2. Open the inventory and choose the animal. *The list "Barding" (or the button, beside Call of the Wild) shows both suits and what each would change.* Without any suit there is no list. A cavalier's mount may
   wear both; another animal wears Leather untrained and is told "not trained" for the other.
3. Put Leather on, then Studded Leather. *It asks before it exchanges them. Armor class goes up by what the list said. The first suit is back in your bags.*
4. Mount, ride somewhere, fight something. *Charge, attacks and turns are as before. Point at an enemy's roll against the animal: "Armor" stands in its armor class.*
5. Save, quit to Windows, load. *The suit is still on, once.*
6. Go to the capital, if you have one. *Verdel, the smith, sells every kind.* Look at the heavier suits. *The list says "not trained" until the owner takes Barding Training.*
7. Sell one suit, close the window, open it again, buy it back.
8. If you can still go there: the bandits' chest beside the wagons in the Stag Lord's fort, the broken cart in the Hodag's lair, the plundered supply wagon at Flintrock Grassland, and the covered wagon at the port of Pitax.
   *One named suit each.* If this campaign already got a suit at an older draft's place (the chest with the cloak in the fort, the chest outside Armag's Tomb), it stays there and no second one comes. A place that is closed to
   your campaign stays closed; there is no other way to its suit.

Please note: anything you had to look for, a text you had to read twice, a price that seems wrong, and whether you miss seeing the suit on the animal.

## What a player may stumble over

These are findings about use, not faults of the change. None is corrected here.

1. (Corrected since: the armor is drawn, [Sprint 07](SPRINT-07-ARMOR.md).)
2. In the game's own slot (beside Call of the Wild) there is no question before an exchange, as for a human. The mod's own list asks.
3. Heavy barding makes a Horse slower than a Dog in leather. The list says so in numbers for this animal, the suit's text in the shop only as a rule.
4. **A Horse or Riding Dog that dies for good is not raised by a rest**, unlike the game's own animals; it needs a revival spell. That is older than barding (the two were made without the
   game's `AddResurrectOnRest`), and it came to light in the test of what a dead animal does with its suit. The suit is not lost.
5. A campaign can hold something of this mod without a suit ever being bought: Oleg's table once it was opened, the smith's deliveries in the capital, and a container with a named suit that nobody has taken. What becomes of each in a
   clean save (`KMC_CLEANUP`), and when the save is refused, stands in [Sprint 05](SPRINT-05-LOOT.md).
6. A companion of the story who leaves takes the animal along in its suit (Ekundayo's wolf). The game parts from both, and the suit is out of reach until they come back.
