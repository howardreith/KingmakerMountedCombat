# Mr. Bard's Kingmaker Mounted Combat

A Unity Mod Manager (UMM) mod for Pathfinder: Kingmaker (engine build 2.1.7b) that lets a character ride their animal
companion: a Horse or Riding Dog added by the mod, or the game's own Mammoth, Bear, Boar,
Dog, Wolf, Elk, Smilodon, Leopard or Monitor Lizard. Rider and mount keep their own actions,
health and defenses. It also adds the Cavalier, a mounted class with six orders. No other mod is required.

Release notes: [0.3.10](docs/RELEASE-NOTES-0.3.10.md) (current), [0.3.9](docs/RELEASE-NOTES-0.3.9.md), [0.3.8](docs/RELEASE-NOTES-0.3.8.md), [0.3.7](docs/RELEASE-NOTES-0.3.7.md), [0.3.6](docs/RELEASE-NOTES-0.3.6.md), [0.3.5](docs/RELEASE-NOTES-0.3.5.md), [0.3.4](docs/RELEASE-NOTES-0.3.4.md), [0.3.3](docs/RELEASE-NOTES-0.3.3.md), [0.3.2](docs/RELEASE-NOTES-0.3.2.md), [0.3.1](docs/RELEASE-NOTES-0.3.1.md), [0.3.0](docs/RELEASE-NOTES-0.3.0.md), [0.2.30](docs/RELEASE-NOTES-0.2.30.md), [0.2.29](docs/RELEASE-NOTES-0.2.29.md), [0.2.28](docs/RELEASE-NOTES-0.2.28.md), [0.2.27](docs/RELEASE-NOTES-0.2.27.md), [0.2.26](docs/RELEASE-NOTES-0.2.26.md), [0.2.25](docs/RELEASE-NOTES-0.2.25.md), [0.2.24](docs/RELEASE-NOTES-0.2.24.md), [0.2.23](docs/RELEASE-NOTES-0.2.23.md), [0.2.22](docs/RELEASE-NOTES-0.2.22.md), [0.2.21](docs/RELEASE-NOTES-0.2.21.md), [0.2.20](docs/RELEASE-NOTES-0.2.20.md), [0.2.19](docs/RELEASE-NOTES-0.2.19.md), [0.2.18](docs/RELEASE-NOTES-0.2.18.md), [0.2.17](docs/RELEASE-NOTES-0.2.17.md), [0.2.16](docs/RELEASE-NOTES-0.2.16.md), [0.2.15](docs/RELEASE-NOTES-0.2.15.md), alpha
prereleases [0.2.16-alpha.9](docs/RELEASE-NOTES-0.2.16-alpha.9.md), [0.2.16-alpha.8](docs/RELEASE-NOTES-0.2.16-alpha.8.md),
[0.2.16-alpha.7](docs/RELEASE-NOTES-0.2.16-alpha.7.md) and [0.2.16-alpha.2](docs/RELEASE-NOTES-0.2.16-alpha.2.md),
[0.2.14](docs/RELEASE-NOTES-0.2.14.md),
[0.2.13](docs/RELEASE-NOTES-0.2.13.md),
[0.2.12](docs/RELEASE-NOTES-0.2.12.md),
[0.2.11](docs/RELEASE-NOTES-0.2.11.md),
[0.2.10](docs/RELEASE-NOTES-0.2.10.md),
[0.2.9](docs/RELEASE-NOTES-0.2.9.md), [0.2.8](docs/RELEASE-NOTES-0.2.8.md), [0.2.7](docs/RELEASE-NOTES-0.2.7.md),
[0.2.6](docs/RELEASE-NOTES-0.2.6.md), [0.2.5](docs/RELEASE-NOTES-0.2.5.md), [0.2.4](docs/RELEASE-NOTES-0.2.4.md),
[0.2.3](docs/RELEASE-NOTES-0.2.3.md), [0.2.2](docs/RELEASE-NOTES-0.2.2.md), [0.2.0](docs/RELEASE-NOTES-0.2.0.md)
and [0.2.1](docs/RELEASE-NOTES-0.2.1.md).

