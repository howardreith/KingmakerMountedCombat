# The catalog of barding

Twenty-five ordinary suits, which the merchants sell, and four named ones, which are found. The source is `src/KingmakerMountedCombat/Domain/BardingSuits.cs`; `scripts/Test-BardingCatalog.ps1` holds this table and the shop plans against it.
Every suit is one real item in the wearer's own armor slot, cannot be stacked, can be taken off, and is never found as random loot.

| Suit | Identity | Training | Armor | Dexterity up to | Check | Price | Sold for | lb. |
|---|---|---|---|---|---|---|---|---|
| Leather Barding | `14a227093a21b7f73c8b5fe05329c937` | none | +2 | +6 | 0 | 40 | 10 | 30 |
| Studded Leather Barding | `1a933910cf6030989a79e3e27a467754` | light | +3 | +5 | -1 | 100 | 25 | 40 |
| Studded Leather Barding +1 | `5be12256ce91e8322911a0c8d7a3d1b9` | light | +4 | +5 | 0 | 1,250 | 312 | 40 |
| Studded Leather Barding +2 | `53e859268b33afad169a1474b1aa0653` | light | +5 | +5 | 0 | 4,250 | 1,062 | 40 |
| Studded Leather Barding +3 | `b2f8995b1ea94be4f526dbb7b4ea383a` | light | +6 | +5 | 0 | 9,250 | 2,312 | 40 |
| Studded Leather Barding +4 | `d272b21b7dfaa90f113d846e0587cd85` | light | +7 | +5 | 0 | 16,250 | 4,062 | 40 |
| Studded Leather Barding +5 | `6b2234dd3b0bf60c9b7c2c371f6c96a6` | light | +8 | +5 | 0 | 25,250 | 6,312 | 40 |
| Chain Shirt Barding | `78d27fca6e096596e89cf22056b5d743` | light | +4 | +4 | -2 | 400 | 100 | 50 |
| Chain Shirt Barding +1 | `2093ef9a7dd679e8054f3ff4c7de02ee` | light | +5 | +4 | -1 | 1,550 | 387 | 50 |
| Chain Shirt Barding +2 | `4e62cdaed22c203b2ab8f1c67f597e21` | light | +6 | +4 | -1 | 4,550 | 1,137 | 50 |
| Chain Shirt Barding +3 | `5e2bfd4d6c9b09574cf967a5118ca7a0` | light | +7 | +4 | -1 | 9,550 | 2,387 | 50 |
| Chain Shirt Barding +4 | `3754e12f254eec709e10362e81bf24c2` | light | +8 | +4 | -1 | 16,550 | 4,137 | 50 |
| Chain Shirt Barding +5 | `c262ab8edbd96f6839b62e477abbc3bd` | light | +9 | +4 | -1 | 25,550 | 6,387 | 50 |
| Breastplate Barding | `290dad4a3d51c1b1b7a1226f6fccf2ad` | medium | +6 | +3 | -4 | 800 | 200 | 60 |
| Breastplate Barding +1 | `140991e7f20188d0db5b06a721749c8d` | medium | +7 | +3 | -3 | 1,950 | 487 | 60 |
| Breastplate Barding +2 | `b13fcc277e2441a5ffb36d003bf9ea1b` | medium | +8 | +3 | -3 | 4,950 | 1,237 | 60 |
| Breastplate Barding +3 | `da97c92b5073976ad9e2037611d7c348` | medium | +9 | +3 | -3 | 9,950 | 2,487 | 60 |
| Breastplate Barding +4 | `7182cea3c11ba7f27e4e99cba695c448` | medium | +10 | +3 | -3 | 16,950 | 4,237 | 60 |
| Breastplate Barding +5 | `6643dc56cebf0d7aa26e2b613bbc5b7a` | medium | +11 | +3 | -3 | 25,950 | 6,487 | 60 |
| Full Plate Barding | `9ed54d2df18439da00c29efdca719e9a` | heavy | +9 | +1 | -6 | 6,000 | 1,500 | 100 |
| Full Plate Barding +1 | `464f3a69800f5f1fc8ce193608eca1e1` | heavy | +10 | +1 | -5 | 7,150 | 1,787 | 100 |
| Full Plate Barding +2 | `db33640e24e63539be9ec990739c9dc5` | heavy | +11 | +1 | -5 | 10,150 | 2,537 | 100 |
| Full Plate Barding +3 | `41578dd782d10d293291e378b8a222cc` | heavy | +12 | +1 | -5 | 15,150 | 3,787 | 100 |
| Full Plate Barding +4 | `4e68fc8c10049c05a963abaa47249a37` | heavy | +13 | +1 | -5 | 22,150 | 5,537 | 100 |
| Full Plate Barding +5 | `c8fbf93d233c3685fb7bb8c9feec6682` | heavy | +14 | +1 | -5 | 31,150 | 7,787 | 100 |
| Stagrunner | `9f02805c56462ebf2ee3a783439e6c66` | light | +4 | +5 | 0 | 2,250 | 562 | 40 |
| Cartguard | `9b5900e0cc020332de6430ac46ee0509` | medium | +7 | +3 | -3 | 2,950 | 737 | 60 |
| The Last Outrider | `df4f8d2cd280e075d5b3c6e307d66731` | heavy | +12 | +1 | -5 | 18,150 | 4,537 | 100 |
| The King's Courier | `a8655d77220e123dfc042b590a242ac2` | light | +9 | +4 | -1 | 37,550 | 9,387 | 50 |

