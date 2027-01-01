# Sprint 07: the armor as it is drawn

*Since the review of 2026-12-31* a fourth named suit, The King's Courier, is drawn as a light suit with a trim of its own. Where three are named below, those three were played.

Looks only. The suit in the animal's armor slot is the whole of the rules (Sprints 02 to 06), and nothing here writes a number, an order, a save or a trade. Nothing here holds up an
equipment release; a body on which no armor fits is drawn as it was.

## Renderer: one armor, on and off

`BardingAppearanceService` looks twice a second at the companions of the player's own people, and at nobody else. For each that wears a suit it hangs one extra renderer beside the animal's
coat, on the animal's own bones. It asks the armor slot what is worn; it keeps nothing of its own, and no save carries anything of it. The renderer goes with the view.

- **The shape is made, not modelled.** `BardingShape` lays the armor on the animal's stored standing pose: it feels the trunk from the spine outward, slice by slice, leaves out head, neck and
  legs, smooths what it feels, goes out over a chest or a muscle that would come through between two slices, and draws cloth, mail or plates a finger's breadth outside it. Each point is held by the bones of the coat below it, so it moves as the coat does. `BardingFits`
  says for each kind of animal where its back is and where the armor begins and ends. The game's models are only read, in memory; none is changed, and none is in this repository.
- **The surfaces are original.** `BardingPaint` draws them with code: leather, rings, mail and plate, and one each for Stagrunner, Cartguard and The Last Outrider. The material is a copy of the
  stored model's with another picture, so light, fog and fading treat it like the animal; the animal's own material stays as it is. It is never copied from an animal in the game: the game puts blood
  on a wounded animal's material, and armor first made for that one would have kept the blood for every animal of its kind.
- **The class makes the look.** Light is a leather or ring cloth, medium mail panels, heavy segmented plates. Magic alone changes nothing.
- **The saddle keeps its place.** An animal with tack has an opening under saddle and thighs, of one size for its kind; one without has a closed back, and opens while somebody sits there, because the rider sits on the coat and not on the plates. The Mammoth never
  has a saddle; another companion has none when it is too small for its owner's ordinary size, and an owner made small can ride it all the same. The saddle itself is made larger or smaller
  for its rider and for a grown animal, and the opening is not: whether it is wide enough then is for the pictures and the measures against the rider.
- **Each kind has its own place for it.** What is measured on a model is kept by the model and the kind of animal. The Riding Dog and the game's Dog have one body and two saddles, and the backs
  their armor is cut from lie 18 cm apart.
- **It is never the animal.** `RidingDogTackService.BodyRenderer`, which finds the coat for saddles and seats, and the test host's measures pass it over.
- **When it cannot be done.** A model that cannot be read, other bones than the stored model's, a shape that is refused: one line in the log for each, no armor, and the suit works. An odd view
  is not tried again, the next view of that animal is. In another shape there is no armor, as the game switches the slot off. Whatever goes wrong with a drawing stays in the service, and the
  other services of the mod go on.
- **Off with the mod.** Switching the mod off (Ctrl+F10) takes all drawn armor off at once, because a mod that is off is asked nothing any more; switching it on draws it again.
- **The figure on the equipment page.** The game shows an animal there as a copy of its view, where another mod opens that page for animals. The copy wears what the animal wears, also when the
  suit is changed with the page open.
- **Rider and mount stay two.** A view keeps lists of its parts, of what can be clicked and of the materials that fade and bleed with it, and one that is told of a new part lists everything
  below it, a rider included. Each time the game makes these lists for an animal that is ridden, the rider's parts are taken out again (`MountViewParts`, three hooks behind the game's own
  methods), so an animal that is hidden, with its rider in the saddle or later, does not take the rider along. That holds for the saddles too, which had the same fault. The game hides an animal that is
  swallowed or falls into a pit in this way; the plan hides it by the same call, and nobody was really swallowed in a test.
