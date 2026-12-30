# The catalog of barding

Fourteen ordinary suits and three named ones. The source is `src/KingmakerMountedCombat/Domain/BardingSuits.cs`; `scripts/Test-BardingCatalog.ps1` holds this table and the shop plans against it.
Every suit is one real item in the wearer's own armor slot, cannot be stacked, can be taken off, and is never found as random loot.

| Suit | Identity | Training | Armor | Dexterity up to | Check | Price | Sold for | lb. |
|---|---|---|---|---|---|---|---|---|
| Leather Barding | `14a227093a21b7f73c8b5fe05329c937` | none | +2 | +6 | 0 | 40 | 10 | 30 |
| Studded Leather Barding | `1a933910cf6030989a79e3e27a467754` | light | +3 | +5 | -1 | 100 | 25 | 40 |
| Studded Leather Barding +1 | `5be12256ce91e8322911a0c8d7a3d1b9` | light | +4 | +5 | 0 | 1,250 | 312 | 40 |
| Studded Leather Barding +2 | `53e859268b33afad169a1474b1aa0653` | light | +5 | +5 | 0 | 4,250 | 1,062 | 40 |
| Studded Leather Barding +3 | `b2f8995b1ea94be4f526dbb7b4ea383a` | light | +6 | +5 | 0 | 9,250 | 2,312 | 40 |
| Chain Shirt Barding | `78d27fca6e096596e89cf22056b5d743` | light | +4 | +4 | -2 | 400 | 100 | 50 |
| Breastplate Barding | `290dad4a3d51c1b1b7a1226f6fccf2ad` | medium | +6 | +3 | -4 | 800 | 200 | 60 |
| Breastplate Barding +1 | `140991e7f20188d0db5b06a721749c8d` | medium | +7 | +3 | -3 | 1,950 | 487 | 60 |
| Breastplate Barding +2 | `b13fcc277e2441a5ffb36d003bf9ea1b` | medium | +8 | +3 | -3 | 4,950 | 1,237 | 60 |
| Breastplate Barding +3 | `da97c92b5073976ad9e2037611d7c348` | medium | +9 | +3 | -3 | 9,950 | 2,487 | 60 |
| Full Plate Barding | `9ed54d2df18439da00c29efdca719e9a` | heavy | +9 | +1 | -6 | 6,000 | 1,500 | 100 |
| Full Plate Barding +1 | `464f3a69800f5f1fc8ce193608eca1e1` | heavy | +10 | +1 | -5 | 7,150 | 1,787 | 100 |
| Full Plate Barding +2 | `db33640e24e63539be9ec990739c9dc5` | heavy | +11 | +1 | -5 | 10,150 | 2,537 | 100 |
| Full Plate Barding +3 | `41578dd782d10d293291e378b8a222cc` | heavy | +12 | +1 | -5 | 15,150 | 3,787 | 100 |
| Stagrunner | `9f02805c56462ebf2ee3a783439e6c66` | light | +4 | +5 | 0 | 2,250 | 562 | 40 |
| Cartguard | `9b5900e0cc020332de6430ac46ee0509` | medium | +7 | +3 | -3 | 2,950 | 737 | 60 |
| The Last Outrider | `df4f8d2cd280e075d5b3c6e307d66731` | heavy | +12 | +1 | -5 | 18,150 | 4,537 | 100 |

"Armor" and "Check" are as worn, with the magic. The magic is the game's own armor enhancement (+1 `a9ea95c5e02f9b7468447bc1010fe152`, +2 `758b77a97640fd747abf149f5bf538d0`,
+3 `9448d3026111d6d49b31fc85e7f3745a`), which eases the check penalty by 1 at every step. A magic suit costs 150 gold for the work and 1,000 times the square of its bonus more.

## Donors

Each kind takes its picture, sounds and slot kind from the game's own armor of that kind. Nothing of the donor is changed. A large animal's suit costs four times and weighs
twice what a person's does.

| Kind | Type identity | Donor item | Picture | Donor | Barding |
|---|---|---|---|---|---|
| Leather Barding | `d6c2ef4d3b9d6c33b77a4ac0d7bacc89` | LeatherStandard | LeatherVest_M | 10 gp, 15 lb. | 40 gp, 30 lb. |
| Studded Leather Barding | `a4439dc3873b6d27968ef7b76f506f15` | StuddedStandard | StuddedLeather_M | 25 gp, 20 lb. | 100 gp, 40 lb. |
| Chain Shirt Barding | `9ed1056fee9d7099ce0d63455e374a33` | ChainshirtStandard | ChainshirtArmyUnpadded_M | 100 gp, 25 lb. | 400 gp, 50 lb. |
| Breastplate Barding | `e50b5f7c3314df029084c4accacc9a19` | BreastplateStandard | Breastplate_M | 200 gp, 30 lb. | 800 gp, 60 lb. |
| Full Plate Barding | `5cd1d86ca38540aaadd9907b28ee686b` | FullplateStandard | Fullplate_M | 1500 gp, 50 lb. | 6000 gp, 100 lb. |

The pictures are the game's own item pictures, used by reference in the running game; no file of the game is copied.

## The three named suits

Each is the ordinary suit of its kind and enhancement with one gift more: an enchantment the game itself puts on armor for people, taken by its identity. Nobody sells them; where each lies
is in [SPRINT-05-LOOT.md](SPRINT-05-LOOT.md).

| Suit | Like | Gift | The game's enchantment | Kind of bonus |
|---|---|---|---|---|
| Stagrunner | Studded Leather Barding +1 | +5 Stealth | ShadowArmor `d64d7aa52626bc24da3906dce17dbc7d` | competence |
| Cartguard | Breastplate Barding +1 | +4 on saves against fear | KingsHeartEnchant `35c2191e8fb0e1749b79fdb5a4b5e5ed` | morale |
| The Last Outrider | Full Plate Barding +3 | cold resistance 10 | ColdResistance10Enchant `c872314ecfab32949ad2e0eebd834919` | the best resistance counts |

Their pictures are the mod's own drawings (`assets-source/barding`, drawn by `make_icons.py`, rendered by `scripts/Export-BardingIcons.ps1`), with no part of the game's or anybody else's
art. If one cannot be read, that suit keeps the picture of its kind.

## Where they are sold

| Merchant | Table | Suits |
|---|---|---|
| Oleg, at the first visit and later | `f720440559fc00949900bfa1575196ac` | two Leather, two Studded Leather |

The rest is with Verdel, the smith of the capital ([SPRINT-04-COMMERCE.md](SPRINT-04-COMMERCE.md)). Until the whole is ready the rows stay shut (`BardingOffer.Open`): an ordinary game has no suit for sale.
