# Sprint 07: the armor as it is drawn

Looks only. The suit in the animal's armor slot is the whole of the rules (Sprints 02 to 06), and every number, order, save and trade is the same with and without the picture of it. Nothing
here holds up an equipment release; a body on which no armor fits is drawn as it was.

## Renderer: one armor, on and off

`BardingAppearanceService` looks twice a second at the companions of the player's own people, and at nobody else. For each that wears a suit it hangs one extra renderer beside the animal's
coat, on the animal's own bones. It asks the armor slot what is worn; it keeps nothing of its own, and no save carries anything of it. The renderer goes with the view.

- **The shape is made, not modelled.** `BardingShape` lays the armor on the animal's stored standing pose: it feels the trunk from the spine outward, slice by slice, leaves out head, neck and
  legs, smooths what it feels and draws cloth, mail or plates a finger's breadth outside it. Each point is held by the bones of the coat below it, so it moves as the coat does. `BardingFits`
  says for each kind of animal where its back is and where the armor begins and ends. The game's models are only read, in memory; none is changed, and none is in this repository.
- **The surfaces are original.** `BardingPaint` draws them with code: leather, rings, mail and plate, and one each for Stagrunner, Cartguard and The Last Outrider. The material is a copy of the
  animal's own with another picture, so light, fog and fading treat it like the animal; the animal's own material stays as it is.
- **The class makes the look.** Light is a leather or ring cloth, medium mail panels, heavy segmented plates. Magic alone changes nothing.
- **The saddle keeps its place.** An animal with tack has an opening under saddle and thighs, measured from its saddle size; one without has a closed back.
- **It is never the animal.** `RidingDogTackService.BodyRenderer`, which finds the coat for saddles and seats, and the test host's measures pass it over.
- **When it cannot be done.** A model that cannot be read, other bones than the stored model's, a shape that is refused: one line in the log for each, no armor, and the suit works. An odd view
  is not tried again, the next view of that animal is. In another shape there is no armor, as the game switches the slot off.
- **What it costs.** One mesh for each kind of animal, class and opening, one picture for each surface, made the first time and kept. No work each frame.

| Contract | How |
|---|---|
| BD07A1 | plan `barding-drawn`: every class worn twice, ridden and alone, taken off; a Riding Dog in its own leather beside it |
| BD07A2 | the same plan: the seat's body and the rider's bones with and without armor, the armor's points inside the drawn rider, and the same for an armor a hand's breadth too wide, which must be found |
| BD07A3 | the same plan: drawing switched off, a model that counts as unreadable, another shape, grown; `tests/BardingShapeTests.cs`: bodies that must be refused |
| BD07A4 | the same plan: counts of meshes, materials, pictures and parts in the whole game after repeated changes. Time and memory each frame: with Sprint 06's comparison |

`scripts/Test-BardingRenderer.ps1` tries the plan's reader on sound and broken records.

### Not shown by these

A cold load and an area change with armor on (the save plans of Sprint 02 carry a suit over both and will record what is drawn), and how it looks: that is for eyes, on the pictures of a run.
The armor against the rider is asked of standing and riding poses, not of every frame.
