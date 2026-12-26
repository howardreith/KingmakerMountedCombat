# Cavalier alpha: gestures and effects (item D2)

Each active Cavalier ability borrows a cast gesture and an effect from a stock ability of Kingmaker 2.1.7b. No action type, cost, range,
target or rule changes. Mounted Charge belongs to another part of the mod and keeps its look. The times come from the effect assets
themselves; how it all looks is judged in the game.

## Table

The gesture is the one the cavalier shows.

| Ability | Action | Stock donor | Gesture | On the cavalier | On the targets | How long it stays |
| --- | --- | --- | --- | --- | --- | --- |
| Challenge | swift | Slayer's Studied Target: `SlayerSwiftStudyTargetAbility` 90fdfeb61368f15488031bee72ab7c18 and `SlayerStudyTargetBuff` 45548967b714e254aa83f23354f174b0. Mark: `SmiteEvilBuff` b6570b8cbb32eaf4ca8255d0ec3310b0 | Point | the gesture | a flash (`Command00`), then the Smite Evil mark (`SmiteEvil00_Debuff`) | flash: up to 2 seconds. Mark: as long as the challenge, also after a save and load |
| Knight's Challenge | swift | as Challenge | Point | as Challenge | as Challenge | as Challenge |
| Glorious Challenge | swift | as Challenge | Point | as Challenge | as Challenge | as Challenge |
| Tactician, 11 feats | standard | Tactical Leader: `TacticalLeaderFeatShareAbility` f1c8ec6179505714083ed9bd47599268 | Omni | `Bless00_Aoe` | `Bless00` on each ally who receives the feat | about 3 seconds; about 1 second on allies |
| Tactician (swift), 11 feats | swift | as Tactician | Omni | as Tactician | as Tactician | as Tactician |
| Lion's Call | standard | `GoodHope` a5e23522eda32dc45801e32c05dc9f96 | Omni | `GoodHope00_Aoe` | `GoodHope00` on the cavalier and each ally | up to 3 seconds |
| For the King | swift | Glory domain: `GloryDomainGreaterAbility` c89e92387e940e541b02c1969cd1fe2a and `GloryDomainGreaterBuff` ad66d8c8e4d6e314c8f2f1f41efeee64 | Self | `Heroism00` | `Heroism00` on each ally | up to 3 seconds |
| Braggart: Dazzling Display | standard | gesture: Persuasion, `PersuasionUseAbility` 7d2233c3b7a0b984ba058a83b736e6ac. Effect: `DazzlingDisplayAction` 5f3126d4120b2b244a95cb2ec23d69fb | Directional (unchanged) | `Bane00_Aoe` (unchanged) | the stock Shaken effect (unchanged) | on foes: while they are shaken |
| Moment of Triumph | free | Inspire Greatness: `InspireGreatnessEffectBuff` ec38c2e60d738584983415cb8a4f508d | Omni | `InspireCompetence00_Buff` | none | the whole round |
| Blaze of Glory | standard | gesture: `DivinePower` ef16771cb05d1344989519e87f25b3c5. Effect: Rage, `RageSpellBuff` 6928adfa56f0dcc468162efde545786b | Omni | `Rage00_Cycle`, fire on the body | none, also not on the mount | as long as the blaze |
| Danger Ward: Fortitude, Reflex, Will | standard | `ProtectionFromEvilCommunal` 93f391b0c5a99e04e83bbfbe3bb6db64 | Omni | `ProtectionFromEvil00`, as an ally | `ProtectionFromEvil00` on each ally | about 1.5 seconds; the buff icon shows the rest of the minute |

Four choices to know about:

- The Slayer's own effect plays once and ends within two seconds, so it cannot be the lasting mark. The stock mark that stays is Smite Evil's.
- The stock Studied Target shows no gesture of its own: its blueprint names Point, and the game plays nothing beside a swift ability unless the
  blueprint asks for it. The Cavalier's challenges ask for it and show Point.
- The stock Dazzling Display swings the weapon. The Cavalier's needs no weapon, so it keeps the Persuasion gesture it already had.
- The buffs that name no active ability (Demoralized, the two Glorious Challenge buffs, Foolhardy Rush, the banner and the toggles) still show nothing on the body.

## Timing

- **Swift and free abilities** act at once, as before, in real time and in turn-based mode. The gesture plays beside them. The game skips it
  while the cavalier walks or another animation plays; the ability and its effects still work. The game itself gives every swift and free
  ability the same touch, whatever its blueprint names. The mod sets the gesture above on the Cavalier's own; if a game update prevents
  that, they show the touch and the log says so once.
- **Standard abilities** (Tactician, Lion's Call, Blaze of Glory, Danger Ward) used to act on the first frame. With a gesture they act when
  the cast does, up to about 2 seconds later, as every stock standard ability and as Dazzling Display already do. The round still lasts
  6 seconds from the start of the cast. If the cast is interrupted before that moment, nothing is spent and nothing happens. If
  the game refuses the ability at the very moment it would act, the action is spent but not the daily or combat use. Stock abilities do the
  same. They remain extraordinary: no concentration check and no attack of opportunity.
- **After a load** the game shows every buff's effect again. The challenge mark returns. The short effects flash once more on each ally who
  still holds the buff, as those of stock buffs do.
- **Mounted**: the rider casts with the game's own animation. The mod's riding pose holds only the pelvis and the legs, so the arms are free.
- **A body without the gesture**: a swift or free ability is unaffected. A standard one acts when the cast time ends.

## When something is missing

An effect is looked up when the class registers. A missing donor, or a donor without an effect, leaves the ability without that effect and
adds a line to the class warnings. An effect asset that the game cannot load shows nothing. Neither stops the ability or the class.