- **What it costs.** One mesh for each kind of animal, class, opening and surface (so the three named suits have meshes of their own, of the shape of their class), one picture for each surface, made the first time and kept. Shape and picture are computed beside the game, so the
  first suit shows about half a second later. Reading the animal's model once and handing mesh and picture to the graphics card is the game's own time: one new armor for each look, so several
  animals do not add up. Plan and log say how long. The game copies the material for every part of a view and throws no copy away; the service does that for its own parts. Each frame it only looks whether the half second is over
  and whether a copy can go. The three hooks run whenever the game lists the parts of any view: one look at an empty list
  while nobody rides, one comparison for each ridden pair otherwise. An armor put on or taken off has the game list the parts of that one animal again. The service's own clock covers neither.

| Contract | How |
|---|---|
| BD07A1 | plan `barding-drawn`: every class worn twice on a Horse on foot, plate ridden too, all taken off; a Riding Dog on foot in its own leather beside it; leather first made while the Horse bleeds, and clean on it afterwards. Where the game is told to show no blood, the plan says so and only looks at what the service keeps |
| BD07A2 | the same plan: the seat's body and the rider's bones with and without armor; the armor's points inside the drawn rider, by leg and part of the leg, and the same for a panel that nobody cut open for the legs, which must be found at both; how far off the coat, or how deep under it, each of twelve parts and each connected panel of the armor lies, how much of each made piece the coat covers, and the same armor lifted and pressed and one side piece alone moved in and out on purpose, which must be refused; the animal's own lists with its rider in the saddle and after, and the rider in sight, with what can be clicked switched on, while the animal alone is hidden, both ways. Nobody clicked there |
| BD07A3 | the same plan: drawing switched off, the mod's own switch, a model that counts as unreadable, the Horse alone refused as if its skeleton were another one with the Riding Dog dressed beside it, and healed with its next figure, another shape, grown; the figure on the equipment page; `tests/BardingShapeTests.cs`: bodies that must be refused. A model that was really exchanged for one with other bones is not among them |
| BD07A4 | the same plan: meshes, materials, pictures and parts in the whole game, no more than the suits and animals that were shown, after repeated changes; drawn parts without a mark are counted too. Time and memory each frame with and without the drawing: `barding-seen` and `barding-fought` in Sprint 08; ten changes of suit: `barding-swaps`. (Sprint 06's comparison is of bare and suited animals, so of rules and drawing together.) |

`scripts/Test-BardingRenderer.ps1` tries the plan's reader on sound and broken records.

### The first three bodies

`barding-onhorse`, `barding-onbear` and `barding-onsmilodon`, one game each, in each of the three classes: alone, ridden, riding and striking, and in plate also in a charge; the Bear and the Smilodon also while they are too
small for their rider, and in the same leather through a growth for a moment and their lasting one, all three dead and raised, the Horse grown for a moment too (the game alone counts one change of size at a time, from the animal's own, so a spell
adds nothing to a lasting growth), and the Horse in the three named suits. `scripts/runtime/Assert-BardingBodies.ps1` reads these plans and the later ones for the other
animals, and `scripts/Test-BardingPilot.ps1` tries it on runs made up from each plan's own steps. They were one plan first: `cav08-plan-barding-pilot-01` (DATA, `ab9960f3`) **failed** at the Bear's
first blow, because a retrained rider has no weapon in hand; so it showed the Bear in leather only and the Smilodon not at all, and it would not have fitted into the 480 seconds of a game either.

| Contract | How |
|---|---|
| BD07B1 | shapes and surfaces by numbers; whether they can be told apart from where one plays is for eyes, on the pictures `barding-draw-*-play.png` |
| BD07B2 | the same plans; idle, riding, striking, charging, dead, raised and grown, with the pictures the seat steps take on the way. Each ride is measured three times a second and at every swing, by what the pair is doing; the ride in plate begins after the armor was hidden once for the seat: how deep the armor is in the rider and how far it is off the coat, the worst of each. That is a sample, not every frame of a blow |
| BD07B3 | the armor against the rider in each class before, during and after a fight, how each part of it lies on the coat, and the seat with the armor hidden and shown; no seat threshold is touched |
| BD07B4 | the counts at the end of each plan; time and memory with and without the drawing: `barding-seen` and `barding-fought` in Sprint 08; ten changes of suit: `barding-swaps` |

The owner's own judgment of the look is a separate decision and is not in any of these.

### The first game

`barding-drawn` on the laptop, commit `a15eb966` (job 52686490319): the game passed, the reader refused the run on four points. The armor sat on the Horse in all three
classes and on the Riding Dog in leather; ridden was the Horse in plate. The reader was wrong to ask for the same material object after each change, because the game copies it, and an armor widened by twelve centimetres passes right through
a leg, so three widths are asked now. The pictures and the numbers also showed three faults of the armor itself: the paint was far too bright in the game's light, copies of its materials piled
up, and the first suit of a kind stopped the game for up to 0.4 seconds. These are corrected; the next game has to show it.

### The second game

Commit `687739b5` (job 52712753876, laptop): `kmtest` said unknown, the evidence recovered from the laptop says test-failed. One check was refused: the armor widened on purpose was not found
inside the rider at all, because widening pushed it out past the boots. The plan now asks for a panel nobody cut open for the legs. Everything else passed: the pictures of leather, mail and plate on the
Horse are clearly different, the saddle is free, and the rider sits as before.

**A small flaw in it:** the game's own reins run down the Horse's shoulder. Under plate they lie below the front piece and show through it in two places as long as a thumb beside the rider's
knee. It is seen in the close-up pictures only. The reins hang from the head and move with it, so no fixed plate stays clear of them in every pose; the remedy would be to leave them out where the armor lies, which means changing the Horse's own model, and that is not done here.

### The third game

Commit `a726b4a0` (`cav08-plan-barding-drawn-01`, DATA): passed, everything restored. Worn, the armor lay up to 4 cm off the coat in the middle of each part and up to 11 at a hem; with the Horse
hidden alone its former rider stayed in sight, with what can be clicked switched on; the mod switched off took every armor along at once; the figure on the equipment page followed the drawing of the suit, switched off and on; a first suit cost 5 to 8
milliseconds of the game's own time. The pictures showed skin coming through the mail at the chest, which the shape was changed for where the animal stands (between its corners and in motion, see below), and the review asked for more: the rider in the saddle of
an animal that is hidden, each panel for itself, and what lasts through a whole ride. The code has changed for that since, so this game is not of the code as it is now either.

### The fourth game

Commit `462ab56c` (`cav08-plan-barding-drawn-02`, DATA): passed, everything restored. With the Horse hidden alone its rider stayed in sight in the saddle and beside it, 10 of 10 parts, and none of the
rider's parts was in the Horse's lists. Worn, the armor lay up to 4 cm off the coat in the middle of a part and up to 11 at a hem; 8 of its 6284 points were more than 2 cm inside the rider, the
deepest 3 cm. The mail at the chest is clean in the pictures. Read again by the review, this found the blood described above, and that a flat plate could sink under the coat unnoticed. The code and
the questions have changed for both, so this game too is not of the code as it is now.

### The fifth game

Commit `d2957dd5` (`cav08-plan-barding-drawn-03`, DATA): passed, everything restored. No piece of armor on the Horse is covered by the coat by more than a twentieth. This PC's game shows no
blood on characters, so it says nothing about the blood repair. The review then found two faults that this plan cannot show, and both are repaired since: the two dogs shared the place of
whichever was dressed first, and the Mammoth had an opening for a saddle it never has. The plan now also has an armor refused on the Horse alone, because its skeleton counts as another one:
the Horse keeps its suit and stands bare, the Riding Dog beside it keeps its armor, nothing is tried again, and the next figure the game makes of the Horse gets its armor.

### The sixth game

Commit `e2dd31c9` (`cav08-plan-barding-drawn-04`, DATA), with both faults repaired: the game passed and everything was restored, but the run **failed** at its reader, because the plan's own list of
cases lacked the new one about the skeleton. Every single check in it passed, the new one too. The plan now names the case, and the offline tests refuse a plan whose list differs from its reader.

### Three questions that were put wrongly

The first game of the Horse alone (Sprint 07, `pilot`) and Codex's second review showed three, all of the test and none of the armor. No limit was widened for any of them.

- **The seat.** The rider was measured from the ground up, and a standing Horse sways by up to sixteen centimetres with its rider, armor or not. Now the rider is measured on the animal's own bone: the pelvis from the
  chest the saddle hangs on, or the hips from the seat's place on a bare back. The animal breathes between the two looks: in the games so far
  the difference was at most 6 mm on the Horse, 7 on the Bear, 11 on the Smilodon and 13 on the Mammoth, and once 25 on the Dog. The limit is the seat's old 0.05, in the animal's own measure, which is 7.6 cm on a Horse grown to 1.52.
- **A fallen animal.** The armor had to be half as wide as the animal, but a fallen Horse stretches its legs far out. A fallen one is now asked how the armor lies on its coat, by the limits of motion, whether it is the
  same armor, and whether it is still as wide, high and long as at least 0.6 of what it was standing, so that a folded one is refused.
- **Plate on a closed back.** The planted fault moves a plate that hangs at one side only. Without a saddle opening there is none, and the Mammoth's game would have stopped there. It now moves the outer half of the longest band;
  offline, on the stored models, the coat then covers all of it on the Mammoth. `barding-onmammoth-01` (DATA, `cbd02ba7`; game passed, everything restored, **failed** at its reader) showed the same slip in the second planted
  fault, the panel that is moved fifteen centimetres in, and it is repaired the same way: 0.09 of the moved panel was under the coat in the game, offline it is now 0.98.
- **One rule for a planted side panel.** `barding-onwolf-02` (DATA, `04b4f466`; game passed, everything restored, **failed** at its reader) showed the worn armor sound at every look, the two faults of the first game gone; but on the turned wolf the test took a chest
  plate for a side panel and moved it along the body instead of into it. The three planted faults (sunk, loose, concealed) now take the same points, those of one piece in the middle of the armor's length whose outer side looks sideways, and move each along
  the armor's own surface. Offline all three are found in each of 2106 poses of the eleven animals in all three classes, open and closed; by the rule before, 144 times one was missed. The limits are unchanged.
- **The Mammoth's seat.** Its rider sits at a place of their own that hangs on neither a saddle nor a measured back, and the question of the seat knew only those two. In that game the rider sat within 5 mm of the
  place without armor. The question now takes the pelvis in the animal's own frame there, with the same limit.
- **The planted faults on the Mammoth.** `barding-onmammoth-02` (DATA, `96ae4970`; game passed, everything restored, **failed** at its reader). At every standing look at most two of about 6500 points of the worn armor are in the rider and none is deep,
  but the uncut panel that must be found at both legs was once found at 3 and 35 points: this rider crouches at a fixed place and their feet hardly touch the breathing back. `barding-onridingdog-01` (DATA, `1813e19c`; the same
  outcome) found it at 7 and 0: a halfling's legs hang beside a dog and not on it. A flat panel where the calves hang came next; `barding-onridingdog-02` (DATA, `97c7236d`) passed with it, and `barding-ondog-01` (DATA, `97c7236d`; the game passed, the reader refused) found it at 5 points of the right leg where 10 are asked,
  because a rider leans with a moving animal and their legs are then not upright. The planted armor is now a strip that follows each leg from hip to toe, on every animal, and must be found at both legs at every look at a standing pair (the looks three times a second in motion plant nothing). And with the animal standing askew the piece that is moved under the coat was a narrow one from the chest; it must now hang well out at the side.

### What the Smilodon's game found in the armor

`barding-onsmilodon-01` (DATA, `20c080f0`): the game passed and everything was restored, the reader refused it, and rightly. In leather, 0.32 of the armor's lower left rear part lay more than three centimetres under the
coat of the standing cat, where 0.30 is allowed: it reached back to the hind legs, and these press through its edge when the cat stands low. The Smilodon's armor now ends eight centimetres (in the animal's own measure)
further forward. Offline, on the stored model in both standing poses, that part goes from at most 0.27 to at most 0.09. The limit is unchanged, the failed run stays failed, and the plan is played again.