"Armor" and "Check" are as worn, with the magic. The magic is the game's own armor enhancement (+1 `a9ea95c5e02f9b7468447bc1010fe152`, +2 `758b77a97640fd747abf149f5bf538d0`,
+3 `9448d3026111d6d49b31fc85e7f3745a`, +4 `eaeb89df5be2b784c96181552414ae5a`, +5 `6628f9d77fd07b54c911cd8930c0d531`), and any of them eases the check penalty by 1 altogether.
Each is checked for its type, identity and number before anything is added to the game. If anything of the later part is missing or another one (the chain shirts above plain, all of +4 and +5, and The King's Courier),
that whole part stays away with a line in the log: no half catalog is sold, and the seventeen suits of the older drafts work as before. If anything of those seventeen is, there is no barding at all. A magic suit costs 150 gold for the work and 1,000 times the square of its bonus more.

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

## The four named suits

Each is the ordinary suit of its kind and enhancement with one gift more: an enchantment the game itself puts on armor for people, taken by its identity. The game has no armor for people with freedom of movement, so that gift is an enchantment of the mod's own around the game's own lasting effect, and the animal alone has it: not its rider. Nobody sells them; where each lies
is in [SPRINT-05-LOOT.md](SPRINT-05-LOOT.md).

| Suit | Like | Gift | The game's enchantment | Kind of bonus |
|---|---|---|---|---|
| Stagrunner | Studded Leather Barding +1 | +5 Stealth | ShadowArmor `d64d7aa52626bc24da3906dce17dbc7d` | competence |
| Cartguard | Breastplate Barding +1 | +4 on saves against fear | KingsHeartEnchant `35c2191e8fb0e1749b79fdb5a4b5e5ed` | morale |
| The Last Outrider | Full Plate Barding +3 | cold resistance 10 | ColdResistance10Enchant `c872314ecfab32949ad2e0eebd834919` | the best resistance counts |
| The King's Courier | Chain Shirt Barding +5 | freedom of movement while worn | the mod's own `24e28456f0278b345a3f41036a5d8c42`, which puts the game's FreedomOfMovementBuffPermanent `235533b62159790499ced35860636bb2` on the wearer | immunities, each counted by its source |

Their pictures are the mod's own drawings (`assets-source/barding`, drawn by `make_icons.py`, rendered by `scripts/Export-BardingIcons.ps1`), with no part of the game's or anybody else's
art. If one cannot be read, that suit keeps the picture of its kind.

## Where they are sold

| When | Merchant | Suits | On his table in all |
|---|---|---|---|
| From the first visit | Oleg, `f720440559fc00949900bfa1575196ac` | two Leather, two Studded Leather | 2 designs |
| As soon as the capital can be entered | Verdel, `7de959347266092448d8a72089ef9778` | two of each of the five plain suits, one of each +1 | 9 designs |
| Varnhold Vanished has begun | Verdel | one of each +2 | 13 |
| The Twice-Born Warlord has begun | Verdel | one of each +3 | 17 |
| War of the River Kings has begun | Verdel | one of each +4 | 21 |
| Irovetti has fallen in the palace | Verdel | one of each +5 | 25 |

Nothing that was bought comes back, and a suit that was sold to a merchant stays on his table. A campaign of an older review build, whose first two deliveries had no chain shirts, gets the missing ones once.
How this works is in [SPRINT-04-COMMERCE.md](SPRINT-04-COMMERCE.md). The rows are open in every ordinary game (`BardingOffer.Open`); only the older test plans shut them.