## Current status

- **[0.3.10](docs/RELEASE-NOTES-0.3.10.md)** lets a mount with Pounce, such as the grown Smilodon, use all its natural attacks on a Mounted Charge.
- **[0.3.9](docs/RELEASE-NOTES-0.3.9.md)** lets a rider made larger or smaller by a spell ride whatever companion is larger at that moment, and ends a loaded turn-based mounted fight with its last enemy.
- **[0.3.8](docs/RELEASE-NOTES-0.3.8.md)** rebuilds its lists for the action bar, the pairs and Mounted Shield only when something has changed. Play stays the same; whether the game stutters less was not measured.
- **[0.3.7](docs/RELEASE-NOTES-0.3.7.md)** lets a new Cavalier choose among eleven animal companions instead of always getting the Horse or the Riding Dog.
- **[0.3.6](docs/RELEASE-NOTES-0.3.6.md)** puts doors, chests, traps, skill checks and everything else you use from the saddle under one set of rules: a new order, Stop or Hold calls off the old one, as on foot.
- **[0.3.5](docs/RELEASE-NOTES-0.3.5.md)** lets the rider attack from the saddle when a scene ends a turn-based fight and the next one begins at once, as in the fight against Irovetti.
- **[0.3.4](docs/RELEASE-NOTES-0.3.4.md)** adds the Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard as mounts, sets riders down beside the mount under a roof, and keeps a rider's size, seat and place for the rules on a Horse or Mammoth that grows.
- **[0.3.3](docs/RELEASE-NOTES-0.3.3.md)** no longer leaves the mount a few centimetres short of its own attack in a Mounted Charge, and seats every Medium rider at the same place on the Mammoth.
- **[0.3.2](docs/RELEASE-NOTES-0.3.2.md)** keeps the Horse, the Riding Dog and the Cavalier when another mod, such as Evocation Plus, adds a companion to the Ranger's list.
- **[0.3.1](docs/RELEASE-NOTES-0.3.1.md)** repairs riding in turn-based combat, which earlier versions could refuse.
- **[0.3.0](docs/RELEASE-NOTES-0.3.0.md)** adds the **Cavalier** class with six orders and the Gendarme archetype. The mount now charges together with
  its rider, and the penalty for shooting after a long ride also counts with Proper Flanking 2. The owner played the class in alpha 5.
- **[0.2.30](docs/RELEASE-NOTES-0.2.30.md)** lets you ride the game's Bear and Boar, in a saddle, once the animal is at least one size larger than
  its rider. It also gives the Riding Dog a better saddle and corrects the seats of dwarves and left-handed riders on the Horse and the
  Mammoth. The owner accepted the look in alpha 2; test runs in the game used the same mod code, not this exact file.
- **[0.2.29](docs/RELEASE-NOTES-0.2.29.md)** keeps riders in the saddle when a scene moves the whole party, as after the First World's
  fog. Tested offline only, not in the game.
- **[0.2.28](docs/RELEASE-NOTES-0.2.28.md)** no longer leaves riders on foot after the First World's fog. Played: the rider still comes
  off for a moment and mounts again.
- **[0.2.27](docs/RELEASE-NOTES-0.2.27.md)** gives a mounted melee rider their full attack by default when the mount moves no
  farther than a five-foot step, and lets Mounted Charge open a turn-based fight. Tested offline only, not in the game.
- **[0.2.26](docs/RELEASE-NOTES-0.2.26.md)** gives the mount its attack after a Mounted Charge, allows Mounted Charge in
  the surprise round and carries the pair to every object the rider is sent to. Tested offline only, not in the game.
- **[0.2.25](docs/RELEASE-NOTES-0.2.25.md)** corrects saves that waited for ever on an attack left behind by a dead
  unit, and stops a waiting save from holding a new battle. Tested offline only, not in the game.
- **[0.2.24](docs/RELEASE-NOTES-0.2.24.md)** fixes a real-time reach attack interrupted by the horse turning
  with Proper Flanking 2, a lost turn-based melee order after path rejection and an opening Mounted Charge
  that could disappear when combat began.
