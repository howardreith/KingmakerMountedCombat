using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

// The four cases that the change to the mod's own updates (#172, 0.3.8) left without a test. Each is played as the mod is, and
// then with one fault put into the mod or the game for this one process: the check that names the fault has to notice it.
static partial class Overhead
{
    private const string AsItIs = "as it is";
    // A planted fault and the case it is planted in.
    private const string In = " - ";

    // Plays the case. With a fault it must fail, and with exactly the check that is meant to notice. An error that the fault
    // causes by itself is named here; any other one fails the case as always.
    // If the fault makes the mod report an error, exactly this one and once: what it says, without where it was thrown.
    private static readonly System.Text.RegularExpressions.Regex thrownAt = new System.Text.RegularExpressions.Regex(@"^   (at \S.*\)( in .*:line \d+)?|--- End of [^-]* ---)$");
    private static string Said(string error) => string.Join("\n", error.Split('\n').Select(line => line.TrimEnd()).Where(line => !thrownAt.IsMatch(line)).ToArray()).TrimEnd();
    private static void Judge(string fault, string noticed, Action play, string itsError = null)
    {
        if (fault == AsItIs) { play(); return; }
        try { play(); }
        catch (CheckFailed found)
        {
            Runner.Trace("noticed: " + found.Message);
            if (!found.Message.Contains(noticed)) throw new CheckFailed("the fault was noticed by another check than '" + noticed + "': " + found.Message);
            if (itsError == null) return;
            string said = string.Join(" || ", ErrorLog.Errors.Select(Said).ToArray());
            var same = Enumerable.Range(0, Math.Min(said.Length, itsError.Length)).TakeWhile(at => said[at] == itsError[at]).Count();
            if (said != itsError) throw new CheckFailed("the mod reports the one error that this fault causes, and not '" + itsError.Substring(same) + "' but '" + said.Substring(same) + "' after the same " + same + " characters");
            ErrorLog.Errors.Clear();
            return;
        }
        throw new CheckFailed("the fault passed unnoticed: " + fault);
    }

    // The test's own look at a method, or a fault in it: before the method runs, or after it.
    private static void Hook(MethodInfo method, string before, string after = null, Type of = null)
    {
        if (method == null) throw new CheckFailed("there is no such method for " + (before ?? after));
        Func<string, HarmonyMethod> own = name =>
        {
            if (name == null) return null;
            var hook = typeof(Overhead).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            return new HarmonyMethod(of == null ? hook : hook.MakeGenericMethod(of));
        };
        HarmonyInstance.Create("kmc.tests.deferred." + (before ?? after)).Patch(method, own(before), own(after));
    }

    private static MethodInfo Method(Type type, string name, int parameters = -1) =>
        type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(method => method.Name == name && (parameters < 0 || method.GetParameters().Length == parameters));

    private static bool Skipped() => false;

    // ---- What must not change ----------------------------------------------------------------------------------------------

    // The same object, or the same value; two objects that only say they are equal are two. A value is the same if each of its fields is: the game's own
    // reference to a unit calls itself equal to one of the same id that leads to another unit.
    private sealed class Itself : IEqualityComparer<object>
    {
        bool IEqualityComparer<object>.Equals(object one, object other) => One(one, other);
        private static bool One(object one, object other)
        {
            if (ReferenceEquals(one, other)) return true;
            if (one == null || other == null || one.GetType() != other.GetType()) return false;
            if (one is string || one.GetType().IsPrimitive || one.GetType().IsEnum) return one.Equals(other);
            return one is ValueType && FieldsOf(one).All(field => One(field.GetValue(one), field.GetValue(other)));
        }
        int IEqualityComparer<object>.GetHashCode(object of) => 0;
    }
    private static bool Same(IEnumerable<object> one, IEnumerable<object> other) => one.SequenceEqual(other, new Itself());

