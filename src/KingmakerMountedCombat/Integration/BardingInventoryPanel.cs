using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using Kingmaker.UI.Group;
using Kingmaker.UI.ServiceWindow;
using Kingmaker.UI.ServiceWindow.CharacterScreen;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KingmakerMountedCombat.Integration
{
    // The animal's barding in the inventory: what it wears, the suits at hand, and why one cannot be worn. The game lays a drawing over its equipment
    // page while an animal is shown, so neither the slots nor the stash behind it can be clicked; the list stands on that drawing. Where another mod
    // takes the drawing away, the game's own page stays as it is and a button on the name line opens the same list. The list shows only while the
    // party has a suit or the animal wears armor. Nothing is unlocked: every order goes through BardingEquipment to the game's own slot. After an order
    // the list makes itself again and has the game's stash, slots and numbers read again; it never has the game fill the whole page, because another
    // mod may lock and unlock slots whenever that happens.
    internal sealed class BardingInventoryPanel : IDisposable
    {
        internal const int PageRows = 7;
        private const float RowHeight = .1f;
        private static readonly FieldInfo Drawing = Exact(typeof(Inventory).GetField("Placeholder", BindingFlags.Instance | BindingFlags.Public), 0x04002F8E);
        private static readonly Type ImageType = Drawing?.FieldType.FullName == "UnityEngine.UI.Image" ? Drawing.FieldType : null;
        private static readonly MethodInfo SetSprite = Setter("sprite", 0x0600027B), SetAspect = Setter("preserveAspect", 0x06000282), SetTarget = Setter("raycastTarget", 0x06000231);
        private static readonly Type TooltipType = typeof(Inventory).Assembly.GetType("Kingmaker.UI.Tooltip.TooltipTrigger", false);
        private static readonly MethodInfo SetTooltip = TooltipType?.GetMethod("SetObject") is MethodInfo method && method.MetadataToken == 0x06003234 ? method : null;
        private readonly IModLogger logger;
        private Inventory window;
        private ServiceWindowTabs frame;
        private UnitEntityData last;
        private GameObject panel, cover;
        private bool failed, disposed, opened, enabled;
        private int page, made;

        internal BardingInventoryPanel(IModLogger logger)
        {
            this.logger = logger;
            Current = this;
        }

        internal sealed class Row
        {
            internal GameObject Button;
            // What the row is about; none for the title and the page turner.
            internal ItemEntityArmor Suit;
            internal bool TakeOff;
            internal string Text, Refusal;
        }

        internal static BardingInventoryPanel Current { get; private set; }
        internal List<Row> Rows { get; } = new List<Row>();
        // The animal whose list is on the page, and the button that opens it where the game's own page is not covered.
        internal UnitEntityData Shown { get; private set; }
        internal GameObject OpenButton { get; private set; }
        internal GameObject NextPage { get; private set; }
        internal string LastOutcome { get; private set; }
        private int stamp;

        // The sheet beside the page has just been filled: the game does that right after it decided about the drawing.
        internal void Refresh(CharacterScreenController sheet)
        {
            if (disposed || failed || !enabled || sheet == null) return;
            if (window == null) { window = Object.FindObjectOfType<Inventory>(); frame = window == null ? null : window.GetComponentInParent<ServiceWindowTabs>(); }
            if (!Open) { End(); return; }
            if (!ReferenceEquals(window.Sheet, sheet)) return;
            // Another portrait or a window opened again starts from the game's own page and the first suits.
            if (!ReferenceEquals(last, GroupController.Instance?.GetCurrentCharacter())) { opened = false; page = 0; }
            Make();
        }

        // The page and the window around it: while that window closes, the game still calls the page itself open.
        private bool Open => window != null && window.IsShow && frame != null && frame.IsShow;

        // Every frame: a list ends with its window, and with the services when the mod is switched off.
        internal void Watch(bool servicesEnabled)
        {
            enabled = servicesEnabled;
            if ((last != null || panel != null || OpenButton != null) && (!enabled || !Open)) { End(); return; }
            // The game counts the load a little later than the suit goes on, and refills the sheet without this page: what the rows foretell has to follow.
            if (Shown != null && BardingNumbers.Stamp(Shown) != stamp) Make();
        }

        private void End()
        {
            opened = false; page = 0; last = null;
            Clear();
        }

        private void Make()
        {
            try
            {
                Clear();
                var drawing = Drawing?.GetValue(window) as Component;
                var unit = GroupController.Instance?.GetCurrentCharacter();
                last = unit;
                if (drawing == null || unit == null || BardingWearerRestriction.Refusal(unit) != null) return;
                var worn = BardingEquipment.Worn(unit); var spare = BardingEquipment.Spare();
                if (!BardingEquipment.IsSuit(worn) && spare.Length == 0) return;
                var covered = drawing.gameObject.activeInHierarchy;
                if (!covered) AddOpenButton(window.Sheet);
                if (covered || opened) Build(covered ? drawing.transform : Cover(drawing), unit, worn, spare, !covered);
            }
            catch (Exception exception)
            {
                // Presentation only: the window keeps working without it.
                failed = true;
                try { Clear(); } catch (Exception) { }
                logger?.Warning("The barding list failed: " + exception.GetType().Name + ": " + exception.Message);
            }
        }

        private void Build(Transform host, UnitEntityData unit, ItemEntityArmor worn, ItemEntityArmor[] spare, bool closes)
        {
            panel = new GameObject("KMC_Barding", typeof(RectTransform));
            var area = (RectTransform)panel.transform;
            area.SetParent(host, false);
            // The left margin of the page, beside the drawn arms.
            area.anchorMin = new Vector2(.07f, .08f); area.anchorMax = new Vector2(.39f, .92f);
            area.offsetMin = area.offsetMax = Vector2.zero;
            Shown = unit; stamp = BardingNumbers.Stamp(unit);
            var ticket = Ticket(unit);
            Add(closes ? "Back to the equipment" : "Barding", null, false, null, closes ? () => Turn(() => opened = false) : (Action)null);
            // What it wears first, then what it can wear, then the rest with the reason.
            var lines = new List<Row>();
            if (worn != null) lines.Add(new Row { Suit = worn, TakeOff = true, Refusal = BardingEquipment.TakeOffRefusal(unit, worn) });
            lines.AddRange(spare.Select(suit => new Row { Suit = suit, Refusal = BardingEquipment.PutOnRefusal(unit, suit, closes) }).OrderBy(line => line.Refusal != null).ThenBy(line => line.Suit.Name, StringComparer.Ordinal));
            var pages = (lines.Count + PageRows - 1) / PageRows;
            page = Math.Min(page, pages - 1);
            foreach (var line in lines.Skip(page * PageRows).Take(PageRows))
            {
                var state = line.TakeOff ? (line.Refusal == null ? "worn, take off" : "worn; " + line.Refusal) : line.Refusal ?? Offer(unit, line.Suit);
                Add(state, line.Suit, line.TakeOff, line.Refusal, line.Refusal != null ? (Action)null : () => Order(ticket, unit, line.Suit, line.TakeOff, worn, closes));
            }
            if (pages > 1) NextPage = Add("More suits (" + (page + 1) + "/" + pages + ")", null, false, null, () => Turn(() => page = (page + 1) % pages));
        }

        // What changes on the sheet if the suit goes on now, whatever the animal wears at the moment.
        private static string Offer(UnitEntityData unit, ItemEntityArmor suit) =>
            (BardingEquipment.Trained(unit, suit) ? "put on: " : "untrained: ") + BardingNumbers.Text(unit, suit);

        private GameObject Add(string text, ItemEntityArmor suit, bool takeOff, string refusal, Action action)
        {
            var area = (RectTransform)panel.transform; var height = area.rect.height * (RowHeight - .01f);
            var row = new Row { Suit = suit, TakeOff = takeOff, Refusal = refusal, Text = suit == null ? text : suit.Name + ": " + text }; var list = made;
            row.Button = CompanionRenameSheetControl.NativeButton(area, "KMC_BardingRow" + Rows.Count, suit == null ? text : suit.Name + "\n<size=70%>" + text + "</size>", action != null, () => { if (list == made && !disposed) action?.Invoke(); }, suit == null ? 0f : height);
            if (row.Button == null) throw new InvalidOperationException("The game's button is not available");
            Place((RectTransform)row.Button.transform, new Vector2(0f, 1f - (Rows.Count + 1) * RowHeight + .01f), new Vector2(1f, 1f - Rows.Count * RowHeight));
            if (suit != null) { Picture(row.Button.transform, suit, height); Explain(row.Button, suit); }
            else if (action == null) CompanionRenameSheetControl.AsTitle(row.Button, ImageType, window.Sheet);
            row.Button.SetActive(true);
            Rows.Add(row);
            return row.Button;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero; rect.localScale = Vector3.one;
        }

        // The item's own picture at the left end of its row. A row without one still says everything.
        private static void Picture(Transform row, ItemEntity suit, float height)
        {
            if (ImageType == null || SetSprite == null || SetTarget == null || suit.Icon == null) return;
            var picture = new GameObject("KMC_Icon", typeof(RectTransform));
            var rect = (RectTransform)picture.transform;
            rect.SetParent(row, false);
            rect.anchorMin = new Vector2(0f, .1f); rect.anchorMax = new Vector2(0f, .9f); rect.pivot = new Vector2(0f, .5f);
            rect.anchoredPosition = new Vector2(height * .12f, 0f); rect.sizeDelta = new Vector2(height * .8f, 0f);
            var image = picture.AddComponent(ImageType);
            SetSprite.Invoke(image, new object[] { suit.Icon });
            SetAspect?.Invoke(image, new object[] { true });
            SetTarget.Invoke(image, new object[] { false });
        }

        // The game's own item tooltip, with its description window on a right click.
        private static void Explain(GameObject row, ItemEntity suit)
        {
            if (SetTooltip == null) return;
            var tooltip = row.GetComponent(TooltipType);
            if (tooltip == null) tooltip = row.AddComponent(TooltipType);
            SetTooltip.Invoke(tooltip, new object[] { suit });
        }

        // The page is the game's own; the list needs a ground of its own over it: a copy of the drawing the other mod took away.
        private Transform Cover(Component drawing)
        {
            cover = Object.Instantiate(drawing.gameObject, drawing.transform.parent, false);
            cover.name = "KMC_BardingPage";
            cover.transform.SetSiblingIndex(drawing.transform.GetSiblingIndex() + 1);
            cover.SetActive(true);
            return cover.transform;
        }

        // The left end of the name line; the Rename button has the right one, and the name keeps the same margin on both sides.
        private void AddOpenButton(CharacterScreenController sheet)
        {
            var name = CompanionRenameSheetControl.NameLabelOf(sheet);
            if (name == null) return;
            OpenButton = CompanionRenameSheetControl.NativeButton(name.transform, "KMC_BardingOpen", "Barding", true, () => Turn(() => { opened = !opened; page = 0; }), 0f);
            if (OpenButton == null) return;
            var rect = (RectTransform)OpenButton.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, .5f);
            rect.anchoredPosition = Vector2.zero;
            OpenButton.SetActive(true);
        }

        private void Turn(Action change)
        {
            change();
            if (enabled && Open) Make(); else End();
        }

        private BardingTicket Ticket(UnitEntityData unit) =>
            new BardingTicket(made, window, unit, unit?.Descriptor?.Master.Value, Drawing?.GetValue(window) is Component drawing && !drawing.gameObject.activeInHierarchy);

        // One click carries out an order; only taking one suit off for another is asked about first.
        private void Order(BardingTicket ticket, UnitEntityData unit, ItemEntityArmor suit, bool takeOff, ItemEntityArmor worn, bool open)
        {
            if (takeOff) Carry(ticket, unit, suit, () => BardingEquipment.TakeOff(unit, suit), SlotAction.Take);
            else if (worn == null) Carry(ticket, unit, suit, () => BardingEquipment.PutOn(unit, suit, null), SlotAction.Put);
            else if (CompanionNameService.Current?.Dialog.OpenConfirm(Question(unit, suit, worn),
                yes => { if (yes) Carry(ticket, unit, suit, () => open ? BardingEquipment.Exchange(unit, suit, worn) : BardingEquipment.PutOn(unit, suit, worn), SlotAction.Put); else LastOutcome = "cancelled"; }) != true) LastOutcome = "not asked";
        }

        internal static string Question(UnitEntityData unit, ItemEntityArmor suit, ItemEntityArmor worn) =>
            "Put " + suit.Name + " on " + unit.CharacterName + " instead of " + worn.Name + "?\n" + Totals(unit, suit) + worn.Name + " goes back to your inventory.";

        private static string Totals(UnitEntityData unit, ItemEntityArmor suit)
        {
            var change = BardingNumbers.Compare(unit, suit); var gifts = BardingNumbers.Gifts(unit, suit);
            var checks = change == null ? "" : BardingNumbers.Checks(change, true);
            return (change == null ? "What it changes on the sheet shows once it is worn.\n" : "Armor Class " + change.ArmorClass + " to " + change.NewArmorClass + ", speed " + change.Speed + " to " + change.NewSpeed + ".\n" +
                    (change.Attack == 0 ? "" : "Attack " + (change.Attack > 0 ? "+" : "") + change.Attack + ".\n") + (checks == null ? "What it changes on armor checks shows once it is worn.\n" : checks.Length == 0 ? "" : checks + ".\n")) +
                (gifts.Length == 0 ? "" : char.ToUpperInvariant(gifts[0]) + gifts.Substring(1) + ".\n");
        }

        private void Carry(BardingTicket ticket, UnitEntityData unit, ItemEntityArmor suit, Func<string> order, SlotAction sound)
        {
            // The answer may come after the window went on to another character and back, or closed: it belongs to the list that asked.
            var here = !disposed && enabled && Open;
            var late = ticket.Refusal(here ? Ticket(GroupController.Instance?.GetCurrentCharacter()) : null);
            if (late != null)
            {
                LastOutcome = late;
                if (here) EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(suit.Name + ": " + late, false));
                // The list that asked still stands, with rows that can no longer be carried out: it is made again. A newer one is left alone.
                if (here && ticket.Of(made)) Make();
                return;
            }
            try
            {
                var refusal = order();
                LastOutcome = refusal ?? "done";
                if (refusal == null) Game.Instance.UI.Common.UISound.PlayItemSound(sound, suit, true);
                else EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(suit.Name + ": " + refusal, false));
            }
            catch (Exception exception) { Broken("order", exception); }
            Renew();
        }

        // The sheet's numbers, this list and the game's own slots and stash all follow what the armor slot now holds, as after a change of the game's own
        // (InventorySlotsController.RefreshSlots).
        private void Renew()
        {
            if (!Open) return;
            try
            {
                window.Stash.Refresh();
                window.Doll.Refresh();
                EventBus.RaiseEvent<IUIUnitStatsRefresh>(handler => handler.Refresh());
            }
            catch (Exception exception) { Broken("page", exception); return; }
            Make();
        }

        // An order is carried out once, whatever fails around it.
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
            foreach (var part in new[] { panel, cover, OpenButton }) if (part != null) { part.SetActive(false); Object.Destroy(part); }
            panel = cover = OpenButton = NextPage = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Clear();
            window = null; frame = null;
            if (ReferenceEquals(Current, this)) Current = null;
        }

        private static FieldInfo Exact(FieldInfo field, int token) => field != null && field.MetadataToken == token ? field : null;
        private static MethodInfo Setter(string property, int token) => ImageType?.GetProperty(property)?.GetSetMethod() is MethodInfo setter && setter.MetadataToken == token ? setter : null;
    }
}
