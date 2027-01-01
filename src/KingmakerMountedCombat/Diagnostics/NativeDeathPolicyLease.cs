using System;
using System.Reflection;
using Kingmaker;
using Kingmaker.UI.SettingsUI;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Disposable-fixture policy only. Never writes persisted settings or life state.
    internal sealed class NativeDeathPolicyLease : IDisposable
    {
        private readonly SettingsEntityBool rise;
        private readonly SettingsEntityBool door;
        private readonly FieldInfo cache;
        private readonly object riseRaw;
        private readonly object doorRaw;
        private readonly bool permanent;
        // The two settings held for the fixture; null leaves the game's own.
        private readonly bool? heldRise, heldDoor;
        private readonly JObject before;
        private readonly JObject effective;
        private JObject restoration;

        internal NativeDeathPolicyLease(bool permanent) : this(permanent ? false : (bool?)null, permanent ? false : (bool?)null) { }

        // rise: the dead get up after the fight; door: the first death is Death's Door.
        internal NativeDeathPolicyLease(bool rise, bool door) : this((bool?)rise, (bool?)door) { }

        private NativeDeathPolicyLease(bool? heldRise, bool? heldDoor)
        {
            this.heldRise = heldRise; this.heldDoor = heldDoor;
            permanent = heldRise == false && heldDoor == false;
            var root = SettingsRoot.Instance;
            cache = typeof(SettingsEntityBool).GetField("m_Cached", BindingFlags.Instance | BindingFlags.NonPublic);
            if (root == null || cache?.MetadataToken != 0x04002275 || cache.FieldType != typeof(bool?) ||
                cache.Module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7") ||
                root.GetType().GetField("DeadCompanionsRiseAfterCombat")?.MetadataToken != 0x04007CB5 ||
                root.GetType().GetField("DeathDoor")?.MetadataToken != 0x04007CB4)
                throw new MissingMemberException("Exact native death difficulty setting contract changed.");
            rise = root.DeadCompanionsRiseAfterCombat; door = root.DeathDoor;
            riseRaw = cache.GetValue(rise); doorRaw = cache.GetValue(door);
            try
            {
                before = CaptureState();
                if (heldRise != null) cache.SetValue(rise, heldRise);
                if (heldDoor != null) cache.SetValue(door, heldDoor);
                effective = CaptureState();
                VerifyEffective();
            }
            catch { RestoreRaw(); throw; }
        }

        private JObject CaptureSetting(SettingsEntityBool setting) => new JObject {
            ["raw"] = cache.GetValue(setting) == null ? JValue.CreateNull() : new JValue((bool)cache.GetValue(setting)),
            ["value"] = setting.CurrentValue, ["persisted"] = setting.GetSavedValueString()
        };
        private JObject CaptureState() => new JObject {
            ["riseAfterCombat"] = CaptureSetting(rise), ["deathDoor"] = CaptureSetting(door),
            ["trueDeath"] = Game.Instance.Player.Difficulty.TrueDeath,
            ["deathDoorCondition"] = Game.Instance.Player.Difficulty.DeathDoorCondition,
            ["damageToParty"] = Game.Instance.Player.Difficulty.DamageToParty
        };
        internal JObject Capture() => new JObject {
            ["permanentDeathFixture"] = permanent, ["before"] = before.DeepClone(),
            ["effective"] = effective.DeepClone(), ["restoration"] = restoration?.DeepClone()
        };
        internal void VerifyEffective()
        {
            var difficulty = Game.Instance.Player.Difficulty;
            if (rise.GetSavedValueString() != (string)before["riseAfterCombat"]["persisted"] ||
                door.GetSavedValueString() != (string)before["deathDoor"]["persisted"] ||
                difficulty.DamageToParty != (float)before["damageToParty"] ||
                difficulty.TrueDeath != (heldRise == null ? (bool)before["trueDeath"] : !heldRise.Value) ||
                difficulty.DeathDoorCondition != (heldDoor ?? (bool)before["deathDoorCondition"]))
                throw new InvalidOperationException("Native death fixture policy changed unexpectedly or touched persisted settings.");
        }
        private void RestoreRaw() { cache.SetValue(rise, riseRaw); cache.SetValue(door, doorRaw); }
        public void Dispose()
        {
            if (restoration != null) return;
            JObject restored;
            RestoreRaw();
            try { restored = CaptureState(); }
            finally { RestoreRaw(); }
            var exact = JToken.DeepEquals(before, restored) && Equals(cache.GetValue(rise), riseRaw) && Equals(cache.GetValue(door), doorRaw);
            restoration = new JObject { ["restored"] = exact, ["state"] = restored };
            if (!exact) throw new InvalidOperationException("Native death fixture did not restore exact cached and persisted settings.");
        }
    }

    // The game saves by itself at the end of a rest; a run that may write nothing holds that one setting off for the rest, in the cache only.
    internal sealed class NativeAutosaveLease : IDisposable
    {
        private readonly SettingsEntityBool setting;
        private readonly FieldInfo cache;
        private readonly object raw;
        private readonly string persisted;
        private readonly bool before, during;
        private bool? restored;

        internal NativeAutosaveLease()
        {
            setting = SettingsRoot.Instance?.AutosaveEnabled;
            cache = typeof(SettingsEntityBool).GetField("m_Cached", BindingFlags.Instance | BindingFlags.NonPublic);
            if (setting == null || cache?.FieldType != typeof(bool?)) throw new MissingMemberException("The native autosave setting contract changed.");
            raw = cache.GetValue(setting);
            var held = false;
            try
            {
                persisted = setting.GetSavedValueString(); before = setting.CurrentValue;
                cache.SetValue(setting, (bool?)false);
                during = setting.CurrentValue;
                if (during || setting.GetSavedValueString() != persisted) throw new InvalidOperationException("The native autosave setting could not be held off.");
                held = true;
            }
            // Every other way out gives the raw value back without asking the game anything more.
            finally { if (!held) cache.SetValue(setting, raw); }
        }

        internal JObject Capture() => new JObject { ["before"] = before, ["during"] = during, ["restored"] = restored };

        public void Dispose()
        {
            if (restored != null) return;
            restored = false;
            var exact = false;
            try
            {
                var held = setting.CurrentValue == false;
                cache.SetValue(setting, raw);
                exact = held && setting.CurrentValue == before && setting.GetSavedValueString() == persisted;
            }
            finally { cache.SetValue(setting, raw); }
            restored = exact;
            if (restored != true) throw new InvalidOperationException("The native autosave setting was not restored exactly.");
        }
    }
}
