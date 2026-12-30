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
- **What it costs.** One mesh for each kind of animal, class and opening, one picture for each surface, made the first time and kept. A picture is computed beside the game,
  so the first suit shows about half a second later and the game does not stop for it. The game copies the material for every part of a view and throws no copy away; the service does that for
  its own parts. No work each frame.

| Contract | How |
|---|---|
| BD07A1 | plan `barding-drawn`: every class worn twice, ridden and alone, taken off; a Riding Dog in its own leather beside it |
| BD07A2 | the same plan: the seat's body and the rider's bones with and without armor, the armor's points inside the drawn rider, and the same for a panel that nobody cut open for the legs, which must be found |
| BD07A3 | the same plan: drawing switched off, a model that counts as unreadable, another shape, grown; `tests/BardingShapeTests.cs`: bodies that must be refused |
| BD07A4 | the same plan: counts of meshes, materials, pictures and parts in the whole game after repeated changes. Time and memory each frame: with Sprint 06's comparison |

`scripts/Test-BardingRenderer.ps1` tries the plan's reader on sound and broken records.

### The first three bodies

`barding-pilot` is one game with a Horse, a Bear and a Smilodon, in each of the three classes: alone, ridden, riding, striking and charging; the Bear and the Smilodon also while they are too
small for their rider, all three grown, dead and raised, and the Horse in the three named suits. `scripts/runtime/Assert-BardingBodies.ps1` reads this plan and the later ones for the other
animals, and `scripts/Test-BardingPilot.ps1` tries it on runs made up from each plan's own steps.

| Contract | How |
|---|---|
| BD07B1 | shapes and surfaces by numbers; whether they can be told apart from where one plays is for eyes, on the pictures `barding-draw-*-play.png` |
| BD07B2 | the same plan; idle, riding, striking, charging, dead, raised and grown, with the pictures the seat steps take on the way. Each ride is measured three times a second, by what the pair is doing: how deep the armor is in the rider and how far it is off the coat, the worst of each. That is a sample, not every frame of a blow |
| BD07B3 | the armor against the rider in each class before, during and after a fight, how each part of it lies on the coat, and the seat with the armor hidden and shown; no seat threshold is touched |
| BD07B4 | the counts at the end of the plan; time and memory with and without the drawing: `barding-seen` in Sprint 08 |

The owner's own judgment of the look is a separate decision and is not in any of these.

### The first game

`barding-drawn` on the laptop, commit `a15eb966` (job 52686490319): the game passed, the reader refused the run on four points. The armor sat on the Horse and the Riding Dog in all three
classes, ridden and alone. The reader was wrong to ask for the same material object after each change, because the game copies it, and an armor widened by twelve centimetres passes right through
a leg, so three widths are asked now. The pictures and the numbers also showed three faults of the armor itself: the paint was far too bright in the game's light, copies of its materials piled
up, and the first suit of a kind stopped the game for up to 0.4 seconds. These are corrected; the next game has to show it.

### The second game

Commit `687739b5` (job 52712753876, laptop): `kmtest` said unknown, the evidence recovered from the laptop says test-failed. One check was refused: the armor widened on purpose was not found
inside the rider at all, because widening pushed it out past the boots. The plan now asks for a panel nobody cut open for the legs. Everything else passed: the pictures of leather, mail and plate on the
Horse are clearly different, the saddle is free, and the rider sits as before.

**A small flaw in it:** the game's own reins run down the Horse's shoulder. Under plate they lie below the front piece and show through it in two places as long as a thumb beside the rider's
knee. It is seen in the close-up pictures only. The reins hang from the head and move with it, so no fixed plate stays clear of them in every pose; the remedy would be to leave them out where the armor lies, which means changing the Horse's own model, and that is not done here.

### Not shown by these

A cold load and an area change with armor on (the save plans of Sprint 02 carry a suit over both and will record what is drawn), and how it looks: that is for eyes, on the pictures of a run.
The armor against the rider is asked of standing and riding poses, not of every frame.