### What the Mammoth's games found in the armor

`barding-onmammoth-02` also holds one true fault, which the planted one had hidden: at the rider's blow in plate 5 of 1699 points, on the left leg, went up to 9.3 cm into the rider, where 8 is allowed. A crouching rider's knee is 11 cm behind the
front rim, and a blow leans further than that. The Mammoth's opening is 0.95 now and no longer 0.75, which takes the front rim 10 cm further away. The limit is unchanged and the plan is played again.

### What the Wolf's game found in the armor

`barding-onwolf-01` (DATA, `ecb69b1a`; the game passed, the reader refused) found two true faults. At the wolf's own bite the rear hem of the mail hung up to 34 cm off the coat, where 28 is allowed; and on the raised wolf the neck's fur lay over the
lower front of the armor, 0.41 of that one part of twelve, where 0.30 is allowed. The rear edge is 4 cm shorter now, and the piece before the chest begins 12 cm lower, below that fur. The limits are unchanged. Measured on the model at the grown wolf's size, over its two
bites, its idle, alert, rising, walking and running clips, at most 0.23 of a panel lies hidden while it stands or rises and 0.48 while it moves (0.33 and 0.52 before), and no hem is more than 17 cm off (27 before). Until then this measurement had shown the Wolf
and the Monitor Lizard in their standing pose alone, because the tool looked for their clips' bones under the wrong root; the Monitor Lizard, measured again, seemed sound by the parts of its armor (0.27 standing, 0.45 moving, 22 cm); by its single pieces it was not, see below.

