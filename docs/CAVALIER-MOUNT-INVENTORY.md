# The eleven companions a Cavalier can choose

First written as an inventory on 26 December 2026. Corrected and brought up to date on 28 December 2026 with the change that lets a new Cavalier
choose any of the eleven, released in 0.3.7. Versions 0.3.0 to 0.3.6 offer the Horse, or the Riding Dog in the Order of the Paw.

At his first level a Cavalier without a companion chooses one of these animals: in all six orders, as a base Cavalier and as a Gendarme. The Horse
stands first in the list, the Riding Dog in the Order of the Paw (halflings only). Nothing is taken without a choice.

Choosing a companion and riding it are two things. The Mount action works only while the animal is larger than its rider **and** this mod has a
seat for that rider on that body. Each animal's description says so before the choice. Nothing forces an animal to grow. One that cannot be ridden
yet still follows, fights and advances.

**Rank** here always means companion rank. Each Cavalier level gives one, as a Druid level does; levels of another class that advance the same
companion add to it, up to 20.

**The rider's natural size is Small or Medium, and the sizes both have now decide.** A rider whom a spell has made larger or smaller mounts whatever is at
least one size larger at that moment, on the seat of the natural body (since [0.3.9](RELEASE-NOTES-0.3.9.md); 0.3.8 and earlier refuse every rider of changed size).

Two different things can stand in the way, and the tables keep them apart:

- **no seat**: this mod has never made a seat for that rider on that body. No growth changes that.
- **too small**: a seat exists, but the animal is not larger than its rider at the size it has now. Growth can change that.

## The game with Mounted Combat alone

| Animal | Size at first | Lasting growth | Halfling or gnome rider | Medium rider |
|---|---|---|---|---|
| Horse (this mod) | Large | none (stronger at 4) | at once | at once |
| Riding Dog (this mod) | Medium | none (stronger at 4) | at once | never: **no seat** |
| Bear, Boar, Dog, Wolf, Elk, Smilodon, Monitor Lizard | Medium | Large at rank 7 | at once | from rank 7 |
| Mammoth | Medium | Large at rank 7 | never: **no seat** | from rank 7 |
| Leopard | Small | Medium at rank 4 | from rank 4 | **too small** at any rank, an ordinary growth spell included |

The base game keeps one size change at a time, counted from the animal's own size. An animal's lasting growth is such a change, so a spell does not
add to it: a Leopard with its growth and Animal Growth together is still Medium (measured, run 52098053282). A seat for Medium riders on the
Leopard exists; only an effect of two sizes would make it large enough. An earlier version of this page said that a spell was enough.

## With Call of the Wild 1.14.4c-2.1

| Animal | Size at first | Lasting growth | Halfling or gnome rider | Medium rider | Known from |
|---|---|---|---|---|---|
| Bear | Medium | Large at rank 7 | at once | from rank 7 | measured |
| Smilodon | Medium | Large at rank 7 | at once | from rank 7 | measured: a Druid refused at 6, riding at 7 (52131072442) |
| Wolf, Elk | Medium | Large at rank 7 | at once | from rank 7 | read from its code |
| Mammoth | Medium | Large at rank 7 | never: **no seat** | from rank 7 | Large when grown: measured; the rest from its code |
| Boar | **Small** | **Medium at rank 4** | from rank 4 | only while a further growth lasts | measured: 52020190743 |
| Dog | **Small** | **Medium at rank 4** | from rank 4 | only while a further growth lasts | measured: 52041817370 |
| Leopard | Small | Medium at rank 4 | from rank 4 | only while a further growth lasts, from rank 4 | measured: 52086842543, 52109643345 |
| Monitor Lizard | Medium | **stays Medium** (stronger at 7) | at once | only while a further growth lasts | measured: 52088531402, 52093042664 |
| Horse, Riding Dog (this mod) | as above | as above | as above | as above | nothing of theirs is changed |

There the lasting growth becomes the animal's own size and a spell adds to it, so a grown Leopard becomes Large, but only while the spell lasts.

The mod reads these sizes from the animals the game holds after every other mod has loaded, and words its descriptions by them. Whatever the
description says, the Mount action judges the two bodies as they are at that moment.

## Identities

| Animal | Feature of the game's own lists | Pet unit | The Cavalier's own granting feature |
|---|---|---|---|
| Horse | `7db7c50677e39f09feef56f3831fc723` | `4016c7db400ab721ff125aef9e65e202` | `b9cfcda10883b8e6a33f85f7ba829127` |
| Riding Dog | `5c8e2b9a417f4d63a1d07e3bf26c9184` | `b7a14f25d3c94e0d8e6f1a2c5d90e431` | `ddc68d9a8dd9645929f41037a8efdb9d` |
| Bear | `f6f1cdcc404f10c4493dc1e51208fd6f` | `a207eff7953731b44acf1a3fa4354c2d` | `9f772604f5d5fc5ac5bd052b28afaadb` |
| Boar | `afb817d80b843cc4fa7b12289e6ebe3d` | `3eb6ad60c8b9fe34fafa32e1f429ff5b` | `17e365de9078c473392d059f50a0baa2` |
| Mammoth | `6adc3aab7cde56b40aa189a797254271` | `e7aa96d15a45238438ae4cfb476f6bb9` | `f9de2a269c46d5f29903dc6149ac7c2d` |
| Dog | `f894e003d31461f48a02f5caec4e3359` | `918939943bf32ba4a95470ea696c2ba5` | `b094085febe29674a35cfcbe383cda93` |
| Wolf | `67a9dc42b15d0954ca4689b13e8dedea` | `eab864d9ca3415644a792792fd81bf87` | `0c3c515e4886f2d570d2586595f5e702` |
| Elk | `aa92fea676be33d4dafd176d699d7996` | `8e43d402ca1a2ad44ac9d2c9fe99f32c` | `9e37cc7b3780d082d251f28f5aa6e6fe` |
| Smilodon | `126712ef923ab204983d6f107629c895` | `8a6986e17799d7d4b90f0c158b31c5b9` | `3fb4702cf3c22f2284c87c2a00cb171c` |
| Leopard | `2ee2ba60850dd064e8b98bf5c2c946ba` | `54cf380dee486ff42b803174d1b9da1b` | `d79b344b21cc4ad545ec6ded6a3f290b` |
| Monitor Lizard | `ece6bde3dfc76ba4791376428e70621a` | `57381165c3f4b4740a872e54f62c3a14` | `ac3ac1ec160a7f74b9e647e541d2a345` |