- **[0.2.23](docs/RELEASE-NOTES-0.2.23.md)** fixes mounted approaches to merchants and the throne-room table.
  You can exit kingdom management, save and reload without losing your Mount / Dismount shortcut choices.
  Keep a pre-upgrade save if you might roll back while in management.
- **0.2.22** A mounted rider who clicks a Mudleaf, or another ordinary skill-check
  object, from a distance is carried to it, and the game makes the check once with the rider in the saddle
  ([notes](docs/RELEASE-NOTES-0.2.22.md)). Saves move freely among 0.2.16 to 0.2.22.
- **0.2.21:** riders caught by a random encounter while travelling on the world map start the fight mounted
  ([notes](docs/RELEASE-NOTES-0.2.21.md)).
- **0.2.20:** with the Proper Flanking 2 mod installed, a mounted rider and their mount no longer count as cover for each
  other, so attacks of opportunity against and by a mounted pair work again ([notes](docs/RELEASE-NOTES-0.2.20.md)).
- **0.2.19:** a mounted archer's ranged attack provokes attacks of opportunity from the enemies at the mount, as the same
  shot does on foot ([notes](docs/RELEASE-NOTES-0.2.19.md)).
- **0.2.18:** in turn-based combat the Horse joins a mounted archer's attack on an enemy already within its reach, with
  its own actions and without moving ([notes](docs/RELEASE-NOTES-0.2.18.md)).
- **0.2.17:** a mounted archer without a Standard action no longer raises the "no Standard action left" warning on
  every turn-based attack click ([notes](docs/RELEASE-NOTES-0.2.17.md)).
- **0.2.16:** it adds the Mounted Shield feat and the Mounted Melee Repair: the Horse
  joins the pair's attacks (full routines in turn-based, follow-through across kills), turn-based attack approach,
  real-time engagement and facing, the rider's seat, the Horse's Bite animation and no automatic Trip on its bite (with a
  repair section for older saves). The owner playtested the same game code as 0.2.16-alpha.9 and accepted it. **It needs
  Unity Mod Manager 0.31.1 or later** (0.2.15 declared 0.28.2), and saves made with it cannot go back to 0.2.15 with
  their mounted pairs ([notes](docs/RELEASE-NOTES-0.2.16.md)).
- **Previous release:** 0.2.15 (save-wait diagnostics and accurate save messages for X05;
  [notes](docs/RELEASE-NOTES-0.2.15.md)).
- **What is supported, the retained limits, removal and rollback:** [docs/CURRENT-SUPPORT.md](docs/CURRENT-SUPPORT.md).
  It replaces the 0.2.0 notes' known-limits list for current status.
- **Known issues:** [docs/CURRENT-KNOWN-ISSUES.md](docs/CURRENT-KNOWN-ISSUES.md), one current disposition per issue.
  The Known Issues Remediation Epic's corrections are released in 0.2.12 (not in 0.2.11 or earlier); none was run in
  the game before release. Its final accounting:
  [docs/KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md](docs/KNOWN-ISSUES-REMEDIATION-EPIC-CLOSEOUT.md).
- **Still open:** a saving failure reported after the Ratnook door in 0.2.4 has no established cause; the original
  extra-green-marker report is not attributed; a scripted scene that moves a seated rider during combat waits for the
  scene's own timeout (unsupported). Five developer test harnesses are stale and one needs missing evidence (T04–T09);
  they do not affect play.