### What a closer look at all eleven found

Codex's third review showed a blind spot: a side of a plate sunk 15 cm into the Mammoth is found when that side is asked alone, but not by the questions put to the whole worn armor (0.41 of the panel where 0.50 is allowed). The planted faults
prove that the measuring works; they do not prove that every small sunken spot is refused. That the questions refuse a real armor was seen four times: on the Smilodon, twice on the Wolf and at the Mammoth's rider. So all eleven animals were
measured offline once more, in every ordinary clip and by everything the game's test asks, and besides in spots of ten centimetres around each outer point. Where a game had been played, the offline numbers were the game's or a little worse.

- The Boar would have failed its game: in plate the coat covered 0.78 of the uppermost piece before the chest (0.62 allowed), and in leather a hem stood up to 33 cm off the standing coat (20 allowed). The Monitor Lizard as well: 0.82 of its lowest piece
  before the chest was inside its throat. Both have a new cut, before either was played: standing, at most 0.40 of a piece is covered on the Boar and 0.38 on the Monitor Lizard, and no hem is more than 19 cm off. No limit was changed.
- Spots that stay under the coat in every pose are left at the corners of the piece before the chest, behind the tail and where a foreleg meets the body, on Bear, Smilodon, Mammoth, Wolf, Boar and Monitor Lizard; none on the Horse, the Elk, the Leopard and the
  two dogs. These are places where a real strap would lie under the fur too. Whether they please is for eyes.