The Cavalier's granting feature names the same pet unit as the game's own, so a Cavalier's Wolf is the same mount as a Druid's. No species is copied
and no animal is changed. One of the nine stock animals whose own feature, pet unit or growth another mod has damaged is left out and named in the
log; no other animal takes its place, and the class and the other animals stay. The features are registered all the same, so a save that names one
still loads. **This holds for the nine choices of the Cavalier, not for everything the mod sets up.** The mod's own Horse and Riding Dog are made from
the game's Dog and Mammoth: both pet units must have the same usable class levels, and the Dog's companion feature and the Mammoth's feature and growth
must be whole. If another mod damages those, the setup of the Horse and the Riding Dog fails too, as it did before this change.

**A save with one of the nine new features needs a version that has them.** Versions up to 0.3.6 do not know these nine identities. Keep a save from
before the update if you may go back.

## Rules that hold for all of them

- **One companion only.** A new animal is offered only to a character without one. Whoever has a companion that advances by the game's common
  companion rank (a Druid's or Ranger's, for example) sees one row instead, *Your Current Companion*, and keeps the same animal with one rank more.
  Only a Cavalier of the Paw who continues this mod's own Riding Dog sees *Your Riding Dog* in its place. It may be an animal that cannot be ridden. A companion that Cavalier levels cannot advance still bars the first level.
- **Order of the Paw.** It keeps its halfling rule and offers the same eleven. This is the owner's decision of 28 December and replaces this page's
  former advice to keep the Riding Dog alone; the printed rules allow a dog or wolf only. The order's bonuses apply to whatever animal of his own
  the cavalier rides: the dodge bonus while it threatens his challenged foe, and Canine Ferocity's +4 on the ridden mount's own trip checks. That ability
  gives no new trip attempt. In the game the Dog, Wolf, Leopard, Monitor Lizard and Riding Dog trip with a bite. The base game's Boar and Mammoth carry the same fact but have no bite, so it never
  works for them; they, the Horse, Bear, Elk and Smilodon get nothing in its place.
- **Not offered, on purpose:** Ekundayo's wolf (a story animal behind its own prerequisite), the Giant Centipede, wild and summoned creatures, and
  companions other mods add. The list is this mod's own and never copied from another class.

## Who else can take a stock companion (base game, read from the installed 2.1.7b data)

Druid, Ranger, Sacred Huntsmaster, Mad Dog, Sylvan Sorcerer and the Animal Domain all offer the same eleven stock animals: Bear, Boar,
Giant Centipede, Dog, Ekundayo's, Elk, Leopard, Mammoth, Monitor Lizard, Smilodon and Wolf. They share one granting feature and one pet unit
per animal, so a Ranger's Wolf and a Druid's Wolf are the same mount. Ekundayo's asks for a story prerequisite.

The companion's rank follows the class: a Druid's is his own level; a Ranger takes his at 4 and it is always three behind. So a Medium
Druid can ride a Dog from level 7 (rank 7) and a Medium Ranger from level 10 (rank 7).

### With Call of the Wild (read from its code)

It uses the same granting features and pet units, so an animal is the same mount whoever chose it. What changes is who may choose what:

| Who | Animals offered |
|---|---|
| Druid, Sacred Huntsmaster, Mad Dog, Sylvan Sorcerer, Animal Domain | the same eleven |
| **Ranger** | Dog, Ekundayo's, Elk, Leopard, Monitor Lizard, Wolf: **no Smilodon, Bear, Boar or Mammoth** |
| Hunter, Wild Child, Divine Commander, Nature mystery, Nature spirit | the same eleven (copies of the lists above) |
| Totem-Bonded Hunter | Bear, Elk, Mammoth, Smilodon, Wolf |
| Animal Ally (feat, from level 4, rank three below the character's level) | Dog, Ekundayo's, Leopard, Wolf; from this mod the Riding Dog and, not released yet, the Horse ([rule and checks](ANIMAL-ALLY.md)) |

Eidolons, phantoms, drakes and the Undead Lord's companion are creatures of their own and no mounts, even where they borrow the body of one of
these animals: the pet unit decides.

The Ranger's shorter list is that mod's decision and stays as it is. It does not touch the Cavalier's list.

## What was measured and what was read

Sizes and identities come from the installed game's data. In the game, every one of the eleven has been ridden with Mounted Combat alone; their own documents
and [COMPANION-MOUNTS.md](COMPANION-MOUNTS.md) list the runs. With Call of the Wild the sizes of the Bear, Boar, Dog, Smilodon, Leopard and Monitor Lizard
and the grown Mammoth were seen in the game. The Wolf's and the Elk's there, and the other classes' lists above, are read from its code.
What was run for the Cavalier's own choice, and what was not: [checks](evidence/cavalier-companions/INDEX.md).
