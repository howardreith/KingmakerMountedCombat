# Cavalier outfit candidates (E1)

Three kitbashes from the game's own parts, photographed on the creation screen. **The owner chose B** on 2026-12-25, and B is now the
class's own outfit. A and C stay only for the pictures.

## The class's outfit

`CavalierClassBlueprints.Clothe` gives the class B's parts and colors 22 / 18 from the table below, at character creation, at level-up and
in the game, for men and women. When the game does not know one of the ten parts, the class keeps all of the Fighter's clothes and colors,
as before. The registration log says which: `outfit=B harness`, or the Fighter's and the missing part.

- **Loading.** The builder looks the parts up and never loads one. The Fighter's own link object is used for the tunic. No game class holds
  the other parts, so the Cavalier has its own link objects for them. No list or link of another class is changed.
- **Races.** Every race gets the same five parts on its own skeleton, as with the Fighter's tunic.
- **Colors.** The parts use the Fighter's 35 colors, so the color pickers offer the same choice as before; only the default changed.
- **Saved Cavaliers.** A save holds the two color numbers of the clothes, not the clothes. An older Cavalier loads in the new outfit with
  the colors saved with that character (the Fighter's old default, if none was picked).
- **Multiclass.** The game's own rule stands: the class with the most levels gives the clothes, unless one is marked as preferred.
- **Class not offered.** The outfit is only on the Cavalier class itself, so nothing shows while the class is not on the list.

Colors are `PrimaryColor / SecondaryColor`, the ramp numbers of the garment's own color profile. Plate has no profile and stays steel.
The shared `EquipmentEntities` list is empty in all three, which drops the Fighter's backpack and bedroll.

## A. Surcoat over plate (closest to picture 2)

Colors 18 / 22: amber orange with red trim. To try on the color pickers: 17 / 22 (browner), 19 / 23 (more golden).

| Part | Man | Woman |
|---|---|---|
| Paladin garment, `EE_Paladin_{M,F}_Any_Colorize` | `9f43e8be7314022499f8f76f56977c2b` | `23fa96b76f9b50d4db65b4d681971203` |
| Paladin belt, `EE_PaladinAccesories_{M,F}_Colorize` | `fe7228f8fe2674e44810a869fde98f25` | `6023436ccc939ca47b240ca6c26a31a1` |
| Holy plate pauldrons, `EE_Spaulders_FullplateHoly_{M,F}` | `72d1be932ef5e504ca23d046599d4881` | `8ac9a0cc7434a1142a3fb3eaef99642e` |
| Holy plate gauntlets, `EE_Gloves_FullplateHoly_{M,F}` | `81ee997389d3ae248b26558dd195fe26` | `ec661cb9255cd4d469f641e736af1f7a` |
| Knight's greaves, `EE_Boots_Fullplate_{M,F}_1` | `cd93b3f182d542d4d8a4b46a7da87e4f` | `c54f49e75f8c9a34891349b2761ce701` |

Why a mounted knight: a long surcoat split in front for the saddle, over plate on shoulders, hands and legs.
Risks: the longest skirt, so the likeliest to cut into a saddle or a tail. In the preview a dark tip of each knee piece pokes through
the back of the woman's skirt. It shares its garment with the Paladin.

## B. Harness (the most armor)

Colors 22 / 18: red tunic, amber sash and hem.

| Part | Man | Woman |
|---|---|---|
| Fighter tunic, `EE_Fighter_{M,F}_Any_Colorize` | `551682302c6f9b146b7657c52b5cabac` | `d771acb96d986484dbd006a78a65cdba` |
| Fighter belts and sash, `EE_FighterAccesories_{M,F}_Colorize` | `ee223a40b07047d49af833d7b37fa1a5` | `3375e29a9cb86694ab03ec85d6f980f7` |
| Breastplate with pauldrons, `EE_Armor_FullplateChestOnly_{M,F}` | `8fb44557ca06c51449fbcd3ba57f9f6e` | `c4bebdc17f1fa9f4b969e90565941e8f` |
| Knight's gauntlets, `EE_Gloves_Fullplate_{M,F}_1` | `535419869ab5ff2448556c6bf320cc6a` | `b6ddd325cc180834e91007d8f6f0b07e` |
| Knight's greaves, `EE_Boots_Fullplate_{M,F}_1` | `cd93b3f182d542d4d8a4b46a7da87e4f` | `c54f49e75f8c9a34891349b2761ce701` |

Why a mounted knight: a cuirass, gauntlets and greaves over a short skirt that leaves the legs free to ride.
Risks: the steel hides most of the color, and there is no tabard. The pauldrons stand high at the neck and may cut long hair.

## C. Lion coat (the only one with a device)

Colors 6 / 0: red and beige. This garment has its own eight ramps (beige, black, blue, brown, green, purple, red, white): no orange.

| Part | Man | Woman |
|---|---|---|
| Plain clothes, only the trousers show, `EE_DefaultCloth_{M,F}` | `ee8526aaec30e2b40b4b9b5d5328958b` | `f367c278f5c707e4bb05586ec1fe7e04` |
| Quilted coat with a lion shield, `EE_Armor_PaddedRoyalLionColorize_{M,F}_Any` | `b02bf2e6ccda54e428b8cb09ae9a74d2` | `e5467dad62c7ca045828895459216328` |
| Holy plate pauldrons, `EE_Spaulders_FullplateHoly_{M,F}` | `72d1be932ef5e504ca23d046599d4881` | `8ac9a0cc7434a1142a3fb3eaef99642e` |
| Holy plate gauntlets, `EE_Gloves_FullplateHoly_{M,F}` | `81ee997389d3ae248b26558dd195fe26` | `ec661cb9255cd4d469f641e736af1f7a` |
| Knight's greaves, `EE_Boots_Fullplate_{M,F}_1` | `cd93b3f182d542d4d8a4b46a7da87e4f` | `c54f49e75f8c9a34891349b2761ce701` |

Why a mounted knight: a coat of arms on the chest, over a knee-length split coat with plate limbs.
Risks: the lion may suggest the Order of the Lion to a Cavalier of another order. The coat is a piece of padded armor, so it reads
lighter than A and B.

## Risks they share

- Worn body armor has the same layer (200) as the plate pieces, so greaves or pauldrons can stay visible with light armor.
- Two item gloves in the game use the holy gauntlets. Taking such gloves off can also take the outfit's gauntlets off until the
  character is drawn again (A and C).
- Only humans were previewed or photographed. Dwarves, gnomes, halflings and half-orcs use the same meshes on their own skeletons, and a tiefling's tail
  may cut a long skirt. Riding, walking and fighting were not looked at. The full matrix is for later, as the owner said.

## How the ids were checked

All 22 different ids were checked against the installed game's files, without starting it:

1. `Kingmaker_Data/StreamingAssets/Bundles` holds `resource_<id>` with its manifest, and the manifest names the part in the table.
2. The bundle opens and holds an equipment entity of that name; its layer and color profile were read from it.
3. The id is in the `BlueprintLibrary` table in `sharedassets1.assets`, through which the game finds a resource.

The class builder checks again at every start (see above). So does the photo build: an id the game does not know is logged, and the clothes
stay as they were.
A still preview was drawn from the same meshes, textures and ramps for a human man and woman. It is a drawing, not the game's picture,
and it is not in the repository because it holds the game's art.

## The photo build

`CavalierOutfitPhoto.PhotoBuild` is `false`: nothing of it runs and the class wears its own outfit, B. A photo build needs, on a branch
that is never merged:

1. a commit that sets `CavalierOutfitPhoto.PhotoBuild` to `true`;
2. a later commit that sets only `CavalierClassService.OfferedInOrdinaryPlay` to `true`, as for every private build. Without it the class
   is not on the list.

In the game: New Game, go on to character creation, choose a human, and take the Cavalier on the class page. Then

| Keys | Shows |
|---|---|
| Ctrl+Shift+1 | A |
| Ctrl+Shift+2 | B |
| Ctrl+Shift+3 | C |
| Ctrl+Shift+0 | the class's own clothes (B) |

Use the digits above the letters, not the number pad. Man or woman is the screen's own gender choice on the race page; the outfit stays.
The mod's log names each outfit shown. Wait until the figure has been drawn again, then take the picture: A, B and C as a man, then as a
woman. Leave the screen without finishing the character, so no game starts and nothing is saved.

A color picked by hand on the screen is replaced by the next key.

## The guarded run

`cavalier-outfit-photo` takes the six pictures itself from an ordinary build: neither `PhotoBuild` nor `OfferedInOrdinaryPlay` is changed.
The photo build above stays as the way by hand.

Since B is the class's own outfit, the pictures of B show what a player gets: the same parts, link objects and colors.

Its first run (`cav08-outfit-photo-01`) showed the men right and the women flat brown. That was a fault of the photo code, not of the
outfits: it loaded every part of a candidate itself, the woman's too, while the man was shown. A man's part and a woman's share their
textures. When the creation screen drops the man's part it unloads its textures, except those of parts the screen loaded itself, so the
woman's parts lost theirs. The photo code now leaves the loading to the screen, and a picture is refused when a part has lost a texture.

Its second run (`cav08-outfit-photo-02`, on DATA, commit `6c3566b7`, 2026-12-25) passed: six pictures, men and women right, everything given
back. The owner chose from these pictures. The class still wore the Fighter's clothes then, so that run does not show the class's own outfit.

A run now also records, before it dresses anything, what the class itself wears on the man (`own`): it must be exactly B, drawn, with every
texture and in 22 / 18. The reader requires that record, so it no longer accepts the results of the two runs above; their verdicts stand
with the reader of their own commits. No run with this check has been made yet.

It is the main menu run `cavalier-private-publication` with the class kept listed for longer. It opens the game's own New Game creation
screen from the main menu, takes the default portrait and a human, clicks the Cavalier on the class page, reads the class's own outfit, and dresses the figure in A, B
and C as a man and then as a woman. A picture is taken only when the figure on the screen has exactly the candidate's parts and colors, every
texture of its parts is loaded, its mesh and its texture have been rebuilt, and that has stood for 30 drawn frames and a second. Then the present clothes go back, the screen
is cancelled as a player cancels it, and the class is taken off the list. No game starts, no character is finished, nothing is saved or
loaded. The New Game pages before character creation are left out because they write the player's difficulty settings.

The pictures are `outfit/A-man.png` to `outfit/C-woman.png` in the run's own evidence folder. `scripts/runtime/CavalierOutfit.ps1` reads them
again and refuses a missing, changed, repeated, wrongly sized or wrongly named one.