- That measurement took other points of the armor than the game's test does, and came out slightly over one limit on Bear, Wolf and Mammoth too. It is replaced by the one below.

A change of suit is also timed from the moment the game's slot holds the new one until the animal wears its armor, no longer from the next step of the plan.

### What a slope did to the question, and what is asked now

`barding-onwolf` (OLD LAPTOP, 52877266781, `299e7955`; the game passed, everything restored, the reader **refused** it) found plate on the Wolf under the coat with 0.667 of the armor's upper right front, where 0.30 is allowed standing and 0.55 moving. That was six points of nine. The same look comes out offline from
the Wolf's alert pose, tilted by 32 degrees, point for point: the game tilts the whole animal with the ground, and the test divided the armor into its twelve parts by an upright box around it. On a slope the parts moved over the armor, and that one was a handful of points at the rim
under the turned throat. Tried in eight tilts, seven cuts of the Wolf's plate each had some such rim over the limit, so the ground decided the answer and not the cut. The failed run stays failed.

- **The parts are the armor's own now:** divided once, by the armor as it was made, before any pose, so that a part is the same piece of armor on every ground and in every movement. The limits are unchanged, each part has to answer as before, and so have each panel and each piece. A
  rim of a few points is no longer a part by itself. It lies in a part, a panel and a piece, but each of these is asked at points of its own, and in panel and piece none of the nine was among them; in the parts they count, four in a part of 50 points and five in one of 78: fur over one corner of a plate can pass all three. The six points of that look were on the plate's inner side and its rim, none on its
  outer side (Codex's fifth review found that, and the same look again, on its own). Such corners are for eyes.
- **Offline nearly the same is asked now as in the game** (after a script of Codex's fourth review; it takes the armor as fitted and not through the game's conversion, so a part can have a few points more or fewer; Codex repeated it with that conversion, with the same outcome): in ten frames of every ordinary clip of all eleven animals, in 170 blends of two clips each, in all three classes, on grown animals. That found four spots, and four cuts changed: the
  mail before the chest of both dogs (0.34 in one idle pose, 0.30 allowed), the Monitor Lizard's leather at the belly while it walks (0.60, 0.55 allowed), and on the Wolf the throat, where the coat covered 0.60 of a plate and now 0.49 (0.62 allowed). With them no part, panel or hem of any animal is over a limit there.
- **Four times as many frames show what is left,** for the changed cuts and the Boar, each in a few frames of one clip: the mail before the chest of both dogs in one fidget (0.36, 0.30 allowed) and the Wolf's (7.1 cm, 7 allowed). A game can meet such a frame and be refused for it.
- **Two games did.** `barding-onmonitorlizard` (OLD LAPTOP, 52900342579, `ef0ca910`; the game passed, everything restored, the reader **refused** it): the leather at the belly was 0.60 covered in one of the seven looks while it moved, and in one while its rider struck (0.55 allowed). The game keeps only the greatest values; that these are nine points of fifteen at the belly while it walks comes from the offline frames. The finer frames had shown just that
  frame, and I had left it because the cuts I had tried helped the leather and lifted the plate. A wider search found one that serves all three classes: the rear edge 4 cm of the animal's own measure farther back and the belly a little lower. At four times as many frames and in all blends nothing is over a limit then: the belly 0.47 covered, the plate's
  farthest hem 0.198 of 0.20. That last margin is thin.
  `barding-onboar`, its second game (OLD LAPTOP, 52914299122, `d1ba97ab`; the game passed, everything restored, the reader **refused** it): the lower hem of the mail stood 0.202 off the coat while the Boar breathed, 0.20 allowed. That hem had been left as well (0.204 in the finer frames). A belly line a little higher holds in all three classes: 0.177
  at the most. The rider's legs, for which the first Boar game was refused, were in order in this one up to the case that failed. The failed games stay failed; each new cut has to pass its own.
- The games of Horse, Bear, Smilodon, Leopard, Mammoth, Riding Dog and Dog were passed with the upright parts. Both dogs and the Wolf passed again with the new questions and their new cuts (52907636798, 52910450687, 52903393026), and so did the Boar (52923190077) and the Monitor Lizard (52930756429).

### A rider who turns with the animal

`barding-onboar` (OLD LAPTOP, 52893883807, `2914bf91`; the game passed, everything restored, the reader **refused** it): the armor lies well at every look, but the rider's right foot was 0.058 from where it is without armor, seen from the pelvis, and 0.05 is allowed. In the same plate that foot is up to 0.105 elsewhere from one look to another.
I first took this for swinging legs and compared the most alike moments; that was wrong, and Codex's fifth review showed a foot pushed 0.07 ahead in every look that it let through. The records of two Boar games tell more: the Boar rocks where it stands, and pelvis, head and feet of its rider **turn together** by up to 10 degrees about the spine, one foot ahead and the other back, while head and feet stay within 0.035 of their places in the rider's own frame (up along the spine, aside from foot to foot).
The hips themselves hardly turn (another record of the first game: hips 0.04 degrees, knees 2.7, feet 3.6); the seat keeps them upright and leads the legs along the moving back.

So, where a foot is more than 0.05 elsewhere at the one look, that frame is asked: in **all three** looks with the armor head and feet are where they are without it, within the same 0.05, and at the one look the four points are turned against the look without armor no more than from one look to another in the same armor. Everywhere else the one look is asked as before. In no look with the armor, the one look included, may a foot be more than 0.15 from its place without. Both Boar games hold under
this, and Codex's example is refused. All these are in the animal's own measure: on this Boar, grown to 1.52, 0.05 are 7.6 cm of the world.

What this can miss: a single foot moved along the animal, for that looks like half a turn (up to about twice the limit on an animal that turns its rider so far); a rider turned by armor no farther than the animal turns them anyway; and, as before, whatever the one look does not show, because the animal's own movement takes it back just then (a foot 0.07 higher in every look of the second Boar game is 0.049 off at that look: Codex's sixth review).
Asking the own frame everywhere is no way out: the Dog's sound game has 0.057 there at one look. Nothing in the mod moves a leg for armor.