- **Barding** (in development, in no release yet): see [Barding](#barding). Its armor is drawn on the animal.
- **Not supported:** enemy mounted AI, borrowed, summoned, flying or exotic mounts, Run, Mythic
  Mounted Archery, and six-pair combat (two pairs are tested in combat, six in exploration and saving).

## Install

1. Use Unity Mod Manager **0.31.1 or later**.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`, and keep a save from before
   the upgrade: it is what you roll back with (see [Going back](#before-removing-the-mod)).
3. Copy the package's `KingmakerMountedCombat` folder into the game's `Mods` folder, replacing any older copy.
4. Start the game. UMM lists the mod as **Mr. Bard's Kingmaker Mounted Combat**.

The folder, mod ID and DLL are still named `KingmakerMountedCombat`; only the displayed name changed.

## Playing

- **Mount / Dismount** is one ability on the rider. Move, attack and cast with the ordinary controls.
- **Mounted Charge** works whenever the mod is enabled: a mounted rider's ordinary Charge is carried by the mount along a
  clear straight line. The game's usual Charge requirements still apply.
- **Mounted Combat** (the feat) has its own in-game toggle, **Mounted Combat Reaction**.
- **Shooting from the saddle** gives you a -4 penalty on ranged weapon attacks once your mount moves more than one
  move action allows. **Mounted Archery** (Mobility 1 rank and Mounted Combat) reduces the penalty to -2. Each attack
  counts movement this turn or, in real time, over the last 6 seconds. Five-foot steps and charges do not count.
  [Real-time support](docs/CURRENT-SUPPORT.md#shooting-from-the-saddle-and-mounted-archery) is available from 0.2.23.
- **Renaming a companion:** open the character sheet on your animal companion and press **Rename**, at the right end of
  its name. Type the new name and press **Rename** to keep it, or **Cancel** (or Esc) to leave the name as it was. Each
  companion's name is its own and is saved with your game. An empty name is refused; to go back to the original name,
  type it in.

### Barding

*In development; no release has it yet.* Barding is armor for your animal companion.

**Before you try this draft on a campaign, keep a copy of its save from before, and the mod package you had.** From the first save or autosave
on the campaign may need this version, even if you never buy a suit; see [Before removing the mod](#before-removing-the-mod). The draft calls itself
0.3.10, as the release it is built on, but the 0.3.10 that was published does not know barding: the number does not tell the two apart.

- **Buying it:** Oleg sells Leather and Studded Leather. Verdel, the smith in your capital, sells every kind, and stronger ones as the
  story goes on: up to +3 by the fourth chapter, +4 once war with Pitax has begun, +5 after Irovetti has fallen. Four named suits lie in places you can
  explore, near horses and wagons; nobody sells those.
- **Putting it on:** open the inventory and choose the animal. Where the game covers its equipment, the mod shows a list named
  **Barding**; beside Call of the Wild a **Barding** button opens it. The list says what each suit changes and asks before it exchanges one for another.
- **Who may wear it:** the companions you can ride and Ekundayo's wolf, whatever their size and whether or not they are ridden. No human wears it, and no summoned or borrowed animal.
- **Training:** any of these animals can wear plain Leather Barding. Every other suit needs training of its weight: a cavalier's mount has light barding from the
  start; otherwise the owner takes the feat **Barding Training**, one step each time: light, medium, heavy. Armor training an animal has from
  elsewhere counts as well. Beside Call of the Wild an untrained animal may wear any suit and attacks worse in it, as that mod has it.
- **When the animal is lost or replaced,** its suit is back in your bags. A dead companion keeps its suit on.
- **When a companion of the story leaves you,** its animal goes along **in its suit**: take a named suit off Ekundayo's wolf first if you want to keep it here.
- **It is drawn on the animal:** leather, rings, mail and plate look different, and each named suit has a trim of its own. Whether it looks good enough is still
  being decided; the suit works the same where nothing is drawn.

## Settings

The mod has no options page. Its UMM entry offers UMM's own controls (enable, disable, version) and one maintenance
section, **Horse Trip repair**: open Unity Mod Manager (**Ctrl+F10**) and find **Mr. Bard's Kingmaker Mounted Combat**.
A Horse made before 0.2.16 may still carry the stock "Tripping Bite" fact, so its ordinary bite trips by itself. The
section lists each affected party Horse and removes exactly that fact from the Horse you choose, after you confirm.
Back up your save first. Bite and hoof attacks stay. New Horses never get the fact.

## Before removing the mod

**Some campaigns depend on the mod.** The mod treats a save as dependent, and will not prepare it for removal, if
any character has:

- a level of Cavalier, Cavalier as the favored class, or an effect or ability that comes from a Cavalier;
- a Horse or Riding Dog from this mod;
- the Mounted Combat feat;
- the Mounted Archery feat;
- the Mounted Shield feat;
- Divine Bond taken through this mod's Paladin level-five choice, whichever bond was chosen (Weapon Bond or Divine
  Mount);
- a Celestial Smite mark still active on any creature.

The same holds, with barding (not released yet), for:

- the Barding Training feat;
- a suit of barding in your bags, on an animal or in the capital's chest;
- a suit of barding that lies in a container somewhere, because you put it there. A named suit nobody has touched yet does not count: it is taken out of
  the save that is made for the removal. A campaign played with an older draft can still name such a place; visit it once more with this version.

A campaign can also come to hold barding without your buying anything: Oleg's goods get it once his table is opened, and Verdel's once your
capital has him. Such goods, and a suit you sold to one of the two, do not stop the preparation below: they are left out of the clean save.
A suit you sold to a merchant with goods of his own, like Bokken, does: buy it back and sell it to one of the two.
So does what a sold suit left behind: work on it with Craft Magic Items that is not finished (finish or cancel it first), a spell
laid on it that still lasts, or an ability it gave that is still on an action bar, set for automatic use or held as a touch. The message names each.
If you use Better Vendors and marked barding as trash, take the mark off before you remove the mod: Better Vendors keeps it in its own settings, which this mod does not touch.
Where a respec is the way out, finish or cancel **all** unfinished work of that character with Craft Magic Items first, whatever it is on: a respec loses it with what was paid for it. Cancelling it gives the money back. Then ask the mod again, with the keys named below, before anybody is respecced: only now does the mod see whether that work made a bonded item better. The better form of a bonded item can also be lost when its owner is respecced or dismissed, even once the work on it is finished; it is safe while its owner stays as they are. Keep a save from before any respec: what another mod had stored in an effect of that character can be gone.
The other saves of that campaign still hold them. So a save from before you had barding is the only sure way back, and only a clean save that the
mod itself has checked (`KMC_CLEANUP`, "Prepared") shows that a campaign can go without the mod.

Never edit a save to strip mod data. Removing the mod from such a campaign is not supported: the mod has no tool that
removes its content from a campaign and no migration that does. Loading such a save without the mod has not been
tested, so what would happen is unknown; keep the mod installed for that campaign.

For any other campaign, prepare a clean save first:

1. Load the campaign. Leave combat and let any save or area load finish.
2. Press **Ctrl+Shift+F11** and confirm. The mod dismounts every pair, writes a new save named `KMC_CLEANUP` and checks
   that it holds no mounted pair, no mod control and no mod content.
3. Wait for the result message.
   - **"Prepared: …"** — quit the game, delete `Mods\KingmakerMountedCombat\`, then load the `KMC_CLEANUP` save.
   - **"Not prepared: …"** or **"Preparation unconfirmed: …"** — do **not** remove the mod. The message names the
     cause, for example a companion or feat from this mod. Fix it if you can, then try again.

The check also refuses if the written save still names anything from this mod.

Turning the mod off in UMM also dismounts every pair, but it does not write or check a save. Use the steps above
before deleting the mod.

**Going back to an older version** needs the save you kept from before upgrading and the matching older package.
Every release since 0.2.0 has the same assembly version, so the version number does not show whether an older build
can read a save. Saves made with 0.2.16 use a newer mounted-metadata format that 0.2.15 and earlier do not read (they
restore no mounted pair from it), and a character with Mounted Shield needs 0.2.16 or later. A campaign with Mounted
Archery needs 0.2.10 or later. Details:
[docs/CURRENT-SUPPORT.md](docs/CURRENT-SUPPORT.md#rollback-and-downgrade).

## Logs and problems

The mod writes to UMM's log, `<Kingmaker install>\Kingmaker_Data\Managed\UnityModManager\Log.txt`, with each line
prefixed `[KingmakerMountedCombat]`. To report a problem, copy that log before the next launch, keep the save, and note
the version, whether you were in turn-based or real-time combat, and the steps.
