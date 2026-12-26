using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.ResourceLinks;
using Kingmaker.Visual.CharacterSystem;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // The three outfits the owner chose from (docs/missions/cavalier/OUTFIT-CANDIDATES.md). The class builder reads only the chosen one;
    // the rest is for the lead's pictures on the creation screen. The guarded run cavalier-outfit-photo dresses all three itself and gives
    // the present clothes back. With the switch off nothing else here runs and the class keeps its builder's clothes. In the photo build
    // Ctrl+Shift+1, 2 and 3 put candidate A, B or C on the Cavalier shown, and Ctrl+Shift+0 the present clothes.
    internal static class CavalierOutfitPhoto
    {
        // THE PHOTO SWITCH: true only in the lead's private photo build, never on main.
        internal static readonly bool PhotoBuild = false;

        internal sealed class Outfit
        {
            internal string Name;
            internal string[] Male, Female;
            internal int Primary, Secondary;
            // Which part is the main garment, the one that wears the two colors.
            internal int Garment;
        }

        internal static readonly Outfit[] Candidates =
        {
            new Outfit { Name = "A surcoat", Primary = 18, Secondary = 22,
                // Paladin garment, Paladin belt, holy plate pauldrons, holy plate gauntlets, knight's greaves
                Male = new[] { "9f43e8be7314022499f8f76f56977c2b", "fe7228f8fe2674e44810a869fde98f25", "72d1be932ef5e504ca23d046599d4881", "81ee997389d3ae248b26558dd195fe26", "cd93b3f182d542d4d8a4b46a7da87e4f" },
                Female = new[] { "23fa96b76f9b50d4db65b4d681971203", "6023436ccc939ca47b240ca6c26a31a1", "8ac9a0cc7434a1142a3fb3eaef99642e", "ec661cb9255cd4d469f641e736af1f7a", "c54f49e75f8c9a34891349b2761ce701" } },
            new Outfit { Name = "B harness", Primary = 22, Secondary = 18,
                // Fighter tunic, Fighter belts and sash, knight's breastplate with pauldrons, knight's gauntlets, knight's greaves
                Male = new[] { "551682302c6f9b146b7657c52b5cabac", "ee223a40b07047d49af833d7b37fa1a5", "8fb44557ca06c51449fbcd3ba57f9f6e", "535419869ab5ff2448556c6bf320cc6a", "cd93b3f182d542d4d8a4b46a7da87e4f" },
                Female = new[] { "d771acb96d986484dbd006a78a65cdba", "3375e29a9cb86694ab03ec85d6f980f7", "c4bebdc17f1fa9f4b969e90565941e8f", "b6ddd325cc180834e91007d8f6f0b07e", "c54f49e75f8c9a34891349b2761ce701" } },
            new Outfit { Name = "C lion coat", Primary = 6, Secondary = 0, Garment = 1,
                // plain clothes (for the trousers), quilted coat with the lion shield, holy plate pauldrons, holy plate gauntlets, knight's greaves
                Male = new[] { "ee8526aaec30e2b40b4b9b5d5328958b", "b02bf2e6ccda54e428b8cb09ae9a74d2", "72d1be932ef5e504ca23d046599d4881", "81ee997389d3ae248b26558dd195fe26", "cd93b3f182d542d4d8a4b46a7da87e4f" },
                Female = new[] { "f367c278f5c707e4bb05586ec1fe7e04", "e5467dad62c7ca045828895459216328", "8ac9a0cc7434a1142a3fb3eaef99642e", "ec661cb9255cd4d469f641e736af1f7a", "c54f49e75f8c9a34891349b2761ce701" } }
        };

        // The owner's choice: the class's own clothes (CavalierClassBlueprints.Clothe).
        internal static Outfit Chosen => Candidates[1];

        private static readonly KeyCode[] Keys = { KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3 };
        private static readonly Dictionary<string, EquipmentEntityLink> Links = new Dictionary<string, EquipmentEntityLink>(StringComparer.Ordinal);
        private static BlueprintCharacterClass dressed;
        private static Action<BlueprintCharacterClass> present;

        // Called every frame of the photo build. A failure is reported and contained: it must not reach the update boundary.
        internal static void Update(BlueprintCharacterClass cavalier, IModLogger logger)
        {
            if (!PhotoBuild || cavalier == null) return;
            var key = Array.FindIndex(Keys, Input.GetKeyDown);
            if (key < 0 || !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl) || !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift)) return;
            try
            {
                Dress(cavalier, key == 0 ? null : Candidates[key - 1]);
                logger.Info("Cavalier outfit photo: " + (key == 0 ? "present clothes" : Candidates[key - 1].Name) + ".");
            }
            catch (Exception exception) { logger.Exception("Cavalier outfit photo", exception); }
        }

        // What the class wears now, in one text to compare.
        internal static string Worn(BlueprintCharacterClass cavalier) => string.Join("|", (cavalier.EquipmentEntities ?? new KingmakerEquipmentEntity[0]).Select(part => part == null ? "" : part.name)
            .Concat(new[] { "man" }).Concat((cavalier.MaleEquipmentEntities ?? new EquipmentEntityLink[0]).Select(link => link?.AssetId))
            .Concat(new[] { "woman" }).Concat((cavalier.FemaleEquipmentEntities ?? new EquipmentEntityLink[0]).Select(link => link?.AssetId))
            .Concat(new[] { cavalier.PrimaryColor.ToString(), cavalier.SecondaryColor.ToString() }).ToArray());

        // Puts a candidate on the class and on the doll that shows it; without one, the present clothes again.
        internal static void Dress(BlueprintCharacterClass cavalier, Outfit outfit)
        {
            if (!ReferenceEquals(dressed, cavalier))
            {
                KingmakerEquipmentEntity[] shared = cavalier.EquipmentEntities;
                EquipmentEntityLink[] male = cavalier.MaleEquipmentEntities, female = cavalier.FemaleEquipmentEntities;
                int primary = cavalier.PrimaryColor, secondary = cavalier.SecondaryColor;
                present = value => { value.EquipmentEntities = shared; value.MaleEquipmentEntities = male; value.FemaleEquipmentEntities = female; value.PrimaryColor = primary; value.SecondaryColor = secondary; };
                dressed = cavalier;
            }
            if (outfit == null) present(cavalier);
            else
            {
                // Every part is looked up before the class changes, so an unknown one leaves no half outfit.
                var male = outfit.Male.Select(Link).ToArray();
                var female = outfit.Female.Select(Link).ToArray();
                cavalier.EquipmentEntities = new KingmakerEquipmentEntity[0];
                cavalier.MaleEquipmentEntities = male;
                cavalier.FemaleEquipmentEntities = female;
                cavalier.PrimaryColor = outfit.Primary;
                cavalier.SecondaryColor = outfit.Secondary;
            }
            // The open screen keeps the colors of a class it has shown; setting them also dresses the doll again.
            var doll = Game.Instance?.UI?.CharacterBuildController?.LevelUpController?.Doll;
            if (doll != null && ReferenceEquals(doll.CharacterClass, cavalier)) doll.SetEquipColors(cavalier.PrimaryColor, cavalier.SecondaryColor);
        }

        // The creation screen tells links apart by object but unloads their parts by id. One object per id, the game's own where a class
        // has it, keeps it from unloading a part that the next outfit still wears.
        private static EquipmentEntityLink Link(string id)
        {
            if (Links.Count == 0)
                foreach (var link in BlueprintRoot.Instance.Progression.CharacterClasses.Where(item => item?.MaleEquipmentEntities != null && item.FemaleEquipmentEntities != null).SelectMany(item => item.MaleEquipmentEntities.Concat(item.FemaleEquipmentEntities))
                    .Concat(BlueprintRoot.Instance.CharGen.MaleClothes).Concat(BlueprintRoot.Instance.CharGen.FemaleClothes))
                    if (!string.IsNullOrEmpty(link?.AssetId) && !Links.ContainsKey(link.AssetId)) Links.Add(link.AssetId, link);
            if (!Links.TryGetValue(id, out var found)) Links.Add(id, found = new EquipmentEntityLink { AssetId = id });
            // Only looked up, never loaded here: a man's part and a woman's share their textures, and when the creation screen drops one of
            // them it unloads those textures from every part it did not load itself. Such a part is drawn flat, without any texture.
            if (!ResourcesLibrary.LibraryObject.ResourceNamesByAssetId.ContainsKey(id)) throw new InvalidOperationException("The game has no equipment entity " + id + ".");
            return found;
        }
    }
}