### What the numbers are asked of

- The twelve parts of a fitted armor, offline on the stored poses of all eleven animals: up to 4 cm off the coat in the middle and up to 13 at nineteen of twenty points, less than a quarter of any part
  under the coat. Lifted by forty centimetres the upper parts lie 31 to 39 off, and pressed to half its width more than half of some part is under the coat. The reader's limits stand between those.
- Each panel for itself, in the same poses and in every stored animation: see `BardingDrawnChecks.ps1`. A panel is what hangs together, so mail has seven for its ten pieces. How far a panel lies off the
  coat is the middle distance of its points; a hem is what nineteen in twenty of them stay under, so single points can lie farther. Under the coat means by more than three centimetres.
- Each piece as it was made, by what one sees: from forty to eighty points of its outer side straight outward, whether the coat comes first, from half a millimetre to thirty centimetres off. In the ten frames asked of every idle pose of all eleven animals at most 0.60 of a piece is
  covered so, and one flank piece moved in by ten centimetres 0.68 or more; the limit is 0.62. A piece that is half covered passes. By five and a half centimetres the mail of the Wolf is not found.
  All this is in the animal's own measure, so a grown one is asked the same.
  Between those frames there is more: at 62 of 100 of one fidget (`_idle02`) the Riding Dog lifts a hind leg before its armor, and 0.72 of a plate and 0.65 of a leather piece are behind it for a moment (Codex's sixth review). One sees a leg before the armor there, not a hole in it, but a game that looks just then is refused.
- On a ride: at every swing, by the trace's own list of them, in its frame or the next, and otherwise at most three times a second, not in every frame. The armor must be there at every such look.
  What is refused is what goes too far once, and what never gets better, through the whole ride or at every look of one kind (moving, striking, a blow, the charge) once there are three of them: a panel
  that stays in the animal, a piece the coat covers, a leg that stays in the armor. What is wrong at some looks of a kind and within those limits is not.

### Not shown by these

How it looks: that is for eyes, on the pictures of a run. The shape goes out over the coat at the corners it knows in the standing pose; between them, and in motion, skin can still show through.
The outline that the game draws of an animal behind a wall is made of the parts it had when it came into sight, so armor put on later is not in it. A real swallowing, a pit and a click on the
rider of a hidden animal. An area change with armor on. The Riding Dog wears leather only here, the Horse is ridden in plate only, and the seat with and without
armor is compared in plate only; the other classes and animals follow in the next parts. The mod's own switch is the call behind it, not the click on the loader's page, and the figure on the
equipment page is told to draw or not to draw a suit; nobody exchanges a suit on that page.
