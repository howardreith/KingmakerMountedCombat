# Eleven companions for a later Cavalier choice

An inventory only, 26 December 2026. It changes no class, no selection and no progression; #116 is untouched. The owner intends to offer
every eligible animal once the Cavalier is complete.

Choosing a companion and riding it today are two things. A character may take any of these; the Mount control works only while the animal is
larger than its rider. Nothing here should ever force an animal to grow.

| Animal | Feature that grants it | Pet unit | Size at first | Lasting growth in the base game (companion level) | Small rider can ride | Medium rider can ride |
|---|---|---|---|---|---|---|
| Horse (this mod) | `7db7c50677e39f09feef56f3831fc723` | `4016c7db400ab721ff125aef9e65e202` | Large | none (stronger at 4) | at once | at once |
| Riding Dog (this mod) | `5c8e2b9a417f4d63a1d07e3bf26c9184` | `b7a14f25d3c94e0d8e6f1a2c5d90e431` | Medium | none (stronger at 4) | at once | never: no seat was made |
| Bear | `f6f1cdcc404f10c4493dc1e51208fd6f` | `a207eff7953731b44acf1a3fa4354c2d` | Medium | Large at 7 | at once | from 7 |
| Boar | `afb817d80b843cc4fa7b12289e6ebe3d` | `3eb6ad60c8b9fe34fafa32e1f429ff5b` | Medium | Large at 7 | at once | from 7 |
| Mammoth | `6adc3aab7cde56b40aa189a797254271` | `e7aa96d15a45238438ae4cfb476f6bb9` | Medium | Large at 7 | never: no seat was made | from 7 |
| Dog | `f894e003d31461f48a02f5caec4e3359` | `918939943bf32ba4a95470ea696c2ba5` | Medium | Large at 7 | at once | from 7 |
| Wolf | `67a9dc42b15d0954ca4689b13e8dedea` | `eab864d9ca3415644a792792fd81bf87` | Medium | Large at 7 | at once | from 7 |
| Elk | `aa92fea676be33d4dafd176d699d7996` | `8e43d402ca1a2ad44ac9d2c9fe99f32c` | Medium | Large at 7 | at once | from 7 |
| Smilodon | `126712ef923ab204983d6f107629c895` | `8a6986e17799d7d4b90f0c158b31c5b9` | Medium | Large at 7 | at once | from 7 |
| Leopard | `2ee2ba60850dd064e8b98bf5c2c946ba` | `54cf380dee486ff42b803174d1b9da1b` | **Small** | **Medium at 4** | **from 4** | **only while an extra growth lasts** |
| Monitor Lizard | `ece6bde3dfc76ba4791376428e70621a` | `57381165c3f4b4740a872e54f62c3a14` | Medium | Large at 7 | at once | from 7 |

**With Call of the Wild 1.14.4c-2.1** (read from the installed version's code; the Bear and Boar also measured in the game):

| Animal | Size at first | Lasting growth | Small rider can ride | Medium rider can ride |
|---|---|---|---|---|
| Bear, Wolf, Elk, Smilodon | Medium | Large at 7 | at once | from 7 |
| Mammoth | Medium | Large at 7 | never: no seat was made | from 7 |
| Boar, Dog | **Small** | **Medium at 4** | from 4 | **only while an extra growth lasts** |
| Leopard | Small | Medium at 4 | from 4 | only while an extra growth lasts |
| Monitor Lizard | Medium | **stays Medium** (stronger at 7) | at once | **only while an extra growth lasts** |
| Horse, Riding Dog (this mod) | as above | as above | as above | as above |

There a growth adds to the size the animal has, so one spell is enough for each of them. For a Medium Cavalier four of the eleven are then no
mount in ordinary play.

Eight animals share one consequence in the base game: **a Medium Cavalier who picks one at level 1 walks until level 7.** The Leopard never carries a
Medium rider by itself in the base game. Whether to offer them with a plain notice, or later, is the owner's decision.

Not in the list, on purpose: Ekundayo's companion (a story animal behind its own prerequisite) and the Giant Centipede.

## What the Cavalier mission has to settle

- **One companion only.** The present bond grants an animal only to a character without one. Whoever already has a Druid's or Ranger's
  companion keeps that rule.
- **Two creatures for one species.** The bond makes its own granting feature for the Horse and the Riding Dog but uses the same pet unit. A
  new animal needs the same: riding is decided by the pet unit, so the same seat then works without further changes here.
- **Growth level.** The bond's present entries strengthen at 4. Eight of the animals above must keep their own upgrade at level 7, the
  Leopard 4.
- **Order of the Paw** resolves to a bond with the Riding Dog alone. It should stay so.
- **Player text** that names the mounts (bond, notes) must name whatever is offered.

## Who can take a stock companion today (base game, read from the installed 2.1.7b data)

Druid, Ranger, Sacred Huntsmaster, Mad Dog, Sylvan Sorcerer and the Animal Domain all offer the same eleven stock animals: Bear, Boar,
Giant Centipede, Dog, Ekundayo's, Elk, Leopard, Mammoth, Monitor Lizard, Smilodon and Wolf. They share one granting feature and one pet unit
per animal, so a Ranger's Wolf and a Druid's Wolf are the same mount. Ekundayo's asks for a story prerequisite.

The companion's level follows the class: a Druid's is his own level; a Ranger takes his at 4 and it is always three behind. So a Medium
Druid can ride a Dog from level 7 and a Medium Ranger from level 10.

### With Call of the Wild (read from its code)

It uses the same granting features and pet units, so an animal is the same mount whoever chose it. What changes is who may choose what:

| Who | Animals offered |
|---|---|
| Druid, Sacred Huntsmaster, Mad Dog, Sylvan Sorcerer, Animal Domain | the same eleven |
| **Ranger** | Dog, Ekundayo's, Elk, Leopard, Monitor Lizard, Wolf: **no Smilodon, Bear, Boar or Mammoth** |
| Hunter, Wild Child, Divine Commander, Nature mystery, Nature spirit | the same eleven (copies of the lists above) |
| Totem-Bonded Hunter | Bear, Elk, Mammoth, Smilodon, Wolf |
| Animal Ally (feat, from level 4, three levels behind) | Dog, Ekundayo's, Leopard, Wolf |

Eidolons, phantoms, drakes and the Undead Lord's companion are creatures of their own and no mounts, even where they borrow the body of one of
these animals: the pet unit decides.

## What was tested where

The table is read from the game's own data, not from play. Runs in the game: Horse, Riding Dog, Mammoth, Bear and Boar as their own documents
say; the six new animals as [COMPANION-MOUNTS.md](COMPANION-MOUNTS.md) says. Call of the Wild gives several of them other sizes and
growth; only its Bear and Boar have been measured in the game. Its other sizes and its selections above are read from its code.