    // Always in the same order: that in which reflection names them may change between two calls.
    private static readonly Dictionary<Type, FieldInfo[]> fieldsOf = new Dictionary<Type, FieldInfo[]>();
    private static FieldInfo[] FieldsOf(object of)
    {
        if (fieldsOf.TryGetValue(of.GetType(), out var known)) return known;
        var all = new List<FieldInfo>();
        for (var type = of.GetType(); type != null; type = type.BaseType)
            all.AddRange(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).OrderBy(field => field.MetadataToken));
        return fieldsOf[of.GetType()] = all.ToArray();
    }

    // The object and what each of its fields holds at this moment. An object that stays where it is and is written to is not the same any more.
    private static IEnumerable<object> Inside(object of)
    {
        yield return of;
        foreach (var field in FieldsOf(of)) yield return field.GetValue(of);
        if (of is MechanicActionBarSlotAbility held && held.Ability != null) foreach (var part in Inside(held.Ability)) yield return part;
    }

    // Everything of the game that can be reached from some objects, field by field and entry by entry, to ask later whether it is still the same. Alone means a
    // unit that is over, without the world around it. Blueprints, what is Unity's own, the log and the observer's own notes are no part of it.
    private sealed class Reach
    {
        private sealed class ByItself : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object one, object other) => ReferenceEquals(one, other);
            int IEqualityComparer<object>.GetHashCode(object of) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(of);
        }
        private static readonly IEqualityComparer<object> same = new Itself();
        private readonly List<KeyValuePair<object, object[]>> all = new List<KeyValuePair<object, object[]>>();
        private readonly bool alone;
        public int Count => all.Count;

        public Reach(bool alone, params object[] from)
        {
            this.alone = alone;
            var known = new HashSet<object>(new ByItself());
            var open = new Stack<object>(from);
            while (open.Count > 0)
            {
                var of = open.Pop();
                if (!(of is ValueType) && !known.Add(of)) continue;
                var inside = Read(of);
                // A value is compared where it is held.
                if (!(of is ValueType)) all.Add(new KeyValuePair<object, object[]>(of, inside));
                if (!Plain(of)) foreach (var value in inside) if (Leads(value)) open.Push(value);
            }
        }

        private static bool Many(object of) => of is Array || of is System.Collections.IEnumerable && (of.GetType().Namespace ?? "").StartsWith("System.Collections");
        // Numbers and nothing else, a million of them in one place: kept and compared as they lie there, because one by one takes half a second for each look.
        private static bool Plain(object of) => of is Array && of.GetType().GetElementType().IsPrimitive;
        private static byte[] Bytes(Array of)
        {
            var all = new byte[Buffer.ByteLength(of)];
            Buffer.BlockCopy(of, 0, all, 0, all.Length);
            return all;
        }
        private static int FirstOther(byte[] one, byte[] other)
        {
            if (one.Length != other.Length) return Math.Min(one.Length, other.Length);
            for (var at = 0; at < one.Length; at++) if (one[at] != other[at]) return at;
            return -1;
        }
        private static object[] Read(object of) => Plain(of) ? new object[] { Bytes((Array)of) } : Many(of) ? ((System.Collections.IEnumerable)of).Cast<object>().ToArray() : FieldsOf(of).Select(field => field.GetValue(of)).ToArray();

        private bool Leads(object value)
        {
            if (value == null || value is string || value is Delegate || value is MemberInfo || value is ScriptableObject) return false;
            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is UnityEngine.Object && (alone || !(value is MonoBehaviour))) return false;
            if (type.IsArray) return true;
            var space = type.Namespace ?? "";
            if (type.FullName.Contains("MountedExplorationObserver") || type.Name.Contains("Logger")) return false;
            if (alone && (value is UnitEntityData || value is Game || value is Player || type.Name == "SceneEntitiesState" || type.Name == "UnitGroup" || space.StartsWith("KingmakerMountedCombat"))) return false;
            return space == "" || new[] { "Kingmaker", "TurnBased", "Pathfinding", "System.Collections" }.Any(space.StartsWith);
        }

        // The first thing that is not the same any more, or nothing.
        public string Changed()
        {
            foreach (var one in all)
            {
                object[] was = one.Value, now = Read(one.Key);
                if (Plain(one.Key))
                {
                    var other = FirstOther((byte[])was[0], (byte[])now[0]);
                    if (other >= 0) return one.Key.GetType().Name + " is other from byte " + other + " on";
                    continue;
                }
                if (was.Length != now.Length) return one.Key.GetType().Name + " has " + now.Length + " entries, not " + was.Length;
                for (var at = 0; at < was.Length; at++)
                    if (!same.Equals(was[at], now[at])) return one.Key.GetType().Name + "." + (Many(one.Key) ? at.ToString() : FieldsOf(one.Key)[at].Name) + "=" + Which(was[at]) + " -> " + Which(now[at]) + (was[at] is ValueType ? " inside" : "");
            }
            return null;
        }
    }

    // Every field of the object that says something by itself, with its name; but not what is Unity's own. If asked, also which object every other field
    // holds, and which ones a list holds: that says something in this process only.
    private static IEnumerable<string> Simple(string whose, object of, bool itself = false)
    {
        foreach (var field in FieldsOf(of))
        {
            if ((field.DeclaringType.Namespace ?? "").StartsWith("UnityEngine")) continue;
            object value = field.GetValue(of);
            var type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
            string text = null;
            if (type == typeof(UnitEntityData)) text = (value as UnitEntityData)?.UniqueId ?? "none";
            else if (value is System.Collections.IDictionary known) text = string.Join("+", known.Cast<System.Collections.DictionaryEntry>().Select(entry => ((entry.Key as UnitEntityData)?.UniqueId ?? entry.Key.ToString()) + ":" + entry.Value).ToArray());
            else if (value is List<UnitEntityData> units) text = string.Join("+", units.Select(unit => unit.UniqueId).ToArray());
            else if (type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(TimeSpan)) text = value is float number ? number.ToString("R") : value?.ToString() ?? "none";
            else if (type == typeof(Vector3)) text = value == null ? "none" : Exact((Vector3)value);
            else if (type == typeof(Vector2)) text = value == null ? "none" : Exact((Vector2)value);
            else if (value is sbyte[] numbers) text = string.Join("+", numbers.Select(number => number.ToString()).ToArray());
            // What counts how often something is asked for.
            else if (value != null && (type.Name == "CountingGuard" || type.Name == "CountableFlag")) text = string.Join("+", Simple("", value).ToArray());
            // The way that is left to go.
            else if (value is Pathfinding.Path way) text = (itself ? Which(way) + " " : "") + (way.vectorPath == null ? "no way" : string.Join(" ", way.vectorPath.Select(Exact).ToArray()));
            else if (itself) text = value is System.Collections.ICollection many ? Which(many) + " " + string.Join("+", many.Cast<object>().Select(Which).ToArray()) : Which(value);
            if (text != null) yield return whose + "." + field.Name + "=" + text;
        }
    }
    private static string Which(object value) => value == null ? "none" : value is ValueType || value is string ? value.ToString() : value.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value).ToString("x");
    private static string Exact(Vector3 at) => at.x.ToString("R") + "," + at.y.ToString("R") + "," + at.z.ToString("R");

    // Whatever a fight or a walk consists of: whom and what the player has chosen, whose turn it is and what is left in it, and of every unit its place, its
    // damage, its conditions, buffs, abilities, resources and values, its bar, everything it has paid and still owes, its orders, how it moves and is shown, and
    // its marker with its strength.
    private static string[] Everything(Func<UnitCommand, string> named = null, bool itself = false)
    {
        named = named ?? Which;
        var all = new List<string> { "selected=" + string.Join("+", Game.Instance.UI.SelectionManager.SelectedUnits.Select(unit => unit.UniqueId).ToArray()), "chosen=" + (Game.Instance.SelectedAbilityHandler?.Ability?.Blueprint.name ?? "nothing"),
            "markers=" + ClickPointerManager.Instance.UnitMarks.Count, "mode=" + Game.Instance.CurrentMode };
        // What the game and the player hold, and the mod's own pairs: around a look of the observer.
        if (itself)
        {
            all.AddRange(Simple("game", Game.Instance, true).Concat(Simple("player", Game.Instance.Player, true)));
            for (var index = 0; index < (int)lookedAt.Get("PairCount"); index++)
            {
                var pair = lookedAt.Call("PairAt", index);
                all.AddRange(Simple("pair " + index, pair, true));
                foreach (var part in new[] { "Relationship", "Participant", "Combat" }) all.AddRange(Simple("pair " + index + "." + part, pair.Get(part), true));
            }
        }
        var turn = Game.Instance.TurnBasedCombatController?.CurrentTurn;
        all.Add("turn=" + (turn == null ? "nobody" : turn.Unit.UniqueId));
        if (turn != null)
        {
            all.AddRange(Simple("turn", turn, itself));
            if (turn.ActionsStates != null)
            {
                all.AddRange(Simple("turn.actions", turn.ActionsStates, itself));
                foreach (var kind in new[] { "FiveFootStep", "Move", "Standard", "Swift", "Free" })
                {
                    var action = turn.ActionsStates.Get(kind);
                    if (action != null) all.AddRange(Simple("turn." + kind, action, itself));
                }
            }
        }
        foreach (var unit in Game.Instance.State.Units.ToArray())
        {
            var id = unit.UniqueId;
            all.Add(id + ".at=" + Exact(unit.Position) + " " + unit.Orientation.ToString("R"));
            all.Add(id + ".damage=" + unit.Damage);
            all.Add(id + ".buffs=" + string.Join("+", unit.Descriptor.Buffs.RawFacts.Select(buff => buff.Blueprint.name).ToArray()));
            foreach (var buff in unit.Descriptor.Buffs.RawFacts) all.AddRange(Simple(id + "." + buff.Blueprint.name, buff, itself));
            all.Add(id + ".abilities=" + string.Join("+", unit.Descriptor.Abilities.Enumerable.Select(fact => fact.Blueprint.name + (fact.Active ? "" : " asleep")).ToArray()));
            all.Add(id + ".resources=" + string.Join("+", unit.Descriptor.Resources.PersistantResources.Select(resource => resource.Blueprint.name + ":" + resource.Amount).ToArray()));
            all.Add(id + ".values=" + string.Join("+", ((List<Kingmaker.EntitySystem.Stats.ModifiableValue>)unit.Stats.Get("m_AllStats")).Where(value => value != null).Select(value => value.Type + ":" + value.ModifiedValue).ToArray()));
            all.Add(id + ".bar=" + (unit.UISettings.Slots == null ? "none" : string.Join("+", unit.UISettings.Slots.Select(slot => slot is MechanicActionBarSlotAbility held && held.Ability != null ? held.Ability.Blueprint.name : slot == null || slot is MechanicActionBarSlotEmpty ? "" : slot.GetType().Name).ToArray())));
            all.AddRange(Simple(id + ".unit", unit, itself));
            all.AddRange(Simple(id + ".state", unit.Descriptor.State, itself));
            if (itself) all.AddRange(Simple(id + ".descriptor", unit.Descriptor, true));
            if (itself) all.AddRange(Simple(id + ".settings", unit.UISettings, true));
            all.AddRange(Simple(id + ".combat", unit.CombatState, itself));
            all.AddRange(Simple(id + ".prone", unit.Descriptor.State.Prone, itself).Concat(Simple(id + ".ai", unit.CombatState.AIData, itself)));
            if (unit.View != null)
            {
                var seen = unit.View.transform;
                all.AddRange(Simple(id + ".view", unit.View, itself).Concat(new[] { id + ".seen=" + Exact(seen.position) + " " + string.Join(",", new[] { seen.rotation.x, seen.rotation.y, seen.rotation.z, seen.rotation.w }.Select(part => part.ToString("R")).ToArray()) + " " + Exact(seen.lossyScale) + " " +
                    (seen.parent == null ? "free" : "on " + seen.parent.name) + " " + unit.View.gameObject.activeInHierarchy }));
            }
            // A rider has the game's agent, asleep, and the mod's, which moves them.
            if (unit.View != null)
                foreach (var agent in new[] { unit.View.AgentASP, unit.View.MovementAgent }.Where(agent => agent != null).Distinct())
                    all.AddRange(Simple(id + "." + agent.GetType().Name, agent, itself).Concat(new[] { id + "." + agent.GetType().Name + ".enabled=" + agent.enabled }));
            all.AddRange(Simple(id + ".paid", unit.CombatState.Cooldown));
            foreach (var order in Table.Orders(unit)) all.AddRange(new[] { id + ".order=" + (unit.Commands.Queue.Contains(order) ? "waits " : "in " + Array.IndexOf(unit.Commands.Raw, order) + " ") + named(order) + " " + (order.TargetUnit?.UniqueId ?? (order.Target == null ? "nowhere" : Exact(order.Target.Point))) }.Concat(Simple(id + "." + named(order), order, itself)));
            if (itself) all.Add(id + ".placement=" + Placement(unit));
            ClickPointerManager.Instance.UnitMarks.TryGetValue(unit, out var marker);
            all.Add(id + ".marker=" + (marker == null ? "none" : marker.IsVisible + "/" + marker.gameObject.activeSelf + "/" + marker.gameObject.activeInHierarchy + "/" + marker.enabled + " " + Exact(marker.transform.lossyScale) + " " + ((float)marker.Get("m_CurrentTransparency")).ToString("R") + " " + Exact(marker.transform.position)));
        }
        return all.ToArray();
    }

    // What the two do not have in common, and nothing if they are the same.
    private static string Difference(string[] one, string[] other)
    {
        if (one.SequenceEqual(other)) return null;
        string[] gone = one.Except(other).ToArray(), come = other.Except(one).ToArray();
        return string.Join(" ", gone.Take(4).ToArray()) + " -> " + string.Join(" ", come.Take(4).ToArray()) + " (" + Math.Max(gone.Length, come.Length) + ")";
    }

    // The observer's look itself, and not only the frame it is in: whatever there is just before it is there just after it.
    private static string[] beforeTheLook;
    private static string changedByLooking;
    private static int looks, samples;
    // Where it takes a sample, also whatever can be reached from the game and the mod's pairs.
    private static Reach reach;
    private static void BeforeTheLook(object __instance)
    {
        beforeTheLook = Everything(null, true);
        reach = Time.unscaledTime < (float)__instance.Get("nextSample") ? null : new Reach(false, Game.Instance, ClickPointerManager.Instance, lookedAt);
    }
    private static void AfterTheLook()
    {
        looks++;
        samples += reach == null ? 0 : 1;
        if (samples == 1 && reach != null) Runner.Trace("around a sample " + reach.Count + " objects are compared");
        changedByLooking = changedByLooking ?? Difference(beforeTheLook, Everything(null, true)) ?? reach?.Changed();
        reach = null;
    }
    private static object lookedAt, ledger;
    // For which order, and when, the mod has it that the unit's marker was put down last.
    private static string Placement(UnitEntityData unit)
    {
        object table = ledger.Get("placements");
        var asked = new object[] { unit, null };
        return (bool)table.GetType().GetMethod("TryGetValue").Invoke(table, asked) ? Which((asked[1].Get("Command") as WeakReference)?.Target) + " in frame " + asked[1].Get("Frame") : "none";
    }
    private static Action OnlyLooks(Table table, object root)
    {
        lookedAt = root.Get("world");
        ledger = ModType(root, "MountedDestinationMarkers").GetFields(BindingFlags.Static | BindingFlags.NonPublic).Single(field => field.Name == "placements").GetValue(null);
        Hook(Method(ModType(root, "MountedExplorationObserver"), "Update", 0), nameof(BeforeTheLook), nameof(AfterTheLook));
        return () => table.Check(looks > 0 && changedByLooking == null, "the observer only looks: " + changedByLooking);
    }

    // The player's bar as it has to be: in every place the very entry with the very ability, or nothing, but for the place that belongs to the button; and
    // the unit's own abilities.
    private sealed class Bar
    {
        private readonly UnitEntityData unit;
        private readonly List<object>[] wanted;
        private readonly object[] abilities;
        public int Button;

        public Bar(UnitEntityData unit, int button)
        {
            this.unit = unit;
            Button = button;
            // The game lengthens a bar to its full size when it first reads it. Here it does so now, and the length must not change any more.
            var filled = unit.UISettings.Slots.ToArray();
            // The empty places that the player left are this unit's.
            foreach (var empty in filled.OfType<MechanicActionBarSlotEmpty>()) empty.Unit = unit;
            var inside = filled.SelectMany(slot => slot == null ? new object[] { null } : Inside(slot)).ToArray();
            abilities = Ordinaries();
            unit.UISettings.GetSlot(0, unit);
            // The mod is asked at this reading, too, and must leave the bar as the player filled it; what is added to it holds nothing, and is nobody else's.
            var read = unit.UISettings.Slots;
            Func<MechanicActionBarSlot, bool> free = slot => slot == null || slot is MechanicActionBarSlotEmpty && slot.Unit == unit;
            if (read.Length != 140 || !read.Select((slot, at) => at < filled.Length && ReferenceEquals(slot, filled[at]) || (at == 0 && Nothing(filled[at]) || at >= filled.Length) && free(slot)).All(kept => kept) ||
                !Same(inside, filled.SelectMany(slot => slot == null ? new object[] { null } : Inside(slot))) || !Same(abilities, Ordinaries()))
                throw new CheckFailed("the first reading leaves the player's own arrangement as it is");
            wanted = unit.UISettings.Slots.Select(Entry).ToArray();
            wanted[button] = Entry(null);
            if (wanted.Count(entry => entry.Count > 2) < 10 || abilities.Length == 0) throw new CheckFailed("there is too little on the bar to compare");
        }

        private object[] Ordinaries() => unit.Descriptor.Abilities.Enumerable.Where(fact => !fact.Blueprint.name.StartsWith("KMC_")).SelectMany(Inside).ToArray();
        private static bool Nothing(MechanicActionBarSlot slot) => slot == null || slot is MechanicActionBarSlotEmpty;
        // The game makes an empty place of this unit out of none as soon as it reads it; one of another unit is something else.
        private List<object> Entry(MechanicActionBarSlot slot) => Nothing(slot) ? new List<object> { "nothing", slot == null ? unit : slot.Unit } : Inside(slot).ToList();

        // The player puts it there, or empties the place.
        public void Puts(int at, MechanicActionBarSlot slot)
        {
            wanted[at] = Entry(slot);
            unit.UISettings.SetSlot(slot, at);
        }

        // Anywhere: the player has not put the button into its place yet.
        public void Check(Table table, string when = "in every frame", bool anywhere = false)
        {
            Places(table, when, anywhere);
            table.Check(Same(abilities, Ordinaries()), when + ": the player's own arrangement stays, and the unit's own abilities");
        }

        public void Places(Table table, string when, bool anywhere = false)
        {
            var now = unit.UISettings.Slots;
            table.Check(now.Length == wanted.Length, when + ": the player's own arrangement stays, all of it");
            var wrong = Enumerable.Range(0, wanted.Length).Where(at => !((anywhere || at == Button) && wanted[at].Count == 2 && OwnSlot(now[at])) && !Same(wanted[at], Entry(now[at]))).ToArray();
            table.Check(wrong.Length == 0, when + ": the player's own arrangement stays, and not otherwise in " + string.Join(",", wrong));
        }
    }

    // Nobody but this one unit has anything of the mod, as an ability or on the bar.
    private static void NobodyElse(Table table, UnitEntityData owner)
    {
        var others = Game.Instance.State.Units.Where(unit => unit != owner && (Own(unit).Length > 0 || unit.UISettings.Slots != null && unit.UISettings.Slots.Any(OwnSlot))).ToArray();
        table.Check(others.Length == 0, "nobody else has a control: " + string.Join(", ", others.Select(unit => unit.UniqueId).ToArray()));
    }

    // ---- KI12B1: the rider and the pet are other objects under the same ids -------------------------------------------------

    [Scenario("Rider and pet are replaced together under the same ids: pair, action bar and button follow the new ones",
        "on foot", "riding", "on foot, a load", "riding, a load")]
    private static void SameIds(string when) => PlaySameIds(when);

    private const string ByIds = "a roster compared by ids", Missed = "a departure that is missed", Unheard = "an end nobody hears of", Lost = "the saved places are lost",
        LateWrite = "a late write", LateAbility = "a late ability", Twice = "the two are admitted to a second pair", LateChange = "a late change inside a place";

    [Scenario("A fault in following replaced units is noticed", ByIds + In + "on foot", Missed + In + "on foot", Unheard + In + "riding", Unheard + In + "riding, a load",
        Lost + In + "on foot, a load", Lost + In + "riding, a load", LateWrite + In + "riding", LateAbility + In + "on foot, a load", LateChange + In + "riding, a load", Twice + In + "on foot")]
    private static void SameIdsFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), when = item.Substring(item.IndexOf(In) + In.Length);
        var noticed = fault == ByIds ? "the new rider has the button once, in its place" : fault == Missed || fault == Unheard ? "the old two keep nothing of the mod" :
            fault == Lost ? "the new rider has the button once, in its place" : fault == Twice ? "one pair knows the new two" : fault == LateChange ? "the old two stay as they are" : "nothing more is written to the old two";
        var itsError = fault == Unheard ? "the mod: Mounted pair update failed; retained local cleanup: System.InvalidOperationException: Mounted cleanup retry retained runtime residue: RestoreMovementAuthority: InvalidOperationException: Best-effort movement-authority restoration encountered residue. <- NullReferenceException: Object reference not set to an instance of an object." : null;
        Judge(fault, noticed, () => PlaySameIds(when, (root, old) =>
        {
            var host = ModType(root, "ToolbarHost");
            if (fault == ByIds) Hook(Method(ModType(root, "ToolbarRoster"), "Same"), nameof(SameById));
            else if (fault == Missed) foreach (var write in new[] { "ClearSlot", "RemoveManagedFacts" }) Hook(Method(host, write), nameof(Skipped));
            else if (fault == Unheard) Hook(Method(ModType(root, "MountedLifecycleSubscriber"), "HandleUnitDestroyed"), nameof(Skipped));
            else if (fault == Lost) Hook(Method(ModType(root, "NativeMountedControlService"), "RestorePersistentSlots"), nameof(Skipped));
            else if (fault == Twice) Hook(Method(ModType(root, "MountedWorldService"), "UpdatePairs"), null, nameof(AdmitsAgain));
            else
            {
                // By the mod's own hand, in its update, once the new two ride; and it leaves no trace on the unit.
                var hand = Activator.CreateInstance(host, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { root.Get("nativeControls") }, null);
                var button = (BlueprintAbility)root.Get("nativeControls").Get("mountStateAbility");
                var bar = old.UISettings.Slots;
                late = fault == LateWrite ? () => { var was = bar[50]; hand.Call("ClearSlot", old, 50); bar[50] = was; } : fault == LateChange ? () => ((MechanicActionBarSlotAbility)bar[9]).Ability = ((MechanicActionBarSlotAbility)bar[10]).Ability : (Action)(() => { old.Descriptor.Abilities.AddFact(button, null); hand.Call("RemoveManagedFacts", old); });
                lateTo = fault == LateChange ? null : old;
                Hook(Method(ModType(root, "NativeMountedControlService"), "Update"), null, nameof(Late));
            }
        }), itsError);
    }

    private static bool SameById(List<object> one, List<object> other, ref bool __result)
    {
        Func<object, object> id = entry => entry is UnitEntityData unit ? unit.UniqueId : entry;
        __result = one.Select(id).SequenceEqual(other.Select(id));
        return false;
    }

    private static Action late;
    // To whom, if it is to leave no trace.
    private static UnitEntityData lateTo;
    private static void Late()
    {
        if (late == null || !rides) return;
        var write = late;
        late = null;
        var before = lateTo == null ? null : Kept(lateTo, true);
        write();
        if (before != null && !Same(before, Kept(lateTo, true))) throw new InvalidOperationException("The late write leaves a trace.");
    }

    // Once, right after they got on: the mod frees such a place again in its next update.
    private static bool admitted;
    private static void AdmitsAgain(object __instance)
    {
        object first = __instance.Call("PairAt", 0).Get("Relationship"), rider = first.Get("Rider");
        if (!rides || rider == null || admitted) return;
        admitted = true;
        var second = (int)__instance.Get("PairCount") > 1 ? __instance.Call("PairAt", 1) : __instance.Call("ConstructPair");
        second.Set("AdmissionSession", Game.Instance.Player).Set("AdmissionRider", rider).Set("AdmissionMount", first.Get("Mount"));
    }

    // Everything that is written to a unit that is over, in the order it happens: its bar and its abilities, buffs and features.
    private static readonly Dictionary<object, string> over = new Dictionary<object, string>();
    private static readonly List<string> written = new List<string>();
    private static void Write(object part, string what) { if (over.TryGetValue(part, out var whose)) written.Add(whose + " " + what); }
    private static void WroteSlot(UnitUISettings __instance, MechanicActionBarSlot slot, int index) => Write(__instance, "slot " + index + (slot == null || slot is MechanicActionBarSlotEmpty ? " emptied" : " filled"));
    private static void GaveFact(FactCollection __instance, BlueprintFact blueprint) => Write(__instance, "is given " + blueprint.name);
    private static void TookFact(FactCollection __instance, Fact fact) => Write(__instance, "loses " + fact.Blueprint.name);
    private static void TookFacts(FactCollection __instance, BlueprintFact blueprint) => Write(__instance, "loses every " + blueprint.name);

    private static void PlaySameIds(string when, Action<object, UnitEntityData> spoil = null)
    {
        // Before the mod loads: a method as small as SetSlot is built into whoever is compiled first.
        Hook(typeof(UnitUISettings).GetMethod("SetSlot"), nameof(WroteSlot));
        Hook(typeof(FactCollection).GetMethod("AddFact"), nameof(GaveFact));
        Hook(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), nameof(TookFact));
        Hook(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(BlueprintFact) }), nameof(TookFacts));
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), controls = root.Get("nativeControls"), pairs = root.Get("world");
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        UnitEntityData rider = table.Rider, pet = table.Mount;
        Follow(pairs);
        FillBar(rider);
        var oldBar = new Bar(rider, Place);
        eachFrame = () => oldBar.Check(table, "before the button is in its place", true);
        Pass(world, 5);
        // The player keeps the button in a place of their own choice.
        PutButton(rider, Place);
        eachFrame = () => oldBar.Check(table, "before the two are replaced");
        Pass(world, 3);
        oldBar.Check(table, "before the two are replaced");
        table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is where the player put it: " + string.Join(",", Buttons(rider, button)));
        if (when.StartsWith("riding")) Press(table, rider, button, true, pairs);
        eachFrame = () => { };
        var rows = controls.Call("CapturePersistentSlots", false, true);
        spoil?.Invoke(root, rider);

        var old = new[] { rider, pet };
        foreach (var unit in old)
            foreach (var part in new object[] { unit.UISettings, unit.Descriptor.Abilities, unit.Descriptor.Buffs, unit.Descriptor.Progression.Features }) over[part] = unit == rider ? "rider" : "pet";
        rides = false;
        world.End(rider);
        world.End(pet);
        UnitEntityData newRider = world.Again(rider), newPet = world.Again(pet, Table.Mounts["Horse"].Skip(1).ToArray());
        table.Check(newRider != rider && newPet != pet && newRider.UniqueId == rider.UniqueId && newPet.UniqueId == pet.UniqueId, "both are other objects under the same ids");
        if (when.EndsWith("a load")) world.AnotherPlayer(); else Game.Instance.Player.InvalidateCharacterLists();
        newPet.Descriptor.SetMaster(newRider);
        newRider.Descriptor.Progression.Features.AddFeature((Kingmaker.Blueprints.Classes.BlueprintFeature)root.Get("horseCompanion").Get("horseFeature"));
        // A save holds no button, only the mod's own rows about it; without one the bar comes along as it was, bound to the old unit's abilities.
        FillBar(newRider);
        // As it is before the mod has done anything to it.
        var bar = new Bar(newRider, Place);
        if (!when.EndsWith("a load")) newRider.UISettings.Slots[Place] = new MechanicActionBarSlotAbility { Ability = ((MechanicActionBarSlotAbility)rider.UISettings.Slots[Place]).Ability, Unit = newRider };
        table.Check(newRider.Descriptor.Pet == newPet && new[] { newRider, newPet }.All(unit => Game.Instance.Player.PartyCharacters.Any(member => member.Value == unit)), "the party holds the new two");

        Action paired = () =>
        {
            for (var index = 0; index < (int)pairs.Get("PairCount"); index++)
            {
                object pair = pairs.Call("PairAt", index), relationship = pair.Get("Relationship");
                table.Check(!new[] { relationship.Get("Rider"), relationship.Get("Mount"), pair.Get("AdmissionRider"), pair.Get("AdmissionMount") }.Any(old.Contains), "no pair keeps an old unit");
            }
            table.Check(old.All(unit => pairs.Call("ForActor", unit) == null && pairs.Call("ForCommands", unit.Commands) == null), "nothing of the old two leads to a pair");
        };
        Action<string> bound = at => table.Check(Works(newRider, button) && Facts(newPet, button) == 0 && Buttons(newRider, button).SequenceEqual(new[] { Place }), at + ": the new rider has the button once, in its place, and the pet none: " + Facts(newRider, button) + " in " + string.Join(",", Buttons(newRider, button)));

        var linked = Links(newRider, newPet);
        // With the units the game ended their abilities. What is left of the mod on them, the button on the bar, goes in its next update: the last that is written to them.
        var kept = old.Select(unit => Kept(unit, false)).ToArray();
        // What a click found then is judged after what is left of the old two.
        string unanswered = null;
        if (when.EndsWith("a load"))
        {
            controls.Call("RestorePersistentSlots", rows, true);
            // At once, and not only when the next update comes.
            bound("after the saved places are given back");
            unanswered = Asks(newRider, controls, "after the saved places are given back");
            bar.Check(table, "after the saved places are given back");
        }
        Pass(world, 1);
        Runner.Trace("taken off the old two: " + string.Join(", ", written.ToArray()));
        paired();
        bound("in the next update");
        unanswered = unanswered ?? Asks(newRider, controls, "in the next update");
        bar.Check(table, "in the next update");
        NobodyElse(table, newRider);
        table.Check(old.All(unit => Own(unit).Length == 0 && (unit.UISettings.Slots == null || !unit.UISettings.Slots.Any(OwnSlot))), "the old two keep nothing of the mod");
        table.Check(written.SequenceEqual(new[] { "rider slot " + Place + " emptied" }), "the button is taken off once, and nothing else is written: " + string.Join(", ", written.ToArray()));
        table.Check(old.Select(unit => Kept(unit, false)).Zip(kept, Same).All(same => same), "the old two lose nothing else");
        table.Check(unanswered == null, unanswered);
        oldBar.Places(table, "the old rider's bar");
        table.Check(transitions.SequenceEqual(when.StartsWith("riding") ? new[] { "off" } : new string[0]), "the old rider is taken off once, if they rode: " + string.Join(", ", transitions.ToArray()));
        transitions.Clear();
        var last = written.Count;
        kept = old.Select(unit => Kept(unit, true)).ToArray();
        var whole = old.Select(unit => new Reach(true, unit)).ToArray();
        eachFrame = () =>
        {
            bound("in every frame");
            table.Check(Same(linked, Links(newRider, newPet)), "the new two stay each other's");
            bar.Check(table);
            NobodyElse(table, newRider);
            table.Check(written.Count == last, "nothing more is written to the old two: " + string.Join(", ", written.Skip(last).ToArray()));
            table.Check(old.Select(unit => Kept(unit, true)).Zip(kept, Same).All(same => same), "the old two stay as they are");
            var other = whole.Select(one => one.Changed()).FirstOrDefault(change => change != null);
            table.Check(other == null, "nothing that belongs to the old two changes: " + other);
            paired();
        };
        Pass(world, 5);
        NoPair(table, pairs, newRider, newPet);
        table.Check(Offered(newRider, controls), "the player finds the control, and no other one for it: " + Listed(newRider, controls));
        Pass(world, 1);
        NoPair(table, pairs, newRider, newPet);

        var always = eachFrame;
        // Twice: whoever got off gets on again, in the place that is free again.
        var places = 0;
        foreach (var ride in new[] { "the first ride", "the second ride" })
        {
            eachFrame = always;
            Press(table, newRider, button, true, pairs);
            eachFrame = () => { always(); OnePair(table, pairs, newRider, newPet); };
            eachFrame();
            if (places == 0) places = (int)pairs.Get("PairCount");
            table.Check((int)pairs.Get("PairCount") == places, "the next ride needs no other place: " + pairs.Get("PairCount") + " after " + places);
            Pass(world, 10);
            table.Check(Offered(newRider, controls), "the player finds the control during " + ride + ", and no other one for it: " + Listed(newRider, controls));
            Pass(world, 10);
            eachFrame = always;
            Press(table, newRider, button, false, pairs);
            eachFrame = () => { always(); NoPair(table, pairs, newRider, newPet); };
            Pass(world, 20);
            table.Check(transitions.Count == 0, "nobody gets on or off unasked: " + string.Join(", ", transitions.ToArray()));
            table.Check(Offered(newRider, controls), "the player finds the control after " + ride + ", and no other one for it: " + Listed(newRider, controls));
            Pass(world, 1);
            // The ground of this world is at 0.
            table.Check(newRider.View.transform.parent != newPet.View.transform && !newRider.View.transform.IsChildOf(newPet.View.transform) && Math.Abs(newRider.Position.y) < 0.01f && Math.Abs(newRider.View.transform.position.y) < 0.01f,
                "the new rider stands on the ground after " + ride + ": " + newRider.Position.y + " and " + newRider.View.transform.position.y);
        }
        eachFrame = () => { };
    }

    // One owner in the mod's register, and one pair that knows these two: by their objects and by their lists of commands.
    private static void OnePair(Table table, object pairs, UnitEntityData rider, UnitEntityData mount)
    {
        object register = pairs.Get("Registry"), pair = pairs.Call("ForActor", rider);
        var all = Enumerable.Range(0, (int)pairs.Get("PairCount")).Select(index => pairs.Call("PairAt", index)).ToArray();
        table.Check(pair != null && pair == pairs.Call("ForActor", mount) && pair == pairs.Call("ForCommands", rider.Commands) && pair == pairs.Call("ForCommands", mount.Commands), "both lead to the same pair");
        object relationship = pair.Get("Relationship"), owner = relationship.Get("PairOwner");
        table.Check(relationship.Get("State").ToString() == "Mounted" && relationship.Get("Rider") == rider && relationship.Get("Mount") == mount, "the live pair is these two");
        table.Check((int)register.Get("OwnerCount") == 1 && owner != null && register.Call("OwnerAt", 0) == owner && owner.Get("Rider") == rider && owner.Get("Mount") == mount && register.Call("FindOwner", rider) == owner && register.Call("FindOwner", mount) == owner, "the register holds them once");
        // A pair's place that was used before may be kept empty for the next one.
        table.Check(all.Where(other => other != pair).All(Empty) && all.Count(one => one.Get("AdmissionRider") == rider || one.Get("AdmissionMount") == mount) == 1, "one pair knows the new two");
    }

    private static bool Empty(object pair) => pair.Get("AdmissionSession") == null && pair.Get("AdmissionRider") == null && pair.Get("AdmissionMount") == null && pair.Get("Relationship").Get("PairOwner") == null &&
        pair.Get("Relationship").Get("State").ToString() == "Unmounted" && (bool)pair.Get("Relationship").Get("Runtime").Get("NoPreparedPairResidue") &&
        // Or the mod would not take it for the next pair.
        (bool)pair.Get("Participant").Get("CanReleaseBoundary") && !(bool)pair.Get("Combat").Get("HasRetainedPairCommands") && !(bool)pair.Get("Relationship").Get("ContinuousDriveCleanupPending");

    // Nobody rides, nothing of a pair is left to do, every place of a pair is free again, and the register would take these two at once.
    private static void NoPair(Table table, object pairs, UnitEntityData rider, UnitEntityData mount)
    {
        var refusal = pairs.Get("Registry").Call("AdmissionRefusal", Game.Instance.Player, Game.Instance.Player.GameId, rider, mount, 1);
        table.Check(refusal == null, "the two could ride: " + refusal);
        table.Check(new[] { rider, mount }.All(unit => pairs.Call("ForActor", unit) == null && pairs.Call("ForCommands", unit.Commands) == null), "nothing leads from the two to a pair");
        var all = Enumerable.Range(0, (int)pairs.Get("PairCount")).Select(index => pairs.Call("PairAt", index)).ToArray();
        table.Check((int)pairs.Get("Registry").Get("OwnerCount") == 0 && all.All(Empty), "no pair is left: " + string.Join(", ", all.Select(pair => pair.Get("Relationship").Get("State") + " for " + ((pair.Get("AdmissionRider") as UnitEntityData)?.UniqueId ?? "nobody") + " on " + ((pair.Get("AdmissionMount") as UnitEntityData)?.UniqueId ?? "nothing") + ", owner " + (pair.Get("Relationship").Get("PairOwner") != null) + ", residue " + !(bool)pair.Get("Relationship").Get("Runtime").Get("NoPreparedPairResidue") + ", session " + (pair.Get("AdmissionSession") != null) + ", free " + pair.Get("Participant").Get("CanReleaseBoundary")).ToArray()));
    }

    private static int Facts(UnitEntityData unit, BlueprintAbility button) => unit.Descriptor.Abilities.Enumerable.Count(fact => fact.Blueprint == button);

    // The unit has the button once, and it works.
    private static bool Works(UnitEntityData unit, BlueprintAbility button) => Facts(unit, button) == 1 && unit.Descriptor.Abilities.GetAbility(button).Active && !button.Hidden;
    // And the player finds it in the list of abilities, from where it gets onto the bar. To look there makes the mod reserve a place for a pair until its
    // next update, so this is not asked in every frame.
    private static bool Offered(UnitEntityData unit, object controls)
    {
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        return Works(unit, button) && Listed(unit, controls) == button.name;
    }
    // What the list shows for getting on and off: the button, and never one of the two abilities that it stands for.
    private static string Listed(UnitEntityData unit, object controls) => string.Join("+", unit.Descriptor.Abilities.Enumerable
        .Where(fact => new[] { "mountStateAbility", "mountAbility", "dismountAbility" }.Any(control => fact.Blueprint == (BlueprintAbility)controls.Get(control)) && !fact.Hidden).Select(fact => fact.Blueprint.name).ToArray());

    // The places where the unit's bar holds the button; one that is not bound to the unit's own live ability counts as -1 - place.
    private static int[] Buttons(UnitEntityData unit, BlueprintAbility button)
    {
        var fact = unit.Descriptor.Abilities.GetAbility(button);
        return unit.UISettings.Slots.Select((slot, at) => new { slot, at }).Where(entry => entry.slot is MechanicActionBarSlotAbility held && held.Ability != null && held.Ability.Blueprint == button)
            .Select(entry => { var held = (MechanicActionBarSlotAbility)entry.slot; return fact != null && ReferenceEquals(held.Ability, fact.Data) && held.Unit == unit && held.Ability.Caster.Unit == unit ? entry.at : -1 - entry.at; }).ToArray();
    }

    private const int Place = 30;

    // The player moves the button there.
    private static void PutButton(UnitEntityData rider, int place)
    {
        var was = Array.FindIndex(rider.UISettings.Slots, OwnSlot);
        if (was < 0) throw new CheckFailed("the rider has no button to move");
        rider.UISettings.SetSlot(rider.UISettings.Slots[was], place);
        rider.UISettings.SetSlot(null, was);
    }

    // Time goes on. The table watches its first rider, who may be gone here.
    private static Action eachFrame = () => { };
    private static void Pass(GameWorld world, int frames)
    {
        for (var frame = 0; frame < frames; frame++) { world.Frame(); Game.Instance.AbilityExecutor.Tick(); eachFrame(); }
    }

    // What a unit consists of as far as the mod ever writes to one; without the mod's own, a button of the mod counts as the empty place of this unit that it leaves.
    private static List<object> Kept(UnitEntityData unit, bool withTheMods)
    {
        var all = new List<object>();
        foreach (System.Collections.IEnumerable part in new System.Collections.IEnumerable[] { unit.UISettings.Slots, unit.Descriptor.Abilities.RawFacts, unit.Descriptor.Buffs.RawFacts, unit.Descriptor.Progression.Features.RawFacts, unit.Commands.Raw, unit.Commands.Queue, unit.Stats.AC.Modifiers })
        {
            all.Add(part == null);
            if (part != null) all.AddRange(part.Cast<object>().Where(entry => withTheMods || !(entry is Ability own && own.Blueprint.name.StartsWith("KMC_")))
                .SelectMany((entry, at) => !withTheMods && ReferenceEquals(part, unit.UISettings.Slots) && (at == Place && (entry == null || entry is MechanicActionBarSlotEmpty) || entry is MechanicActionBarSlot slot && OwnSlot(slot))
                    ? new object[] { "empty", (entry as MechanicActionBarSlotEmpty)?.Unit ?? unit } : entry == null ? new object[] { null } : Inside(entry)));
        }
        all.AddRange(Inside(unit));
        all.AddRange(Inside(unit.Descriptor));
        all.AddRange(Inside(unit.UISettings));
        all.AddRange(Inside(unit.CombatState));
        all.AddRange(Inside(unit.CombatState.AIData));
        all.AddRange(Inside(unit.Descriptor.State));
        all.AddRange(Inside(unit.Descriptor.State.Prone));
        all.AddRange(Inside(unit.CombatState.Cooldown));
        all.Add(unit.Damage);
        all.Add(unit.Orientation);
        all.Add(unit.AutoUseAbility);
        all.Add(unit.Position);
        all.Add(unit.Descriptor.PetUniqueId);
        all.Add(unit.Descriptor.Master.UniqueId);
        return all;
    }

    // Every time the mod puts a rider on a mount or takes one off: "on" and "off", or what came of it instead.
    private static readonly List<string> transitions = new List<string>();
    // Somebody has got on since the two were replaced.
    private static bool rides;
    private static void WentOn(object __result) { transitions.Add((bool)__result.Get("Succeeded") ? "on" : "on, refused"); rides |= (bool)__result.Get("Succeeded"); }
    private static void WentOff(object __result) => transitions.Add((bool)__result.Get("Succeeded") ? "off" : "off, refused");

    private static void Follow(object pairs)
    {
        Hook(Method(ModType(pairs, "GameMountedRelationshipService"), "MountRiderOn", 3), null, nameof(WentOn));
        Hook(Method(ModType(pairs, "GameMountedRelationshipService"), "Dismount", 1), null, nameof(WentOff));
    }

    private static Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler Choice(UnitEntityData unit)
    {
        var game = Game.Instance;
        if (game.SelectedAbilityHandler == null) game.Set("SelectedAbilityHandler", game.DefaultPointerController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler>());
        // Empty hands: casting puts away what is in them.
        if (unit.View.HandsEquipment == null) unit.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(unit, null));
        return game.SelectedAbilityHandler;
    }

    // The button is not only there, it does its work: a click on it asks for the animal, by the unit's own ability to mount, and the player changes their mind.
    // What is wrong with that, or nothing.
    private static string Asks(UnitEntityData unit, object controls, string when)
    {
        var choice = Choice(unit);
        if (choice.Ability != null) return when + ": " + choice.Ability.Blueprint.name + " is chosen before the click";
        var pressed = (MechanicActionBarSlotAbility)unit.UISettings.Slots[Place];
        object[] inside = Inside(pressed).ToArray(), linked = Links(Game.Instance.State.Units.ToArray());
        pressed.OnClick();
        var same = ReferenceEquals(unit.UISettings.Slots[Place], pressed) && Same(inside, Inside(pressed)) && Same(linked, Links(Game.Instance.State.Units.ToArray()));
        var mounts = unit.Descriptor.Abilities.GetAbility((BlueprintAbility)controls.Get("mountAbility"));
        var wrong = mounts != null && mounts.Active && ReferenceEquals(choice.Ability, mounts.Data) ? null : when + ": a click on the button asks for the animal, and not for " + (choice.Ability?.Blueprint.name ?? "nothing");
        if (!same) wrong = wrong ?? when + ": the click leaves the button and everybody's pet and master as they are, and not " + pressed.Ability?.Blueprint.name;
        choice.DropAbility();
        return wrong;
    }

    // The player presses the button on this unit's bar: the rider, who was off, is on, or the other way round, by one transition.
    private static void Press(Table table, UnitEntityData unit, BlueprintAbility button, bool up, object pairs)
    {
        Func<string> state = () => pairs.Call("ForActor", unit)?.Get("Relationship").Get("State").ToString() ?? "Unmounted";
        string from = up ? "Unmounted" : "Mounted", to = up ? "Mounted" : "Unmounted";
        table.Check(state() == from, "the unit is " + from + " before the click, not " + state());
        table.Check(transitions.Count == 0, "nobody gets on or off unasked: " + string.Join(", ", transitions.ToArray()));
        var choice = Choice(unit);
        table.Check(choice.Ability == null, "nothing is chosen before the click");
        var place = Array.FindIndex(unit.UISettings.Slots, entry => entry is MechanicActionBarSlotAbility held && held.Ability != null && held.Ability.Blueprint == button);
        table.Check(place >= 0, "the button is on the bar");
        var pressed = (MechanicActionBarSlotAbility)unit.UISettings.Slots[place];
        object[] inside = Inside(pressed).ToArray(), linked = Links(Game.Instance.State.Units.ToArray());
        Action<string> leads = when => table.Check(Same(linked, Links(Game.Instance.State.Units.ToArray())), when + ": nobody gets another pet or master than they had");
        pressed.OnClick();
        leads("right after the click on the button");
        // The player still sees the button there, and not one of the abilities that it stands for.
        table.Check(ReferenceEquals(unit.UISettings.Slots[place], pressed) && Same(inside, Inside(pressed)), "the button is the same right after the click, and not " + pressed.Ability?.Blueprint.name);
        // To get on, the player shows the rider's own animal as well; to get off needs no target.
        var on = unit.Descriptor.Pet;
        if (up)
        {
            table.Check(choice.Ability != null && choice.Ability.Blueprint.name == "KMC_MountCompanionAbility" && state() == from && transitions.Count == 0, "the button asks for the animal, and waits for it: " + (choice.Ability?.Blueprint.name ?? "nothing is chosen") + ", " + state());
            // The player's next click comes later than that.
            var asks = choice.Ability;
            for (var frame = 0; frame < 3; frame++)
            {
                Pass(table.World, 1);
                table.Check(ReferenceEquals(unit.UISettings.Slots[place], pressed) && Same(inside, Inside(pressed)), "the button that waits is the one that was pressed");
                table.Check(ReferenceEquals(Game.Instance.SelectedAbilityHandler, choice) && ReferenceEquals(choice.Ability, asks) && state() == from && transitions.Count == 0 && !Table.Orders(unit).Any() && !Table.Orders(on).Any(), "the button still waits for the animal in every frame: " + (choice.Ability?.Blueprint.name ?? "nothing is chosen") + ", " + state());
            }
            table.Check(choice.OnClick(on.View.gameObject, on.Position, 0), "the animal is accepted");
            leads("right after the click on the animal");
        }
        else table.Check(choice.Ability == null, "to get off asks for no target: " + choice.Ability?.Blueprint.name);
        for (var left = 200; state() != to; left--) { table.Check(left > 0, "the button " + (up ? "puts the rider on" : "takes the rider off") + ", and not " + state()); Pass(table.World, 1); }
        // From the first frame on in which they ride.
        if (up) OnePair(table, pairs, unit, on);
        for (var frame = 0; frame < 10; frame++) { Pass(table.World, 1); if (up) OnePair(table, pairs, unit, on); }
        table.Check(state() == to && transitions.SequenceEqual(new[] { up ? "on" : "off" }), "one click is one transition: " + string.Join(", ", transitions.ToArray()));
        table.Check(choice.Ability == null, "nothing stays chosen after it");
        transitions.Clear();
    }

    // ---- KI12B2: the pet's link breaks in the middle of a repair of the bar ------------------------------------------------

    private const string NoPet = "no pet", OtherMaster = "the pet has another master", Stray = "the link names a stray", Taken = "no pet, its place is taken";

    [Scenario("The link to the pet breaks while the mod puts its button back: no button for another animal, and the player's bar stays as it is", NoPet, OtherMaster, Stray, Taken)]
    private static void BrokenLink(string how) => PlayBrokenLink(how);

    private const string Stale = "the repair goes on with the old link", Masterless = "the master is not asked", Wrong = "the wrong place is cleared", Forgotten = "the button is not bound again", Over = "a taken place is not seen",
        Chosen = "a click that fails chooses the other ability", Mixed = "a place gets another one's ability", Unseen = "the button is not in the list";

    [Scenario("A fault in repairing the bar is noticed", Stale + In + NoPet, Stale + In + OtherMaster, Stale + In + Stray, Stale + In + Taken, Masterless + In + OtherMaster, Masterless + In + Stray,
        Wrong + In + NoPet, Wrong + In + Stray, Forgotten + In + OtherMaster, Over + In + Taken,
        Chosen + In + NoPet, Chosen + In + OtherMaster, Mixed + In + NoPet, Mixed + In + Stray, Unseen + In + NoPet, Unseen + In + OtherMaster)]
    private static void BrokenLinkFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), how = item.Substring(item.IndexOf(In) + In.Length);
        Judge(fault, fault == Stale || fault == Masterless ? "right after the repair: only the ability given back before" : fault == Forgotten ? "the button is back in its place" : fault == Chosen ? "right after the repair: a click on the button chooses nothing" : fault == Unseen ? "the player finds the control" : "the player's own arrangement stays",
            () => PlayBrokenLink(how, root =>
            {
                var host = ModType(root, "ToolbarHost");
                if (fault == Stale || fault == Masterless) Hook(Method(ModType(root, "NativeMountedControlService"), "ShouldLease"), fault == Stale ? nameof(AsBefore) : nameof(AsIfItsMaster), nameof(AsItWas));
                else if (fault == Wrong) Hook(Method(host, "ClearSlot"), nameof(AnotherPlace));
                else if (fault == Chosen) Hook(typeof(MechanicActionBarSlotAbility).GetMethod("OnClick"), null, nameof(ChoosesTheOther));
                else if (fault == Mixed) Hook(Method(host, "ClearSlot"), null, nameof(MixesUp));
                else if (fault == Unseen) ((BlueprintAbility)root.Get("nativeControls").Get("mountStateAbility")).Hidden = true;
                else if (fault == Forgotten) Hook(Method(host, "BindControl"), nameof(Skipped));
                else Hook(Method(host, "ReadSlot"), null, nameof(SeemsToBeTheButton), Method(host, "ReadSlot").ReturnType);
            }));
    }

    // The link while it was whole, the frame it broke in, and the two it joined.
    private static UnitEntityData linkRider, linkPet;
    private static object petLink, masterLink;
    private static int brokeAt = -1;

    // Whom each of some units has as a pet and as a master: the references themselves, without following them.
    private static object[] Links(params UnitEntityData[] units) => units.SelectMany(unit => new[] { unit.Descriptor.Get("m_Pet"), unit.Descriptor.Master }).ToArray();
    private static void SetLink(object pet, object master) { linkRider.Descriptor.Set("m_Pet", pet); linkPet.Descriptor.Set("Master", master); }
    // For the rest of the frame in which it broke, the mod decides by the link as it was.
    private static void AsBefore(UnitEntityData unit, ref Action __state)
    {
        if (unit != linkRider || brokeAt != UnityStandIn.Frame) return;
        object pet = linkRider.Descriptor.Get("m_Pet"), master = linkPet.Descriptor.Master;
        __state = () => SetLink(pet, master);
        SetLink(petLink, masterLink);
    }
    // Whoever the rider's link names counts as an animal of the rider's.
    private static void AsIfItsMaster(UnitEntityData unit, ref Action __state)
    {
        var pet = unit == linkRider ? unit.Descriptor.Pet : null;
        if (pet == null) return;
        object master = pet.Descriptor.Master;
        __state = () => pet.Descriptor.Set("Master", master);
        pet.Descriptor.Set("Master", (UnitReference)unit);
    }
    private static void AsItWas(Action __state) => __state?.Invoke();
    private static void AnotherPlace(ref int index) => index = 9;
    private static void ChoosesTheOther(MechanicActionBarSlotAbility __instance)
    {
        var other = Own(__instance.Unit).FirstOrDefault(fact => fact.Blueprint != __instance.Ability.Blueprint);
        if (brokeAt >= 0 && Choice(__instance.Unit).Ability == null && other != null) Choice(__instance.Unit).SetAbility(other.Data);
    }
    private static void MixesUp(UnitEntityData unit) => ((MechanicActionBarSlotAbility)unit.UISettings.Slots[9]).Ability = ((MechanicActionBarSlotAbility)unit.UISettings.Slots[10]).Ability;
    // The mod's own line about the first ability it gives back. It goes on to the log like any other.
    private static Action<string> leased;
    private static void Leased(string str)
    {
        const string line = "Native mounted control fact leased: ability=";
        if (leased != null && str.Contains(line)) leased(str.Substring(str.IndexOf(line) + line.Length).Split(';')[0]);
    }
    private static void SeemsToBeTheButton<T>(UnitEntityData unit, int index, ref T __result) { if (unit == linkRider && index == Place && brokeAt >= 0) __result = (T)Enum.Parse(typeof(T), "PublicControl"); }

    private static void PlayBrokenLink(string how, Action<object> spoil = null)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        // An animal the rider could ride, but not the rider's: nobody's.
        var stray = world.Animal("Stray", 4, 8, Table.Mounts["Horse"][0], Table.Mounts["Horse"].Skip(1).ToArray());
        object root = Root(world), controls = root.Get("nativeControls"), pairs = root.Get("world");
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        UnitEntityData rider = linkRider = table.Rider, pet = linkPet = table.Mount;
        Follow(pairs);
        var choice = Choice(rider);
        FillBar(rider);
        // What holds in every frame until the player rides at the end, and what besides for the time being.
        var bar = new Bar(rider, Place);
        Action now = () => { };
        eachFrame = () => bar.Check(table, "before the button is in its place", true);
        Pass(world, 5);
        PutButton(rider, Place);
        eachFrame = () => bar.Check(table, "before the link breaks");
        Pass(world, 3);
        table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is where the player put it");
        petLink = rider.Descriptor.Get("m_Pet");
        masterLink = pet.Descriptor.Master;
        // Whole or broken, the link stays as it was made, and so do those of the others who come into it.
        var everybody = Game.Instance.State.Units.ToArray();
        Func<object[]> links = () => Links(everybody);
        var linked = links();
        // Only these two references change on purpose, and nothing else is taken over with them.
        Action<object, object> relink = (toPet, toMaster) =>
        {
            SetLink(toPet, toMaster);
            linked[2 * Array.IndexOf(everybody, rider)] = toPet;
            linked[2 * Array.IndexOf(everybody, pet) + 1] = toMaster;
        };
        Action<string> asLinked = when => table.Check(Same(linked, links()), when + ": nobody gets another pet or master than they had");
        spoil?.Invoke(root);

        bar.Check(table, "before the link breaks");
        eachFrame = () =>
        {
            asLinked("in every frame");
            bar.Check(table);
            NobodyElse(table, rider);
            table.Check(choice.Ability == null, "nothing is chosen that the player did not choose");
            table.Check(transitions.Count == 0, "nobody gets on or off: " + string.Join(", ", transitions.ToArray()));
            now();
        };
        // The mod's abilities are gone, as another mod's clean-up leaves them. While the mod gives them back, one after the other,
        // the link breaks: right after the first of them.
        string first = null;
        Ability given = null;
        Hook(typeof(UnityModManagerNet.UnityModManager.ModEntry.ModLogger).GetMethod("Log", new[] { typeof(string) }), null, nameof(Leased));
        leased = ability =>
        {
            leased = null;
            first = ability;
            given = Own(rider).SingleOrDefault(fact => fact.Active);
            brokeAt = UnityStandIn.Frame;
            relink(how == OtherMaster ? petLink : how == Stray ? (object)(UnitReference)stray : default(UnitReference), how == OtherMaster ? (UnitReference)party[1] : masterLink);
        };
        foreach (var own in Own(rider)) rider.Descriptor.Abilities.RemoveFact(own);

        Func<int> reserved = () => Enumerable.Range(0, (int)pairs.Get("PairCount")).Count(index => pairs.Call("PairAt", index).Get("AdmissionRider") == rider);
        // Nobody rides, has an order or has paid, whatever is left of the button and the mod's abilities and whichever animal it is tried on.
        Action<string, int> useless = (when, abilities) =>
        {
            var before = Everything();
            var left = Own(rider);
            var inside = left.SelectMany(Inside).ToArray();
            table.Check(left.Length == abilities, when + ": " + left.Length + " of the mod's abilities are there to try, and not " + abilities);
            // What the player can press by themselves, and only then what they cannot.
            var place = rider.UISettings.Slots[Place];
            var held = OwnSlot(place) ? Inside(place).ToArray() : null;
            if (held != null) place.OnClick();
            asLinked(when + ", after a click on the button");
            table.Check(choice.Ability == null, when + ": a click on the button chooses nothing, and not " + choice.Ability?.Blueprint.name);
            table.Check(held == null || ReferenceEquals(rider.UISettings.Slots[Place], place) && Same(held, Inside(place)), when + ": the click leaves the button as it is");
            table.Check(Same(inside, Own(rider).SelectMany(Inside)), when + ": the click leaves the mod's abilities as they are, and not " + string.Join(",", Own(rider).Select(fact => fact.Blueprint.name).ToArray()));
            foreach (var fact in left)
                foreach (var animal in new[] { pet, stray })
                {
                    choice.SetAbility(fact.Data);
                    table.Check(ReferenceEquals(choice.Ability, fact.Data), when + ": " + fact.Blueprint.name + " is chosen to try it");
                    table.Check(!choice.OnClick(animal.View.gameObject, animal.Position, 0), when + ": nothing can be used on " + animal.UniqueId);
                    asLinked(when + ", after a click on " + animal.UniqueId);
                    choice.DropAbility();
                }
            table.Check(Same(left, Own(rider)), when + ": to try them leaves the mod's abilities there");
            var changed = Difference(before, Everything());
            table.Check(changed == null, when + ": to try it changes nothing: " + changed);
            asLinked(when);
            foreach (var unit in new[] { rider, pet, stray })
            {
                var paid = unit.CombatState.Cooldown;
                table.Check(!Table.Orders(unit).Any() && paid.StandardAction == 0 && paid.MoveAction == 0 && paid.SwiftAction == 0 && paid.AttackOfOpportunity == 0 && paid.Initiative == 0, when + ": " + unit.UniqueId + " has no order and paid nothing");
            }
            table.Check((int)pairs.Get("Registry").Get("OwnerCount") == 0 && Enumerable.Range(0, (int)pairs.Get("PairCount")).All(index => pairs.Call("PairAt", index).Get("Relationship").Get("State").ToString() == "Unmounted"), when + ": nobody is in a pair");
            NobodyElse(table, rider);
            Runner.Trace(when + ": abilities " + string.Join(",", left.Select(fact => fact.Blueprint.name).ToArray()) + ", button in " + string.Join(",", Buttons(rider, button)) + ", places reserved " + reserved());
        };
        // With another master the button keeps its place, unbound. Without an animal of its own the rider gives it up.
        var keeps = how == OtherMaster ? new[] { ~Place } : new int[0];

        Pass(world, 1);
        table.Check(first != null, "the link broke in the middle of the repair");
        table.Check(given != null && given.Blueprint.name == first, "the ability is there, and only this one, when the mod says that it gave it back: " + first);
        table.Check(Own(rider).Length == 1 && Own(rider).All(fact => fact.Blueprint.name == first && ReferenceEquals(fact, given) && ReferenceEquals(fact.Blueprint, controls.Get("mountAbility")) && fact.Active), "right after the repair: only the ability given back before the link broke is there: " + string.Join(", ", Own(rider).Select(fact => fact.Blueprint.name).ToArray()));
        table.Check(Buttons(rider, button).SequenceEqual(new[] { ~Place }), "right after the repair: the button is in its place, unbound: " + string.Join(",", Buttons(rider, button)));
        table.Check(reserved() == 0, "right after the repair: no place is reserved for a pair");
        useless("right after the repair", 1);
        // To try what is left reserves one, if the link still names an animal; that is no pair, and the next update frees it.
        table.Check(reserved() == (how == OtherMaster || how == Stray ? 1 : 0), "right after the repair: a place is reserved where the link names an animal, and nowhere else: " + reserved());

        Action<string> settled = when =>
        {
            table.Check(Own(rider).Length == 0, when + ": no control is left for an animal that is not the rider's: " + string.Join(", ", Own(rider).Select(fact => fact.Blueprint.name).ToArray()));
            table.Check(Buttons(rider, button).SequenceEqual(keeps), when + ": the button " + (keeps.Length > 0 ? "keeps its place, unbound" : "is given up") + ": " + string.Join(",", Buttons(rider, button)));
            NoPair(table, pairs, rider, pet);
            useless(when, 0);
        };
        Pass(world, 1);
        settled("in the next update");
        now = () => table.Check(Own(rider).Length == 0 && Buttons(rider, button).SequenceEqual(keeps), "nothing comes back while the link is broken");

        // The player arranges the bar meanwhile: one ability moves, one goes, and in one case one takes the button's place.
        bar.Puts(41, rider.UISettings.Slots[5]);
        bar.Puts(5, new MechanicActionBarSlotEmpty { Unit = rider });
        bar.Puts(7, null);
        if (how == Taken) bar.Puts(Place, rider.UISettings.Slots[9]);
        Pass(world, 5);
        settled("after the player's changes");

        now = () => { };
        relink(petLink, masterLink);
        table.Check(rider.Descriptor.Pet == pet && pet.Descriptor.Master.Value == rider, "the link is whole again");
        Pass(world, 1);
        // The ability is there at once, and the player can see it: whoever lost the button gets it from there.
        now = () =>
        {
            table.Check(Works(rider, button), "the player finds the control, once and working: " + Facts(rider, button));
            if (keeps.Length > 0) table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is back in its place, bound to the live control: " + string.Join(",", Buttons(rider, button)));
            else if (bar.Button == Place) table.Check(Buttons(rider, button).Length == 0, "the button given up stays away: " + string.Join(",", Buttons(rider, button)));
            else table.Check(Buttons(rider, button).SequenceEqual(new[] { bar.Button }), "it stays where the player puts it now");
        };
        eachFrame();
        if (keeps.Length > 0)
        {
            var wrong = Asks(rider, controls, "as soon as the link is whole");
            table.Check(wrong == null, wrong);
        }
        Pass(world, 5);
        table.Check(Offered(rider, controls), "the player finds the control in the list, and no other one for it: " + Listed(rider, controls));
        if (keeps.Length == 0)
        {
            bar.Button = 45;
            rider.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = rider, Ability = rider.Descriptor.Abilities.GetAbility(button).Data }, bar.Button);
            Pass(world, 5);
        }
        eachFrame = () => { asLinked("while the player rides again"); bar.Check(table); NobodyElse(table, rider); now(); };
        Press(table, rider, button, true, pairs);
        OnePair(table, pairs, rider, pet);
        table.Check(Offered(rider, controls), "the player finds the control on the mount, and no other one for it: " + Listed(rider, controls));
        eachFrame = () => { };
    }

    // ---- The game's markers ------------------------------------------------------------------------------------------------

    // The markers of some units, from before the first one exists: when a unit sets out, every placement by the game, and what is to be seen after each frame.
    private sealed class Markers
    {
        // Whoever is chosen has a marker of full strength, and the mount has one with its rider.
        private sealed class Sight
        {
            public UnitEntityData Unit;
            // The order whose marker is shown, where it leads, and the order under way.
            public UnitMoveTo Order, Move;
            public Vector3 Goal;
            public ClickPointerPrefab Marker;
            public Vector3 At;
            public int Frame;
            // Its own mark and its object's: visible is a marker with both, gone one with neither.
            // Shown is one whose object nothing above it hides either.
            public bool Exists, Marked, Active, Shown, Chosen;
            public Vector3 Size;
            public bool Visible => Marked && Active && Shown;
            public float Strength;
            public Vector3 Where;
        }

        private static readonly List<Sight> placed = new List<Sight>(), setOut = new List<Sight>();
        // Every marker that a unit ever got: one that the game does not know any more may still be there.
        // Or only its object may, without the part that makes it a marker.
        private static readonly Dictionary<UnitEntityData, List<KeyValuePair<ClickPointerPrefab, GameObject>>> given = new Dictionary<UnitEntityData, List<KeyValuePair<ClickPointerPrefab, GameObject>>>();
        private static IEnumerable<KeyValuePair<ClickPointerPrefab, GameObject>> Left(UnitEntityData unit) => given.TryGetValue(unit, out var all) ? all.Where(one => one.Key != null || one.Value != null) : new KeyValuePair<ClickPointerPrefab, GameObject>[0];
        private readonly List<Sight> seen = new List<Sight>();
        private readonly UnitEntityData[] units;
        private string others;
        // The first frame in which the mod has something else written down about a unit's marker than the game's last placement of it, or anything before the first.
        private readonly Dictionary<UnitEntityData, string> miswritten = new Dictionary<UnitEntityData, string>();
        private static ClickPointerManager Game => ClickPointerManager.Instance;

        public Markers(params UnitEntityData[] units)
        {
            this.units = units;
            foreach (var unit in units) Game.UnitMarks.Remove(unit);
            Game.PointerPrefab = UnityStandIn.AddAsleep<ClickPointerPrefab>(new GameObject("a marker"));
            Hook(typeof(ClickPointerManager).GetMethod("AddPointer"), null, nameof(WasPlaced));
            Hook(Method(typeof(Kingmaker.View.UnitEntityView), "OnMovementStarted"), nameof(SetsOut));
        }

        // The order whose marker the game shows for the unit: the move under way, or the first one that waits.
        private static UnitMoveTo Current(UnitEntityData unit) => unit.Commands.Move ?? unit.Commands.Queue.OfType<UnitMoveTo>().FirstOrDefault();

        private static Sight Now(UnitEntityData unit)
        {
            Game.UnitMarks.TryGetValue(unit, out var marker);
            var order = Current(unit);
            var there = Left(unit).ToList();
            if (marker != null) there.Add(new KeyValuePair<ClickPointerPrefab, GameObject>(marker, marker.gameObject));
            return new Sight { Unit = unit, Order = order, Move = unit.Commands.Move, Goal = order == null ? Vector3.zero : order.Target, Marker = marker, Exists = there.Count > 0, At = marker == null ? Vector3.zero : marker.transform.position, Frame = UnityStandIn.Frame, Marked = there.Any(one => one.Key != null && one.Key.IsVisible), Active = there.Any(one => one.Value != null && one.Value.activeSelf), Shown = marker != null && marker.isActiveAndEnabled, Size = marker == null ? Vector3.zero : marker.transform.lossyScale,
                Chosen = Kingmaker.Game.Instance.UI.SelectionManager.SelectedUnits.Any(chosen => chosen == unit || chosen.UniqueId == "Rider" && unit.UniqueId == "Mount"), Strength = marker == null ? 0 : (float)marker.Get("m_CurrentTransparency"), Where = unit.Position };
        }

        // The game has put the marker there; if something kept it from doing so, there is none at this place.
        public static void Place(UnitEntityData unit, Vector3 at)
        {
            if (Game.UnitMarks.TryGetValue(unit, out var marker) && marker != null)
            {
                if (!given.ContainsKey(unit)) given[unit] = new List<KeyValuePair<ClickPointerPrefab, GameObject>>();
                if (!given[unit].Any(one => ReferenceEquals(one.Key, marker))) given[unit].Add(new KeyValuePair<ClickPointerPrefab, GameObject>(marker, marker.gameObject));
            }
            var now = Now(unit);
            if (marker != null && now.At == at) placed.Add(now);
        }

        // A way is found and the unit sets out on it. If its order asks for a marker, that is due now, whether it is placed or not.
        public static void SetOut(UnitEntityData unit) { if (Current(unit)?.ShowTargetMarker == true) setOut.Add(Now(unit)); }
        public bool IsOnItsWay(UnitEntityData unit, UnitMoveTo order) => setOut.Any(start => start.Unit == unit && start.Order == order);

        public int? LastFrame(UnitEntityData unit) => placed.LastOrDefault(place => place.Unit == unit)?.Frame;
        // Where the unit's marker was put last, and when.
        public Vector3 LastPlace(UnitEntityData unit, out int frame) { var last = placed.Last(place => place.Unit == unit); frame = last.Frame; return last.At; }

        // The game's own look at its markers, each frame, and then the player's.
        public void Look()
        {
            UnityStandIn.Message(Game, "Update");
            foreach (var unit in units)
            {
                seen.Add(Now(unit));
                var last = placed.LastOrDefault(place => place.Unit == unit);
                string due = last == null ? "none" : Which(last.Order) + " in frame " + last.Frame, written = Placement(unit);
                if (written != due && !miswritten.ContainsKey(unit)) miswritten.Add(unit, unit.UniqueId + "'s marker is written down as " + written + ", and not as " + due + ", in frame " + UnityStandIn.Frame);
            }
            others = others ?? Game.UnitMarks.Where(mark => mark.Value != null).Select(mark => mark.Key).Concat(given.Keys.Where(unit => Left(unit).Any())).Where(unit => !units.Contains(unit)).Select(unit => unit.UniqueId).FirstOrDefault();
        }

        private static string Told(Sight[] sights, UnitMoveTo[] orders) => string.Join("; ", sights.Select(sight => "frame " + sight.Frame + " at " + sight.At + (orders.Contains(sight.Order) ? "" : " for another")).ToArray());

        // The one marker of these orders, which follow one another: put at the destination of its own order in the very frame in which the unit sets out for it (again
        // each time the game plans the way anew), and from then on seen there in every frame in which one of them is the unit's order, and in no other.
        // An order that only waits shows the place of the one before.
        public void Belongs(Table table, UnitEntityData unit, params UnitMoveTo[] orders)
        {
            SeenWithItsOrders(table, unit, orders);
            Written(table, unit);
        }
        private void Written(Table table, UnitEntityData unit) => table.Check(!miswritten.ContainsKey(unit), miswritten.TryGetValue(unit, out var how) ? how : null);
        private void SeenWithItsOrders(Table table, UnitEntityData unit, UnitMoveTo[] orders)
        {
            var whose = unit.UniqueId + "'s marker ";
            Sight[] mine = placed.Where(place => place.Unit == unit).ToArray(), due = setOut.Where(start => start.Unit == unit).ToArray(), all = seen.Where(sight => sight.Unit == unit).ToArray();
            table.Check(mine.Length > 0 && mine.All(place => orders.Contains(place.Order) && ReferenceEquals(place.Marker, mine[0].Marker) && (place.At - place.Goal).magnitude < 0.01f), whose + "is placed for its own order alone: " + Told(mine, orders));
            table.Check(mine.Select(place => place.Frame + " " + Array.IndexOf(orders, place.Order)).SequenceEqual(due.Select(start => start.Frame + " " + Array.IndexOf(orders, start.Order))), whose + "is placed as soon as its order sets out: " + Told(mine, orders) + ", and not " + Told(due, orders));
            // Whoever walks has set out, whatever the game said about it: each step with its own order under way, as it was in that frame.
            var steps = Enumerable.Range(1, all.Length - 1).Where(at => (all[at].Where - all[at - 1].Where).magnitude > 0.001f && all[at].Move != null && all[at].Move == all[at - 1].Move && orders.Contains(all[at].Move)).Select(at => all[at]).ToArray();
            table.Check(steps.Length > 5, whose + "unit walks: " + steps.Length + " steps");
            // An order to the point that the unit is on its way to already goes on with that way.
            foreach (var step in steps) table.Check(due.Any(start => start.Order == step.Move && start.Frame <= step.Frame) || due.LastOrDefault(start => start.Frame <= step.Frame)?.Goal == (Vector3?)step.Move.Target, whose + "is due before its order's first step, in frame " + step.Frame);
            foreach (var sight in all)
            {
                var last = due.LastOrDefault(start => start.Frame <= sight.Frame);
                var visible = last != null && orders.Contains(sight.Order);
                table.Check(sight.Marked == visible && sight.Active == visible && (!visible || sight.Shown && sight.Size == mine[0].Size && ReferenceEquals(sight.Marker, mine[0].Marker) && (sight.At - last.Goal).magnitude < 0.01f && sight.Strength == (sight.Chosen ? 1f : 0.5f)),
                    whose + "is seen at its place exactly while its order lasts, not in frame " + sight.Frame + ": " + sight.Marked + "/" + sight.Active + "/" + sight.Shown + " at " + sight.At + " with " + sight.Strength);
            }
            // The marker of this world has the size 1.
            table.Check(mine.All(place => (place.Size - Vector3.one).magnitude < 0.001f), whose + "is placed in its own size: " + mine[0].Size);
            var shown = all.Where(sight => sight.Visible).ToArray();
            table.Check(shown.Length > 5, whose + "is seen at all");
            table.Check(others == null, "nobody else has a marker: " + others);
            Runner.Trace(whose + "was placed in frame " + string.Join(", ", mine.Select(place => place.Frame.ToString()).ToArray()) + " and seen in " + shown.First().Frame + " to " + shown.Last().Frame + " of " + all.First().Frame + " to " + all.Last().Frame);
        }

        public void Never(Table table, UnitEntityData unit)
        {
            table.Check(!placed.Any(place => place.Unit == unit) && !seen.Any(sight => sight.Unit == unit && (sight.Visible || sight.Exists)), unit.UniqueId + "'s marker is never placed nor seen");
            table.Check(others == null, "nobody else has a marker: " + others);
            Written(table, unit);
        }
    }

    private static void WasPlaced(Vector3 clickEventWorldPosition, UnitEntityData unit) => Markers.Place(unit, clickEventWorldPosition);
    private static void SetsOut(Kingmaker.View.UnitEntityView __instance, bool preview) { if (!preview && __instance.EntityData.IsDirectlyControllable) Markers.SetOut(__instance.EntityData); }
    private static Func<UnitEntityData, UnitCommand> Owed(object root) => unit => (UnitCommand)Method(ModType(root, "MountedDestinationMarkers"), "QualifyingCommand").Invoke(null, new object[] { unit });
    // The frame in which the unit's marker was put down for this very order, if the mod has it so.
    private static Func<UnitEntityData, UnitCommand, int?> PlacedAt(object root) => (unit, command) =>
    {
        var asked = new object[] { unit, command, 0 };
        return (bool)Method(ModType(root, "MountedDestinationMarkers"), "PlacedFor").Invoke(null, asked) ? (int?)asked[2] : null;
    };
    private static Func<UnitEntityData, UnitCommand, bool> PlacedFor(object root) => (unit, command) => (bool)Method(ModType(root, "MountedDestinationMarkers"), "PlacedFor").Invoke(null, new object[] { unit, command, 0 });

    // Faults in what the game shows, after its own look: of whose marker, and when.
    private static UnitEntityData spoiled;
    private static Func<bool> spoils;
    private static bool spoiledTo;
    private static void Spoils()
    {
        if (spoils != null && ClickPointerManager.Instance.UnitMarks.TryGetValue(spoiled, out var marker) && spoils()) marker.SetVisible(spoiledTo);
    }
    private static void Spoil(UnitEntityData unit, bool visible, Func<bool> when)
    {
        spoiled = unit; spoiledTo = visible; spoils = when;
        Hook(Method(typeof(ClickPointerManager), "Update", 0), null, nameof(Spoils));
    }

    // The marker of one unit is put there a few frames after the unit has set out.
    private static UnitEntityData lateFor;
    private static Vector3 lateAt;
    private static int lateIn = -1;
    private static bool NotYet(Vector3 clickEventWorldPosition, UnitEntityData unit)
    {
        if (unit != lateFor) return true;
        lateFor = null; lateAt = clickEventWorldPosition; lateIn = 5; spoiled = unit;
        return false;
    }
    private static void NowItComes(ClickPointerManager __instance) { if (lateIn >= 0 && --lateIn < 0) __instance.AddPointer(lateAt, spoiled); }
    private static void ComesLate(UnitEntityData unit)
    {
        lateFor = unit;
        Hook(typeof(ClickPointerManager).GetMethod("AddPointer"), nameof(NotYet));
        Hook(Method(typeof(ClickPointerManager), "Update", 0), nameof(NowItComes));
    }

    // ---- KI12B3: markers in a fight ----------------------------------------------------------------------------------------

    private const string InTurns = "in turns", RealTime = "in real time", Stopped = "in real time, stopped";

    [Scenario("In a fight the pair has one marker, for its own order and as long as that lasts; the others keep theirs", InTurns, RealTime, Stopped)]
    private static void MarkersInAFight(string how) => PlayMarkersInAFight(how);

    private const string Flickers = "another one's marker is gone for a frame", Both = "the rider gets a marker, too", Stays = "the marker stays when the order is over", Lags = "the marker comes late";

    [Scenario("A fault in the markers of a fight is noticed", Flickers + In + InTurns, Flickers + In + RealTime, Flickers + In + Stopped, Both + In + InTurns, Both + In + RealTime, Stays + In + InTurns, Stays + In + RealTime, Stays + In + Stopped, Lags + In + InTurns, Lags + In + RealTime)]
    private static void MarkersInAFightFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), how = item.Substring(item.IndexOf(In) + In.Length);
        Judge(fault, fault == Flickers ? "Friend's marker is seen at its place exactly while" : fault == Both ? "Rider's marker is never placed nor seen" : fault == Lags ? "Mount's marker is placed as soon as its order sets out" : "Mount's marker is seen at its place exactly while", () => PlayMarkersInAFight(how, (table, friend) =>
        {
            var frames = 0;
            if (fault == Flickers) Spoil(friend, false, () => table.Mount.Commands.Move != null && ++frames == 4);
            else if (fault == Stays) Spoil(table.Mount, true, () => true);
            else if (fault == Lags) ComesLate(table.Mount);
            else Hook(typeof(ClickPointerManager).GetMethod("AddPointer"), null, nameof(AlsoForTheRider));
        }));
    }

    private static void AlsoForTheRider(ClickPointerManager __instance, Vector3 clickEventWorldPosition, UnitEntityData unit)
    {
        if (unit.UniqueId == "Mount") __instance.AddPointer(clickEventWorldPosition, Game.Instance.State.Units.First(other => other.UniqueId == "Rider"));
    }

    private static void PlayMarkersInAFight(string how, Action<Table, UnitEntityData> spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var friend = table.Companion("Friend", 0, 6);
        var enemy = table.World.Enemy("Enemy", 60, 60);
        var markers = new Markers(table.Rider, table.Mount, friend, enemy);
        var fights = false;
        spoil?.Invoke(table, friend);
        var onlyLooks = OnlyLooks(table, root);
        UnitMoveTo before = null, theirs = null, order = null;
        table.Watch = () =>
        {
            markers.Look();
            onlyLooks();
            table.Check(Owed(root)(table.Rider) == null, "no marker is owed to the rider");
            if (order != null) table.Check(order.IsFinished ? Owed(root)(table.Mount) == null : Owed(root)(table.Mount) == order && PlacedAt(root)(table.Mount, order) is int put && put == markers.LastFrame(table.Mount), "the mod knows whose markers these are");
            if (theirs != null) table.Check(Owed(root)(friend) == theirs && PlacedAt(root)(friend, before) is int at && at == markers.LastFrame(friend), "the mod knows the friend's marker");
            table.Check(!fights || Game.Instance.Player.IsInCombat && TurnBased.Controllers.CombatController.IsInTurnBasedCombat() == (how == InTurns), "the fight goes on");
        };
        // The friend is on a way of their own that outlasts the pair's.
        table.Select(friend);
        table.Walk(0, 40);
        table.Seconds(0.5);
        before = friend.Commands.Move;
        table.Check(before != null, "the friend walks");
        if (how == InTurns)
        {
            // A fight in turns ends that walk. The same order once more waits for the friend's turn, and the game shows its marker meanwhile.
            table.Fight(table.Rider, table.Mount, friend, enemy);
            table.Check(before.IsFinished, "the friend's walk ends with the beginning of the turns");
            var again = new UnitMoveTo(new Vector3(0, 0, 40), 0.3f) { CreatedByPlayer = true };
            table.Gives(friend, again);
            theirs = again;
        }
        else
        {
            table.World.FightInRealTime(table.Rider, table.Mount, friend, enemy);
            theirs = before;
        }
        fights = true;
        table.Select(table.Rider);
        table.Frames(1);
        if (how == InTurns) table.ClickGround(7, 0); else table.Walk(7, 0);
        table.Until(() => table.Mount.Commands.Move != null && table.Mount.Position.x > 3, 5, "the mount walks");
        order = table.Mount.Commands.Move;
        if (how == Stopped) table.Stop(); else table.Until(() => order.IsFinished, 8, "the mount's order ends");
        table.Seconds(1);
        // Stopped is not the same as there.
        table.Check(order.IsFinished && (order.Result == UnitCommand.ResultType.Success) == (how != Stopped) && (table.DistanceTo(7, 0) < 0.6f) == (how != Stopped), "the order ends " + (how == Stopped ? "on its way" : "at its destination") + ": " + order.Result);
        table.Check(friend.Commands.Move == theirs && Owed(root)(table.Mount) == null, "the friend's order still lasts, the pair's does not");
        markers.Belongs(table, friend, before, theirs);
        markers.Belongs(table, table.Mount, order);
        markers.Never(table, table.Rider);
        markers.Never(table, enemy);
        table.Check(!ErrorLog.Lines.Any(line => line.Contains(Told)), "the mod has nothing to tell about the markers: " + ErrorLog.Lines.FirstOrDefault(line => line.Contains(Told)));
    }

    // ---- KI12B3: the observer in a fight -----------------------------------------------------------------------------------

    private const string Told = "Mounted marker observation";
    private const string Rests = "the observer rests in a fight", Repeats = "each look tells it again", Charges = "to tell it costs the rider an action", Elsewhere = "the destination is told for the place", LimitsMount = "to tell it changes the mount's speed limit", LimitsRider = "to tell it changes the speed limit of the rider's own agent", MovesTheEnd = "to tell it changes the end of the mount's way";

    [Scenario("In a fight the observer tells of a marker nobody ordered: once, of the right order, and no longer when that is over", RealTime, InTurns)]
    private static void ObserverTells(string how) => PlayObserverTells(how);

    [Scenario("A fault in the observer of a fight is noticed", Rests + In + RealTime, Rests + In + InTurns, Repeats + In + RealTime, Repeats + In + InTurns, Charges + In + RealTime, Charges + In + InTurns, Elsewhere + In + InTurns, LimitsMount + In + RealTime, LimitsRider + In + RealTime, MovesTheEnd + In + RealTime)]
    private static void ObserverTellsFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), how = item.Substring(item.IndexOf(In) + In.Length);
        Judge(fault, fault == Rests ? "the observer tells of it: 0" : fault == Repeats ? "and does not repeat it" : fault == Charges || fault == LimitsMount || fault == LimitsRider || fault == MovesTheEnd ? "the observer only looks" : "the marker is where it was put last, and not", () => PlayObserverTells(how, (observer, rider) =>
        {
            if (fault == Charges) { payer = rider; Hook(Method(observer.GetType(), "ObserveMarkers"), null, nameof(PaysForIt)); }
            else if (fault == LimitsMount || fault == LimitsRider || fault == MovesTheEnd) Hook(Method(observer.GetType(), "ObserveMarkers"), null, fault == LimitsMount ? nameof(LimitsTheMount) : fault == LimitsRider ? nameof(LimitsTheRider) : nameof(ChangesTheEnd));
            else if (fault == Elsewhere) Hook(Method(observer.GetType(), "Describe"), null, nameof(TellsTheDestination));
            else Hook(Method(observer.GetType(), "Observe", 0), fault == Rests ? nameof(NotInAFight) : nameof(ForgetsWhatItTold));
        }));
    }

    private static bool NotInAFight() => !Game.Instance.Player.IsInCombat;
    private static void ForgetsWhatItTold(object __instance) => ((System.Collections.IDictionary)__instance.Get("markerReported")).Clear();

    private static UnitEntityData payer;
    private static long paidFor;
    private static void PaysForIt(object __instance)
    {
        var told = (long)__instance.Get("MarkerAnomalyReportCount");
        if (told > paidFor) payer.CombatState.Cooldown.SwiftAction += 6;
        paidFor = told;
    }
    private static void LimitsTheMount(object __instance)
    {
        if ((long)__instance.Get("MarkerAnomalyReportCount") > 0) Game.Instance.State.Units.First(unit => unit.UniqueId == "Mount").View.AgentASP.MaxSpeedOverride = 2;
    }
    // To stop this agent instead changed nothing that is compared.
    private static void LimitsTheRider(object __instance)
    {
        if ((long)__instance.Get("MarkerAnomalyReportCount") > 0) Game.Instance.State.Units.First(unit => unit.UniqueId == "Rider").View.MovementAgent.MaxSpeedOverride = 2;
    }
    private static void ChangesTheEnd(object __instance)
    {
        var way = Game.Instance.State.Units.First(unit => unit.UniqueId == "Mount").View.AgentASP.Path;
        if ((long)__instance.Get("MarkerAnomalyReportCount") > 0 && way != null) way.vectorPath[way.vectorPath.Count - 1] += new Vector3(0, 0, 0.5f);
    }
    private static void TellsTheDestination(ref string __result) => __result = System.Text.RegularExpressions.Regex.Replace(__result, @";at=\([^)]*\)(.*;target=)(\([^)]*\))", ";at=$2$1$2");

    private static void PlayObserverTells(string how, Action<object, UnitEntityData> spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var observer = root.Get("explorationObserver");
        var placedAt = PlacedAt(root);
        var enemy = table.World.Enemy("Enemy", 60, 60);
        var markers = new Markers(table.Rider, table.Mount, enemy);
        var fights = false;
        var onlyLooks = OnlyLooks(table, root);
        var orders = new List<UnitMoveTo>();
        table.Watch = () => { markers.Look(); onlyLooks(); table.Check(!fights || Game.Instance.Player.IsInCombat, "the fight goes on"); };
        if (how == InTurns) table.Fight(table.Rider, table.Mount, enemy); else table.World.FightInRealTime(table.Rider, table.Mount, enemy);
        fights = true;
        if (how == InTurns)
        {
            // In the rider's turn such a move only waits: it shows the marker of the pair's last walk.
            table.ClickGround(3, 0);
            table.Until(() => table.Mount.Commands.Move != null, 1, "the pair is told to walk");
            orders.Add(table.Mount.Commands.Move);
            table.Until(() => table.Came(table.Mount) > 1 && table.Idle, 5, "the pair walks first");
        }
        spoil?.Invoke(observer, table.Rider);
        System.Collections.IDictionary seen = (System.Collections.IDictionary)observer.Get("markerSeen"), reported = (System.Collections.IDictionary)observer.Get("markerReported");
        Func<string[]> told = () => ErrorLog.Lines.Where(line => line.Contains(Told)).ToArray();
        table.Seconds(1);
        table.Check(told().Length == 0, "there is nothing to tell yet");
        // The second order takes the place of the first at once, without a look at which there was nothing to tell, and leads to the same point: it is another one
        // all the same. The third comes after such a look.
        for (var time = 1; time <= 3; time++)
        {
            // A move that no player ordered and that asks for a marker all the same: what the mod itself never gives its mount.
            var goal = new Vector3(30, 0, time < 3 ? 10 : 20);
            table.Send(table.Mount, goal.x, goal.z);
            var order = table.Mount.Commands.Move;
            orders.Add(order);
            table.Check(order != null && order.Target == goal && orders.IndexOf(order) == orders.Count - 1, "the mount is told to go there, by an order of its own");
            table.Seconds(0.5);
            table.Check(!order.IsFinished && Table.Orders(table.Mount).Contains(order), "the mount has the order");
            table.Check(told().Length >= time, "the observer tells of it: " + (told().Length - time + 1) + " new line(s)");
            var line = told()[time - 1];
            // In turns the order only waits, and its marker is the one the pair's walk left. And who is on the way to that very point already goes on with the
            // marker they have: the game looks for no new way.
            var own = how == RealTime && time != 2;
            var place = markers.LastPlace(table.Mount, out var put);
            table.Check(place == (how == RealTime ? order.Target : orders[0].Target) && markers.IsOnItsWay(table.Mount, order) == own, "the order " + (own ? "has its own marker" : how == RealTime ? "goes on with the marker of the one before it" : "waits with the marker of the walk before it") + ": " + place);
            Func<Vector3, string> written = at => "(" + string.Join(",", new[] { at.x, at.y, at.z }.Select(number => number.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)).ToArray()) + ")";
            Func<string, string> part = whose => line.Substring(line.IndexOf("; " + whose + "={") + whose.Length + 4).Split('}')[0];
            table.Check(part("mount").Contains(";at=" + written(place) + ";") && part("mount").Contains(";placementFrame=" + put + ";"), "the marker is where it was put last, and not: " + line);
            var generation = root.Get("world").Call("ForActor", table.Rider).Get("Relationship").Get("MountedPairGeneration");
            table.Check(part("rider") == "entry=False;destroyed=False;visible=False;at=none;command=none;placedForCommand=False;placementFrame=-1;seenSeconds=0.00;class=NoPointer" &&
                part("mount") == "entry=True;destroyed=False;visible=True;at=" + written(place) + ";command=UnitMoveTo#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(order).ToString("x") + ";executor=Mount;target=" + written(order.Target) +
                ";finished=False;createdByPlayer=False;marker=True;queued=False;cutscene=False;ai=False;placedForCommand=" + own + ";placementFrame=" + put + ";seenSeconds=0.00;class=InternalMoveRequestsMarker" &&
                line == (Told + ": InternalMoveRequestsMarker; disposition=unresolved: a move no player ordered asks for a marker; riderId=Rider; mountId=Mount; generation=" + generation + "; rider={" + part("rider") + "}; mount={" + part("mount") + "}; area=" +
                    Game.Instance.CurrentlyLoadedArea.name + "; mode=Default; combat=True; selected=rider/1; mountMoving=" + (how == RealTime) + "."), "of this very order, with all that belongs to it: " + line);
            // Whose marker it is stays written down as it was: to look at it makes it nobody else's.
            var meant = how != RealTime ? orders[0] : own ? order : orders[orders.Count - 2];
            Action<string> stands = when => table.Check(placedAt(table.Mount, meant) == put && (own || placedAt(table.Mount, order) == null), when + " the marker stands for the order it was put down for, in frame " + put + ": " + placedAt(table.Mount, meant) + ", " + placedAt(table.Mount, order));
            stands("when it is told");
            var looked = (float)observer.Get("nextSample");
            table.Seconds(2);
            table.Check((float)observer.Get("nextSample") > looked + 1 && !order.IsFinished && seen.Contains(order) && seen.Count == 1, "it still looks, and the order still lasts");
            table.Check(told().Length == time, "and does not repeat it: " + told().Length + " lines");
            table.Check(reported.Count == 1, "because it remembers the line");
            stands("as long as the order lasts");
            table.Check(time != 2 || orders[orders.Count - 2].IsFinished, "the second order has taken the place of the first");
            if (time == 1) continue;
            table.Mount.Commands.InterruptAll(command => command == order);
            table.Seconds(0.5);
            table.Check(seen.Count == 0 && reported.Count == 0 && told().Length == time, "when the order is over nothing of it is kept, and nothing is told");
        }
        markers.Belongs(table, table.Mount, orders.ToArray());
        markers.Never(table, table.Rider);
        markers.Never(table, enemy);
    }

    // The same fight, written down frame by frame, with the observer as it is, switched off, and spoiled.
    private const string With = "with the observer", Without = "without the observer", Meddling = "with an observer that makes the mount pay", Striking = "with an observer that strikes", Tiring = "with an observer that tires the rider for a reaction";

    [Scenario("One written fight", With, Without, Meddling, Striking, Tiring)]
    private static void Written(string observer) => PlayWritten(observer, observer == With || observer == Without);

    [Scenario("A wrong payment or blow is noticed in one fight alone, without another to compare it with", Meddling, Striking, Tiring)]
    private static void WrittenFault(string observer) => Judge(observer, observer == Meddling ? "the mount pays for its way and nothing else" : observer == Striking ? "the rider strikes once and nobody else does" : "nobody owes a reaction, a swift action or a wait", () => PlayWritten(observer, true));

    private static void PlayWritten(string observer, bool judged)
    {
        // Before the mod loads: what it hooks is compiled then.
        Restart.Install();
        var table = new Table();
        var root = Root(table.World);
        var enemy = table.World.Enemy("Enemy", 12, 0);
        Restart.Rolls rolls;
        Restart.Meet(table, enemy, out rolls);
        writtenTable = table;
        struck = () => rolls.All.Count > 0;
        victim = enemy;
        Action onlyLooks = () => { };
        if (observer == With) onlyLooks = OnlyLooks(table, root);
        else Hook(Method(ModType(root, "MountedExplorationObserver"), "Update", 0), observer == Without ? nameof(Skipped) : observer == Meddling ? nameof(Meddles) : observer == Striking ? nameof(Strikes) : nameof(Tires));
        var seen = (System.Collections.IDictionary)root.Get("explorationObserver").Get("markerSeen");
        // An order is named by its place in the order of their appearance: that is the same in two processes.
        var orders = new List<UnitCommand>();
        Func<UnitCommand, string> named = order =>
        {
            if (!orders.Any(known => ReferenceEquals(known, order))) orders.Add(order);
            return "#" + orders.FindIndex(known => ReferenceEquals(known, order)) + "-" + order.GetType().Name;
        };
        table.Watch = () =>
        {
            UnityStandIn.Message(ClickPointerManager.Instance, "Update");
            onlyLooks();
            Runner.Trace("ORDER|frame=" + UnityStandIn.Frame + "|" + string.Join("|", Everything(named)) + "|blows=" + string.Join(",", rolls.All.ToArray()));
            sampled |= table.Mount.Commands.Move is UnitMoveTo walking && seen.Contains(walking);
        };
        table.Fight(table.Rider, table.Mount, enemy);
        var all = new[] { table.Rider, table.Mount, enemy };
        Func<string> owed = () => string.Join(", ", all.Select(unit => unit.UniqueId + " " + unit.CombatState.Cooldown.Initiative + "/" + unit.CombatState.Cooldown.SwiftAction + "/" + unit.CombatState.Cooldown.AttackOfOpportunity + "/" + unit.CombatState.AttackOfOpportunityCount).ToArray());
        var start = owed();
        table.Check(!judged || all.All(unit => unit.CombatState.Cooldown.SwiftAction == 0 && unit.CombatState.Cooldown.AttackOfOpportunity == 0 && unit.CombatState.AttackOfOpportunityCount == 1), "at the beginning: nobody owes a reaction, a swift action or a wait: " + start);
        Action<string, int> paid = (when, blows) =>
        {
            if (!judged) return;
            float way = Table.Walked(table.Mount), owes = table.CostOf(table.Came(table.Mount));
            table.Check(Math.Abs(way - owes) < 0.03f && Table.Standard(table.Mount) == 0, when + ": the mount pays for its way and nothing else: " + way + " for " + owes);
            table.Check(rolls.All.SequenceEqual(Enumerable.Repeat("Rider>Enemy", blows)), when + ": the rider strikes once and nobody else does: " + string.Join(", ", rolls.All.ToArray()));
            table.Check(Table.Standard(table.Rider) == blows * 6 && Table.Walked(table.Rider) == 0, when + ": the rider pays for the blow: " + Table.Standard(table.Rider) + " and " + Table.Walked(table.Rider));
            table.Check(Table.Standard(enemy) == 0 && Table.Walked(enemy) == 0, when + ": the enemy pays nothing");
            table.Check(owed() == start, when + ": nobody owes a reaction, a swift action or a wait: " + owed() + ", and not " + start);
        };
        var taken = table.ClickGround(4, 2);
        table.Frames(5);
        var walk = table.Mount.Commands.Move;
        table.Check(taken() && walk != null, "the walk is ordered");
        table.Until(() => walk.IsFinished && table.Idle, 5, "the walk ends");
        table.Check(walk.Result == UnitCommand.ResultType.Success && table.DistanceTo(4, 2) < 0.6f, "the walk leads there: " + walk.Result);
        table.Check(observer == With == sampled, "the observer saw the walk, or did not look");
        paid("after the walk", 0);
        table.Attack(enemy);
        table.Until(() => rolls.All.Count > 0, 5, "the rider strikes");
        table.Seconds(3);
        paid("after the blow", 1);
    }

    private static Table writtenTable;
    private static Func<bool> struck;
    private static UnitEntityData victim;
    private static bool sampled, twice;
    private static bool Tires() { writtenTable.Rider.CombatState.Cooldown.AttackOfOpportunity = 5.4f; return false; }
    private static bool Meddles() { writtenTable.Mount.CombatState.Cooldown.MoveAction += 0.002f; return false; }
    private static bool Strikes()
    {
        if (!struck() || twice) return false;
        twice = true;
        Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(writtenTable.Rider, victim, writtenTable.Rider.Body.PrimaryHand.Weapon, 0));
        return false;
    }

    [Scenario("The observer changes neither the order of a fight nor what it costs", AsItIs, Meddling, Striking, Tiring, Plays = 2)]
    private static void ObserverChangesNothing(string fault) => Judge(fault, "both fights are the same", () =>
    {
        Func<string, string[]> fight = observer => Runner.Child("Overhead.Written:" + observer).Split('\n').Where(line => line.Contains("ORDER|")).Select(line => line.Trim()).ToArray();
        string[] with = fight(With), other = fight(fault == AsItIs ? Without : fault);
        if (with.Length < 100) throw new CheckFailed("too little was written: " + with.Length + " frames");
        var at = Enumerable.Range(0, Math.Min(with.Length, other.Length)).Where(frame => with[frame] != other[frame]).Select(frame => (int?)frame).FirstOrDefault();
        if (at != null || with.Length != other.Length) throw new CheckFailed("both fights are the same, frame " + at + ":\n    " + (at == null ? with.Length + " and " + other.Length + " frames" : Difference(with[at.Value].Split('|'), other[at.Value].Split('|'))));
        Runner.Trace("the same in " + with.Length + " frames");
    });

    // ---- KI12B4: a marked move waits behind an unmarked one ----------------------------------------------------------------

    private const string Turn = "it gets its turn", Waiting = "it is taken back while it waits", OnItsWay = "it is taken back on its way";

    [Scenario("A marked move waits behind an unmarked one: its marker comes with it, belongs to it and goes once", Turn, Waiting, OnItsWay)]
    private static void MarkerWaits(string what) => PlayMarkerWaits(what);

    private const string Early = "the waiting move gets its marker at once", Mistaken = "the waiting move is taken for the one under way", Unwritten = "a placement is not written down", Deaf = "the taking back is not heard";

    [Scenario("A fault in the marker of a waiting move is noticed", Early + In + Turn, Early + In + Waiting, Early + In + OnItsWay, Mistaken + In + Turn, Unwritten + In + Turn, Deaf + In + Waiting, Stays + In + Turn, Stays + In + OnItsWay, Lags + In + Turn)]
    private static void MarkerWaitsFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), what = item.Substring(item.IndexOf(In) + In.Length);
        var noticed = fault == Mistaken ? "no marker is owed while the unmarked move is under way" : fault == Unwritten ? "the mod knows the marker for this very move" : fault == Deaf ? "the move taken back is gone" :
            fault == Lags ? "Mount's marker is placed as soon as its order sets out" : fault == Stays ? "Mount's marker is seen at its place exactly while" : what == Waiting ? "Mount's marker is never placed nor seen" : "Mount's marker is placed for its own order alone";
        Judge(fault, noticed, () => PlayMarkerWaits(what, (root, mount) =>
        {
            var markers = ModType(root, "MountedDestinationMarkers");
            if (fault == Early) Hook(Method(typeof(UnitCommands), "AddToQueueInternal"), null, nameof(MarkedAtOnce));
            else if (fault == Mistaken) Hook(Method(markers, "QualifyingCommand"), nameof(TheWaitingOne));
            else if (fault == Unwritten) Hook(Method(markers, "RecordPlacement"), nameof(Skipped));
            else if (fault == Lags) ComesLate(mount);
            else if (fault == Deaf) Hook(typeof(UnitCommands).GetMethod("InterruptAll", new[] { typeof(Func<UnitCommand, bool>) }), nameof(Skipped));
            else Spoil(mount, true, () => true);
        }));
    }

    private static void MarkedAtOnce(UnitCommand cmd) { if (cmd is UnitMoveTo move) ClickPointerManager.Instance.AddPointer(move.Target, cmd.Executor); }
    private static bool TheWaitingOne(UnitEntityData unit, ref UnitCommand __result)
    {
        __result = unit?.Commands.Queue.OfType<UnitMoveTo>().FirstOrDefault(move => move.ShowTargetMarker) ?? (unit?.Commands.Move is UnitMoveTo now && now.ShowTargetMarker && !now.IsFinished ? now : null);
        return false;
    }

    private static void PlayMarkerWaits(string what, Action<object, UnitEntityData> spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var seen = (System.Collections.IDictionary)root.Get("explorationObserver").Get("markerSeen");
        var owed = Owed(root);
        var placedFor = PlacedFor(root);
        // The player's order stays the player's, waiting and under way. Looked at in every frame, and judged at the end.
        string disowned = null;
        var mount = table.Mount;
        var markers = new Markers(table.Rider, mount);
        spoil?.Invoke(root, mount);
        var onlyLooks = OnlyLooks(table, root);

        UnitMoveTo unmarked = new UnitMoveTo(new Vector3(8, 0, 0), 0.3f) { ShowTargetMarker = false }, marked = new UnitMoveTo(new Vector3(8, 0, 8), 0.3f) { CreatedByPlayer = true };
        table.Watch = () =>
        {
            markers.Look();
            onlyLooks();
            table.Check(owed(table.Rider) == null, "no marker is owed to the rider");
            if (!markers.IsOnItsWay(mount, marked)) table.Check((mount.Commands.Move == marked || owed(mount) == null) && !placedFor(mount, marked) && (mount.Commands.Move == marked || !seen.Contains(marked)), "no marker is owed while the unmarked move is under way");
            else if (!marked.IsFinished) table.Check(owed(mount) == marked && placedFor(mount, marked) && !placedFor(mount, unmarked) && !seen.Contains(unmarked), "the mod knows the marker for this very move");
            else table.Check(owed(mount) == null, "no marker is owed when the move is over");
            disowned = disowned ?? (marked.CreatedByPlayer ? ErrorLog.Lines.FirstOrDefault(line => line.Contains(Told)) : "the move is not the player's any more");
            table.Check(what != Waiting || mount.Commands.Move != marked, "the move taken back never begins");
        };
        mount.Commands.Run(unmarked);
        table.Until(() => mount.Position.x > 1.5f, 3, "the unmarked move is under way");
        // The game's own way into the queue, and out of it below: both pass the mod's hooks.
        mount.Commands.AddToQueue(marked);
        table.Seconds(0.3);
        table.Check(mount.Commands.Move == unmarked && !unmarked.IsFinished && mount.Commands.Queue.Count == 1 && mount.Commands.Queue.Single() == marked && marked.Executor == mount && !marked.IsStarted, "the unmarked move goes on and the marked one waits");
        Action takeBack = () => mount.Commands.InterruptAll(command => command == marked);
        if (what == Waiting)
        {
            takeBack();
            table.Frames(1);
            table.Check(marked.IsFinished && marked.Result == UnitCommand.ResultType.Interrupt && mount.Commands.Queue.Count == 0 && mount.Commands.Move == unmarked && !unmarked.IsFinished, "the move taken back is gone, and the first one goes on");
            table.Until(() => unmarked.IsFinished, 10, "the unmarked move ends");
            table.Seconds(1);
            table.Check(unmarked.Result == UnitCommand.ResultType.Success && table.DistanceTo(8, 0) < 0.6f && !marked.IsStarted && !placedFor(mount, marked), "the first one arrives, and the other never begins");
            markers.Never(table, mount);
        }
        else
        {
            table.Until(() => mount.Commands.Move == marked, 10, "the marked move gets its turn");
            table.Check(unmarked.IsFinished && unmarked.Result == UnitCommand.ResultType.Success && mount.Commands.Queue.Count == 0 && table.DistanceTo(8, 0) < 0.6f, "after the unmarked one has arrived: " + unmarked.Result + ", " + table.DistanceTo(8, 0) + " away");
            table.Until(() => mount.Position.z > 2, 3, "the marked move is under way");
            table.Check(seen.Count == 1 && seen.Contains(marked), "the observer has seen this very move");
            if (what == OnItsWay) takeBack(); else table.Until(() => marked.IsFinished, 10, "the marked move ends");
            table.Seconds(1);
            table.Check(marked.Result == (what == OnItsWay ? UnitCommand.ResultType.Interrupt : UnitCommand.ResultType.Success) && (table.DistanceTo(8, 8) < 0.6f) == (what != OnItsWay), "it ends " + (what == OnItsWay ? "on its way" : "at its destination") + ": " + marked.Result);
            markers.Belongs(table, mount, marked);
        }
        table.Check(disowned == null, "the marked move is the player's order, and there is nothing to tell about it: " + disowned);
        table.Check(seen.Count == 0 && owed(mount) == null, "and nothing of it is remembered");
        markers.Never(table, table.Rider);
        table.Watch = () => { };
        table.NextOrderWorks();
    }
}
