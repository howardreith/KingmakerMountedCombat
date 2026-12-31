using System;
using System.Collections.Generic;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.ServiceWindow;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using KingmakerMountedCombat.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KingmakerMountedCombat.Integration
{
    // The game lays a drawing over its equipment page while the inventory shows an animal, so that neither the slots nor the stash behind it can be
    // clicked. This puts the suits, and only them, on that drawing: one button of the game's own for what the animal wears and one for each suit at
    // hand. It lives inside the drawing and is gone wherever the game, or another mod, does not show it. Nothing is unlocked.
    internal sealed class BardingInventoryPanel : IDisposable
    {
        internal const int MostRows = 9;
        private static readonly FieldInfo Drawing = Exact(typeof(Inventory).GetField("Placeholder", BindingFlags.Instance | BindingFlags.Public), 0x04002F8E);
        private readonly IModLogger logger;
        private Inventory window;
        private GameObject panel;
        private bool failed, disposed;
        private int made;

        internal BardingInventoryPanel(IModLogger logger)
        {
            this.logger = logger;
            Current = this;
        }

        internal sealed class Row
        {
            internal GameObject Button;
            internal ItemEntityArmor Suit;
            internal bool TakeOff;
            internal string Text, Refusal;
        }

        internal static BardingInventoryPanel Current { get; private set; }
        internal List<Row> Rows { get; } = new List<Row>();
        internal UnitEntityData Shown { get; private set; }
        internal string LastOutcome { get; private set; }

        // The sheet beside the drawing has just been filled: the game does that right after it decided about the drawing.
        internal void Refresh(CharacterScreenController sheet)
        {
            if (disposed || failed || sheet == null) return;
            try
            {
                if (window == null) window = Object.FindObjectOfType<Inventory>();
                if (window == null || !window.IsShow || !ReferenceEquals(window.Sheet, sheet)) return;
                Clear();
                var drawing = Drawing?.GetValue(window) as Component;
                var unit = Kingmaker.UI.Group.GroupController.Instance?.GetCurrentCharacter();
                if (drawing == null || !drawing.gameObject.activeInHierarchy || unit == null || BardingWearerRestriction.Refusal(unit) != null) return;
                var worn = BardingEquipment.Worn(unit); var spare = BardingEquipment.Spare();
                if (!BardingEquipment.IsSuit(worn) && spare.Length == 0) return;
                Build(drawing.transform, unit, worn, spare);
            }
            catch (Exception exception)
            {
                // Presentation only: the window keeps working without it.
                failed = true;
                try { Clear(); } catch (Exception) { }
                logger?.Warning("The barding list failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        private void Build(Transform drawing, UnitEntityData unit, ItemEntityArmor worn, ItemEntityArmor[] spare)
        {
            panel = new GameObject("KMC_Barding", typeof(RectTransform));
            var area = (RectTransform)panel.transform;
            area.SetParent(drawing, false);
            // The left margin of the page, beside the drawn arms.
            area.anchorMin = new Vector2(.07f, .08f); area.anchorMax = new Vector2(.34f, .92f);
            area.offsetMin = area.offsetMax = Vector2.zero;
            Shown = unit;
            Add("Barding", null, false, null, null);
            if (worn != null) Add("Take off: " + worn.Name, worn, true, BardingEquipment.TakeOffRefusal(unit, worn), () => BardingEquipment.TakeOff(unit, worn));
            for (var index = 0; index < spare.Length && Rows.Count < MostRows; index++)
            {
                var suit = spare[index];
                Add("Put on: " + suit.Name, suit, false, BardingEquipment.PutOnRefusal(unit, suit), () => BardingEquipment.PutOn(unit, suit, worn));
            }
        }

        private void Add(string text, ItemEntityArmor suit, bool takeOff, string refusal, Func<string> order)
        {
            var row = new Row { Suit = suit, TakeOff = takeOff, Refusal = refusal, Text = refusal == null ? text : suit.Name + ": " + refusal }; var list = made; var unit = Shown;
            row.Button = CompanionRenameSheetControl.NativeButton(panel.transform, "KMC_BardingRow" + Rows.Count, row.Text, refusal == null && order != null, () => { if (order != null) Carry(list, unit, order); });
            if (row.Button == null) throw new InvalidOperationException("The game's button is not available");
            var rect = (RectTransform)row.Button.transform;
            const float Height = .1f;
            rect.anchorMin = new Vector2(0f, 1f - (Rows.Count + 1) * Height + .01f); rect.anchorMax = new Vector2(1f, 1f - Rows.Count * Height); rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one;
            row.Button.SetActive(true);
            Rows.Add(row);
        }

        // An order counts only for the list it was given on, while that list is the one on show. It is carried out once, whatever fails around it.
        private void Carry(int list, UnitEntityData unit, Func<string> order)
        {
            if (disposed || list != made || window == null || !window.IsShow || !ReferenceEquals(Kingmaker.UI.Group.GroupController.Instance?.GetCurrentCharacter(), unit)) { LastOutcome = "the page is gone"; return; }
            try { LastOutcome = order() ?? "done"; }
            catch (Exception exception) { Broken("order", exception); }
            // The sheet's numbers, this list and the stash behind the drawing all follow what the slot now holds.
            try
            {
                window.Stash.Refresh();
                window.SetCharacter();
                // The page alone is not enough: the game tells the sheet to read the numbers again after a change of its own as well.
                EventBus.RaiseEvent<IUIUnitStatsRefresh>(handler => handler.Refresh());
            }
            catch (Exception exception) { Broken("page", exception); }
        }

        private void Broken(string what, Exception exception)
        {
            LastOutcome = "the " + what + " failed";
            Clear();
            logger?.Warning("The barding list's " + what + " failed: " + exception.GetType().Name + ": " + exception.Message);
        }

        private void Clear()
        {
            // Destroying waits for the end of the frame: until then the old buttons are gone from the page and their orders void.
            made++;
            Rows.Clear();
            Shown = null;
            if (panel != null) { panel.SetActive(false); Object.Destroy(panel); }
            panel = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Clear();
            window = null;
            if (ReferenceEquals(Current, this)) Current = null;
        }

        private static FieldInfo Exact(FieldInfo field, int token) => field != null && field.MetadataToken == token ? field : null;
    }
}
