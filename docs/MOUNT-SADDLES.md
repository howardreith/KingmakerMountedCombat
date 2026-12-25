# Saddles for the Bear, the Boar and the Riding Dog

Owner's order of 25 December 2026, after playing the alpha: the riders' split legs look too silly to release; once a companion is large enough
for its owner to ride, it wears a saddle and the rider sits in it. The Riding Dog's older pad is to be improved as well.

State: built and tested offline. **Not yet run in the game.** Branch `codex/mounted-combat-saddles`, on top of the left-handed riders (#138).

## What changes

- A Bear or Boar companion wears a saddle exactly while the size rule lets its owner ride it, mounted or not. The owner's own size counts, not a
  spell's: the saddle does not vanish because its owner is a wolf for a minute. An animal that shrinks loses it; a polymorphed animal has none.
- A rider on a saddled Bear or Boar sits higher, thighs forward and shins down beside the coat.
- The Riding Dog wears the same saddle in place of the pad. Its riders keep their seat.
- The Horse and the Mammoth are unchanged.
- Drawing only. The rider's place for the rules, reach, profile identities and saves are untouched; nothing of the saddle is saved.

## How

- `Domain/SaddleFit.cs` cuts the saddle, its flaps, bags and bedroll out of the Horse's tack mesh (`horse_riding_equip`) and leaves reins, girth,
  bridle and stirrups. It lays that shape on another animal, pushes it outward where the coat is wider, fills the gap under the raised seat with a
  pad, and binds it to the seat's bone; only the lower ends of the flaps follow the nearest coat.
- `Integration/MountSaddleService.cs` reads the Horse's model from the player's own installation, once, and looks at its animals twice a second. Mesh,
  material and textures are copies of our own, because the game unloads a model's bundle with everything in it. **No game asset is in this repository
  or in the package.**
- The fit uses the animal's stored pose, so every view of one animal gets the same saddle. One fit per animal, rider size (Small or Medium) and
  animal size.
- If the Horse's tack or the animal cannot be read (another mod replaced the model, for example), one warning is logged, there is no saddle, and the
  rider keeps the older bareback seat. The Riding Dog then keeps its pad.

## Numbers

| | Medium rider | Small rider | Riding Dog |
|---|---|---|---|
| Saddle size, of the Horse's | 0.90 | 0.55 | 0.50 |
| Seat above the back | 0.30 of the size | 0.30 of the size | 0.05 |
| Hips above the seat | 0.30 of a thigh | 0.30 of a thigh | declared seat, unchanged |

Thighs 30 degrees out and 35 down, shins 12 degrees back; a shin swings outward only as far as the measured coat needs.

Spread of the legs (angle between the lines from hip to foot, seen from ahead), from the measured rigs and coats:

| Pair | Bareback | In the saddle |
|---|---|---|
| Human on a Large Bear / Boar | 105 / 92 | 76 / 68 |
| Elf on a Large Bear / Boar | 101 / 89 | 80 / 73 |
| Dwarf on a Large Bear / Boar | 143 / 119 | 31 / 31 |
| Halfling on a Medium Bear / Boar | 137 / 119 | 56 / 42 |
| Gnome on a Medium Bear / Boar | 117 / 105 | 73 / 65 |

These are computed, not seen in the game.

## Checks

- Unit tests `SaddleFitTests`: what the cut keeps, clearance, weights, refusals, legs of five bodies on two animals in three sizes, and the spread above.
- Seat harness: a rider follows the saddle's height and returns to the bareback seat when the saddle goes.
- Every `observe seat` row now records the saddle, and `BarebackSeatChecks.ps1` requires it exactly when the size rule allows the owner, drawn with
  its animal, and the hips at the saddle's height. The bounds on feet, knees, shins, skin depth and symmetry are the older ones, unchanged.
  Measurements of the animal's coat leave the saddle out.

## Open

- Everything in the game: how it looks, movement, growth and loss, save and load, area change, left-handed riders, other mods.
- A saddle for the Mammoth, after a look at its human rider in the game.
- Whether the owner wants the saddlebags and the bedroll. They come with the Horse's tack and are kept for now.
- Between a change of size and the next check (half a second at most) the saddle is the old one.
