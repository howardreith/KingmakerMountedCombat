using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.UI.MainMenuUI;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.Visual.CharacterSystem;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    // The three outfits the owner chose from (Integration/CavalierOutfitPhoto.cs), photographed on the game's own creation screen as a man and
    // as a woman by one guarded run, cavalier-outfit-photo. It is a publication run (RuntimeAutomationHost.CavalierPublication.cs: the same
    // authorization, result, deadline and finish) that keeps the class listed over many updates, while the screen is open. The whole screen
    // belongs to the main menu: no game starts, no character is finished, nothing is saved or loaded. The class is listed by the private lease,
    // so neither the photo switch nor the public offer is needed.
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator outfitRun;
        private JObject outfitEvidence;
        private string outfitStep;
        private CharacterBuildController outfitWindow;
        private LevelUpController outfitSession;
        private bool outfitCancelling;
        private string outfitMissing;
        private string outfitClothes;
        private Action outfitMenu;
        private MovementCaptureOverlayLease outfitOverlay;

        private void UpdateCavalierOutfit()
        {
            try
            {
                if (outfitRun == null)
                {
                    cavalierEvidence["outfit"] = outfitEvidence = new JObject { ["step"] = null, ["own"] = null, ["pictures"] = new JArray(), ["cancelled"] = false, ["restored"] = false };
                    outfitRun = CavalierOutfitRun();
                }
                if (Game.Instance?.CurrentlyLoadedArea != null) throw new InvalidOperationException("An area loaded; the run must stay at the main menu.");
                // Nobody is there to answer a message box. The one the run asks for itself is the native question before it cancels the screen.
                if (!outfitCancelling && CavalierDialogShown()) throw new InvalidOperationException("An unexpected native dialog is shown.");
                if (cavalierAuthorizationInUse != null && !(LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot)))
                    throw new InvalidOperationException("The launcher ended its launch phase.");
                if (outfitSession != null && !outfitCancelling && (!ReferenceEquals(outfitWindow.LevelUpController, outfitSession) || !PublicWindowShown(outfitWindow)))
                    throw new InvalidOperationException("The creation screen is not the run's own any more.");
                if (outfitRun.MoveNext()) return;
            }
            catch (Exception exception) { cavalierFailures.Add("Cavalier outfit photo fault at " + outfitStep + ": " + exception.GetType().Name + ": " + exception.Message); }
            FinishCavalierPublication(CavalierClass);
        }

        private void OutfitStep(string step) => outfitEvidence["step"] = outfitStep = step;

        // Asked once an update. What does not come in time fails the run, and the step names it.
        private IEnumerable OutfitWait(string step, float seconds, Func<bool> done)
        {
            OutfitStep(step);
            var until = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                if (Time.realtimeSinceStartup > until) throw new TimeoutException("It did not come within " + seconds + " seconds. " + outfitMissing);
                yield return null;
            }
        }

        // True once the state has stood without a break for 30 drawn frames and a second: the screen's own fades have ended by then.
        private static Func<bool> OutfitStands(Func<bool> state)
        {
            var frame = -1;
            var since = 0f;
            return () =>
            {
                if (!state()) { frame = -1; return false; }
                if (frame < 0) { frame = Time.frameCount; since = Time.realtimeSinceStartup; }
                return Time.frameCount - frame >= 30 && Time.realtimeSinceStartup - since >= 1f;
            };
        }

        private IEnumerator CavalierOutfitRun()
        {
            var service = CavalierClass;
            OutfitStep("the class service");
            if (service == null) throw new InvalidOperationException("No Cavalier class service is bound to the runtime host.");
            foreach (var _ in OutfitWait("the class registration", 200f, () => service.State != CavalierClassState.Pending)) yield return null;
            if (service.State != CavalierClassState.Registered || service.Graph == null) throw new InvalidOperationException("The Cavalier class is not registered: " + service.State + " " + service.Failure);
            // The logo covers the menu until it has faded, and the menu warms the creation screen up behind it.
            foreach (var _ in OutfitWait("the idle main menu", 200f, OutfitStands(() => CreateMenuIdle(Game.Instance) &&
                (MainMenuLogoAnimator.Instance == null || !MainMenuLogoAnimator.Instance.gameObject.activeInHierarchy)))) yield return null;

            OutfitStep("the publication");
            PublishForOutfit(service);
            if (cavalierFailures.Count != 0) yield break;
            OutfitStep("the creation screen");
            OpenOutfitScreen();
            var cavalier = service.Graph.Class;
            var window = outfitWindow;
            var session = outfitSession;

            // The pages as a player takes them. Next on the portrait page takes the first portrait.
            foreach (var _ in OutfitWait("the portrait page", 30f, () => window.CurrentPhase == CharBPhase.Type.Portrait && !CavalierPublicSteps.Settling(window))) yield return null;
            window.Next();
            foreach (var _ in OutfitWait("the race page", 30f, () => window.CurrentPhase == CharBPhase.Type.Race && !CavalierPublicSteps.Settling(window))) yield return null;
            var human = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid);
            if (human == null || human.RaceId != Race.Human) throw new InvalidOperationException("The native human race is unavailable.");
            window.SetRace(human);
            window.SetGender(Gender.Male);
            window.Next();
            Func<CharBuildSelectorItem[]> rows = () => CavalierPublicSteps.CreationRows(window).Where(item => ReferenceEquals(item.CharacterClass, cavalier)).ToArray();
            foreach (var _ in OutfitWait("the Cavalier on the class page", 30f, OutfitStands(() => window.CurrentPhase == CharBPhase.Type.ClassInChargen && !CavalierPublicSteps.Settling(window) &&
                rows().Length == 1 && CavalierPublicSteps.Clickable(rows()[0])))) yield return null;
            CavalierPublicSteps.Click(rows()[0]);
            foreach (var _ in OutfitWait("the chosen Cavalier", 30f, () => ReferenceEquals(session.State.SelectedClass, cavalier) && ReferenceEquals(session.Doll.CharacterClass, cavalier))) yield return null;

            // Nothing has dressed the class yet: what the figure wears now is what the class builder gave it, as a player sees it.
            foreach (var _ in OutfitWait("the class's own outfit", 60f, OutfitStands(() => OutfitDrawn(cavalier, CavalierOutfitPhoto.Chosen, Gender.Male)))) yield return null;
            outfitEvidence["own"] = OutfitShown();

            var pictures = (JArray)outfitEvidence["pictures"];
            foreach (var gender in new[] { Gender.Male, Gender.Female })
            {
                OutfitStep("the figure's gender");
                // The race and the class stay chosen.
                if (session.Doll.Gender != gender) window.SetGender(gender);
                foreach (var outfit in CavalierOutfitPhoto.Candidates)
                {
                    var name = outfit.Name + " on the " + (gender == Gender.Male ? "man" : "woman");
                    Func<bool> drawn = () => OutfitDrawn(cavalier, outfit, gender);
                    if (drawn()) throw new InvalidOperationException("The figure already wears " + name + " before it is dressed.");
                    CavalierOutfitPhoto.Dress(cavalier, outfit);
                    foreach (var _ in OutfitWait("the figure in " + name, 60f, OutfitStands(drawn))) yield return null;
                    var row = new JObject { ["candidate"] = outfit.Name };
                    UnityModManager.UI.Instance.StartCoroutine(OutfitCapture(row, drawn));
                    foreach (var _ in OutfitWait("the picture of " + name, 20f, () => row["file"] != null || row["error"] != null)) yield return null;
                    if (row["error"] != null) throw new InvalidOperationException((string)row["error"]);
                    if (pictures.Any(other => (string)other["sha256"] == (string)row["sha256"])) throw new InvalidOperationException("The same picture was taken twice.");
                    pictures.Add(row);
                }
            }

            OutfitStep("the present clothes");
            CavalierOutfitPhoto.Dress(cavalier, null);
            var cancellation = new Chunk7NativeBuilderCancellation(window, () =>
            {
                if (window.LevelUpController != null && !ReferenceEquals(window.LevelUpController, session)) throw new InvalidOperationException("Another character took the creation screen.");
            }, () => LoadingProcess.Instance.IsLoadingInProcess);
            outfitCancelling = true;
            foreach (var _ in OutfitWait("the native cancel", 30f, cancellation.TryDrain)) yield return null;
            outfitSession = null;
            outfitCancelling = false;
            foreach (var _ in OutfitWait("the closed screen", 30f, () => !window.gameObject.activeInHierarchy && Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.None)) yield return null;
            outfitEvidence["cancelled"] = true;
        }

        private void PublishForOutfit(CavalierClassService service)
        {
            var root = BlueprintRoot.Instance.Progression;
            var cavalier = service.Graph.Class;
            cavalierBefore = root.CharacterClasses.ToArray();
            cavalierEvidence["classGuid"] = cavalier.AssetGuid;
            cavalierEvidence["classListBefore"] = new JArray(ClassIds(cavalierBefore));
            CavalierAssert(!cavalierBefore.Contains(cavalier) && !service.PrivatelyPublished, "before publication the native class list does not hold the Cavalier (ordinary state)");
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) throw new InvalidOperationException("No live guarded runtime transaction holds the lab's transaction lock; the class is not published.");
            // The finish releases it once nothing is published. A withdrawal that keeps failing keeps it, so the launcher cannot end the run meanwhile.
            cavalierAuthorizationInUse = cavalierHeldAuthorization = authorization;
            outfitClothes = CavalierOutfitPhoto.Worn(cavalier);
            var published = service.PublishPrivately(out var publishError, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot));
            cavalierEvidence["publishError"] = publishError;
            cavalierEvidence["classListPublished"] = new JArray(ClassIds(root.CharacterClasses));
            cavalierEvidence["classesListed"] = CavalierPublicSteps.Listed(root.CharacterClasses);
            CavalierAssert(published && service.PrivatelyPublished, "the private publication succeeds: " + publishError);
            CavalierAssert(CavalierPublicSteps.InPlace(root.CharacterClasses, cavalierBefore, cavalier), "while published the native class list is exactly the original classes, with the Cavalier in its place among them");
        }

        // What the menu itself does when New Game reaches character creation, without the pages before it: those write the player's difficulty.
        private void OpenOutfitScreen()
        {
            var game = Game.Instance;
            var window = game.UI.CharacterBuildController;
            // A screen that an earlier fault left in its own setup stays blank for the rest of the session.
            if (window == null || window.IsShow || window.LevelUpController != null || window.HideInterface || window.WarmUp || CavalierPublicSteps.Settling(window))
                throw new InvalidOperationException("The creation screen is not free.");
            var preset = BlueprintRoot.Instance.NewGamePreset;
            // Without its creation step this preset would start the game at once.
            if (preset == null || !preset.CharGen) throw new InvalidOperationException("The native new game has no character creation.");
            var presetBefore = Game.NewGamePreset;
            var unitBefore = Game.NewGameUnit;
            var mainBefore = game.Player.MainCharacter;
            outfitMenu = () => { Game.NewGamePreset = presetBefore; Game.NewGameUnit = unitBefore; game.Player.MainCharacter = mainBefore; };
            outfitOverlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease();
            Game.NewGamePreset = preset;
            outfitWindow = window;
            game.UI.MainMenu.HandleStartChargen(null);
            var session = window.LevelUpController;
            if (session?.Doll == null || !window.IsShow || session.State.Mode != LevelUpState.CharBuildMode.CharGen) throw new InvalidOperationException("The native creation screen did not open.");
            outfitSession = session;
        }

        // The game has drawn exactly this outfit on this figure: the figure's parts are the doll's own, in the candidate's colors, its mesh was
        // built after the last change (IsDirty) and its texture was painted by the camera after that (IsAtlasesDirty). Every texture and color
        // of its parts is still there: the game draws a part that lost them too, as one flat shape.
        private bool OutfitDrawn(BlueprintCharacterClass cavalier, CavalierOutfitPhoto.Outfit outfit, Gender gender)
        {
            outfitMissing = null;
            var doll = outfitSession?.Doll;
            var room = Game.Instance.UI.Common.DollRoom;
            var figure = room == null || !room.IsVisible ? null : room.GetAvatar();
            if (doll == null || figure == null || !figure.gameObject.activeInHierarchy || figure.IsDirty || figure.IsAtlasesDirty ||
                outfitWindow.CurrentPhase != CharBPhase.Type.ClassInChargen || CavalierPublicSteps.Settling(outfitWindow) ||
                !ReferenceEquals(outfitSession.State.SelectedClass, cavalier) || !ReferenceEquals(doll.CharacterClass, cavalier) || doll.Gender != gender ||
                !doll.Clothes.Select(link => link.AssetId).SequenceEqual(gender == Gender.Male ? outfit.Male : outfit.Female)) return false;
            // The screen loads its parts itself; one loaded from here before that could lose its textures (CavalierOutfitPhoto.Link).
            if (doll.CollectEntitiesLinks().Any(link => link.Exists() && !link.IsLoaded())) { outfitMissing = "The screen has not loaded every part."; return false; }
            if (doll.Clothes.Any(link => link.Load() == null)) { outfitMissing = "A part of the outfit could not be loaded."; return false; }
            var parts = doll.CollectEntitiesLinks().Select(link => link.Load()).Where(part => part != null).Distinct().ToArray();
            outfitMissing = parts.Select(OutfitLost).FirstOrDefault(lost => lost != null);
            if (outfitMissing != null) return false;
            var colored = doll.Clothes.Select(link => link.Load()).Where(part => part != null && part.PrimaryRamps.Count != 0).ToArray();
            // A color beyond the garment's own list is silently not painted, and its index still reads as set.
            var garment = doll.Clothes[outfit.Garment].Load();
            return garment != null && garment.PrimaryRamps.Count > outfit.Primary && garment.SecondaryRamps.Count > outfit.Secondary &&
                garment.PrimaryRamps[outfit.Primary] != null && garment.SecondaryRamps[outfit.Secondary] != null &&
                figure.EquipmentEntities.Count == parts.Length && parts.All(figure.EquipmentEntities.Contains) &&
                colored.All(part => figure.GetPrimaryRampIndex(part) == outfit.Primary && figure.GetSecondaryRampIndex(part) == outfit.Secondary);
        }

        // What a part has lost of the textures it is painted from, or null. A slot that was never filled is no loss; an unloaded texture is still
        // referred to, but gone.
        private static string OutfitLost(EquipmentEntity part)
        {
            Func<Texture, bool> gone = texture => !ReferenceEquals(texture, null) && texture == null;
            foreach (var body in part.BodyParts.Where(item => item != null))
                foreach (var texture in body.Textures)
                    if (texture.GetSourceTexture() == null || texture.GetRampMaskDescriptions().Any(ramp => gone(ramp.Mask) || gone(ramp.Ramp)))
                        return part.name + " has lost a texture of its " + body.Type + ".";
            return part.PrimaryRamps.Concat(part.SecondaryRamps).Any(gone) ? part.name + " has lost a color." : null;
        }

        // What the game says its figure wears in this frame.
        private JObject OutfitShown()
        {
            var doll = outfitSession.Doll;
            return new JObject
            {
                ["gender"] = doll.Gender.ToString(),
                ["classGuid"] = outfitSession.State.SelectedClass.AssetGuid,
                ["parts"] = new JArray(doll.Clothes.Select(link => link.AssetId).ToArray()),
                ["primary"] = doll.EquipmentRampIndex,
                ["secondary"] = doll.EquipmentRampIndexSecondary,
                // All of them were there (OutfitDrawn).
                ["textures"] = doll.Clothes.Sum(link => link.Load().BodyParts.Sum(body => body.Textures.Count)),
                ["frame"] = Time.frameCount
            };
        }

        // The whole screen at the end of a drawn frame, and what the game says it shows in that very frame. "file" comes last: it ends the wait.
        private IEnumerator OutfitCapture(JObject row, Func<bool> drawn)
        {
            yield return new WaitForEndOfFrame();
            try
            {
                outfitOverlay.VerifyCaptureReady();
                if (!drawn()) throw new InvalidOperationException("The figure changed before its picture was taken.");
                var doll = outfitSession.Doll;
                row.Merge(OutfitShown());
                byte[] bytes;
                var texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                try
                {
                    texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    texture.Apply(false);
                    bytes = texture.EncodeToPNG();
                    row["width"] = texture.width;
                    row["height"] = texture.height;
                }
                finally { UnityEngine.Object.Destroy(texture); }
                var file = "outfit/" + ((string)row["candidate"]).Substring(0, 1) + (doll.Gender == Gender.Male ? "-man.png" : "-woman.png");
                var path = Path.Combine(request.EvidenceRoot, file.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path, bytes);
                row["bytes"] = bytes.Length;
                row["sha256"] = CreateHash(path);
                row["file"] = file;
            }
            catch (Exception exception) { row["error"] = "The picture was not taken: " + exception.GetType().Name + ": " + exception.Message; }
        }

        // Every end of the run passes here before the class is withdrawn: the clothes, the screen, the menu and the mod manager's window go back.
        private void EndCavalierOutfit()
        {
            if (outfitEvidence == null) return;
            var failures = cavalierFailures.Count;
            OutfitBack("clothes", () =>
            {
                if (outfitClothes == null) return;
                CavalierOutfitPhoto.Dress(CavalierClass.Graph.Class, null);
                if (CavalierOutfitPhoto.Worn(CavalierClass.Graph.Class) != outfitClothes) throw new InvalidOperationException("The class wears others.");
            });
            // Already cancelled as a player does it, unless the run failed.
            OutfitBack("screen", () => { if (outfitWindow != null) PublicCloseBuilder(true); });
            OutfitBack("main menu", () =>
            {
                if (outfitMenu == null) return;
                outfitMenu();
                if (!CreateMenuIdle(Game.Instance)) throw new InvalidOperationException("It is not idle.");
            });
            OutfitBack("mod manager window", () => outfitOverlay?.Dispose());
            outfitSession = null;
            outfitEvidence["restored"] = cavalierFailures.Count == failures;
        }

        private void OutfitBack(string what, Action give)
        {
            try { give(); }
            catch (Exception exception) { cavalierFailures.Add("Cavalier outfit photo: the " + what + " did not go back: " + exception.GetType().Name + ": " + exception.Message); }
        }
    }
}
