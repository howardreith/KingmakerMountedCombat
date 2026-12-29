// Offline component test of the combat mode a closing load borrows (scripts/Test-ClosingModeLease.ps1): the production members are spliced in unchanged; the settings,
// the run and the reader of the announcements are fakes. It says nothing about the game.
using System;
using System.Collections.Generic;
using System.Reflection;
using Kingmaker.UI.SettingsUI;
using KingmakerMountedCombat.Diagnostics;
using Newtonsoft.Json.Linq;

namespace Kingmaker.UI.SettingsUI
{
    // The game's own shape: the value read is the cached one, or else the saved one; a refresh of the settings forgets every cached value.
    public abstract class SettingsEntityBase
    {
        public Action OnOptionUpdatedCallback; public int Told;
        public void OnInvokeUpdateCallback() { Told++; OnOptionUpdatedCallback(); }
    }
    public sealed class SettingsEntityBool : SettingsEntityBase
    {
        private bool? m_Cached; public bool Saved;
        public bool CurrentValue => m_Cached ?? Saved;
        public bool? Raw => m_Cached;
        public string GetSavedValueString() => Saved.ToString();
        public void Forget() { m_Cached = null; }
        public void Remember() { m_Cached = Saved; }
    }
    public sealed class SettingsRoot { public static SettingsRoot Instance; public SettingsEntityBool EnableTurnBasedMode = new SettingsEntityBool { OnOptionUpdatedCallback = () => { } }; }
}

namespace KingmakerMountedCombat.Diagnostics
{
/*PROBE*/

    internal sealed class Logger { internal int Infos; internal void Info(string text) { Infos++; } }
    internal sealed class Request { internal string RunId, Scenario, PersistenceCase; }
    internal static class RuntimePersistenceScenario { internal static bool IsCombatValidation(string name) => false; }
    internal static class RuntimeRequest
    {
        internal static bool ClosingCold(string run) => run.StartsWith("cold-", StringComparison.Ordinal);
        internal static string BearBoarProducer(string run) => run;
        internal static bool ClosingTurns(string run) => run == "cold-turns";
    }
    internal sealed class Engine { internal bool ReapplyModeAfterNativeRefresh() => false; }
    internal sealed class AutoEnd : IDisposable { internal bool Restored = true, MatchesOriginal = true; public void Dispose() { } }
    internal sealed class ClosingWitness : IDisposable { internal static int Open; internal readonly JArray Rows = new JArray(); internal ClosingWitness() { Open++; } public void Dispose() { Open--; } }

    internal sealed class RuntimeAutomationHost
    {
        internal static RuntimeAutomationHost active;
        internal Engine worldPersistenceEngine; internal NativeModeTransitionProbe persistenceMode, planMode; internal bool completed, coldFinished, nativeRefreshErrorRaised, BearBoarReload = true;
        internal Exception deferredNativeRefreshError; internal readonly Logger logger = new Logger(); internal Request request; internal JObject bearBoarCold = new JObject(); internal AutoEnd planAutoEnd; internal ClosingWitness closingWitness;
/*MEMBERS*/
        internal void Lend() => ClosingLend();
        internal void Return() => ClosingReturn();
    }

    internal static class Program
    {
        private static int passed, failed;
        private static void Check(bool ok, string what) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "PASS " : "FAIL ") + what); }
        // What the postfix of the game's own refresh does (NativePersistenceIsolation.SettingsRefreshPostfix), after the game has forgotten the cached values.
        private static void Refresh() { SettingsRoot.Instance.EnableTurnBasedMode.Forget(); RuntimeAutomationHost.ReapplyDeclaredPersistenceMode(); }
        private static RuntimeAutomationHost Start(string run, bool prefers, bool cached)
        {
            SettingsRoot.Instance = new SettingsRoot(); SettingsRoot.Instance.EnableTurnBasedMode.Saved = prefers; if (cached) SettingsRoot.Instance.EnableTurnBasedMode.Remember();
            return RuntimeAutomationHost.active = new RuntimeAutomationHost { request = new Request { RunId = run, Scenario = "bearboar-cold" } };
        }

        private static int Main()
        {
            foreach (var run in new[] { "cold-turns", "cold-paused" }) foreach (var prefers in new[] { false, true }) foreach (var cached in new[] { false, true })
            {
                var name = run + ", prefers " + (prefers ? "turns" : "real time") + (cached ? ", cached" : "") + ": "; var turns = run == "cold-turns";
                var host = Start(run, prefers, cached); var setting = SettingsRoot.Instance.EnableTurnBasedMode;
                host.Lend();
                Check(setting.CurrentValue == turns && ClosingWitness.Open == 1, name + "the saved fight's mode is lent before the load");
                Refresh(); var first = setting.CurrentValue; Refresh();
                Check(first == turns && setting.CurrentValue == turns && host.deferredNativeRefreshError == null, name + "it outlives the game's reading of its settings, twice");
                Check((int)host.bearBoarCold["modeRefreshes"] == 2 && setting.Saved == prefers, name + "each reading is counted and nothing is saved");
                host.Return();
                Check(setting.CurrentValue == prefers && setting.Raw == (cached ? (bool?)prefers : null) && setting.Saved == prefers && (bool)host.bearBoarCold["mode"]["modeRestored"] && ClosingWitness.Open == 0, name + "the preference and its cache come back exactly");
                Refresh();
                Check(setting.CurrentValue == prefers && setting.Raw == null && (int)host.bearBoarCold["modeRefreshes"] == 2, name + "after the return a refresh is the game's own again");
            }
            {
                var host = Start("other", false, false); host.planMode = new NativeModeTransitionProbe(true); host.planMode.DispatchTemporaryValueIfRequired(); Refresh();
                Check(!SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue && host.bearBoarCold["modeRefreshes"] == null, "another run's lent mode is left alone");
                host = Start("cold-turns", false, false); host.BearBoarReload = false; Refresh();
                Check(!SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue, "a run that is no loading run gets nothing");
                host = Start("cold-turns", false, false); Refresh();
                Check(!SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue && host.deferredNativeRefreshError == null, "nothing before the mode is lent");
                host = Start("cold-turns", false, false); host.Lend(); host.completed = true; Refresh();
                Check(!SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue, "nothing once the run is over");
                host = Start("cold-turns", false, false); host.Lend(); host.coldFinished = true; Refresh();
                Check(!SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue, "nothing once the load is finished");
                host = Start("cold-turns", false, false); host.Lend(); SettingsRoot.Instance = new SettingsRoot(); var escaped = false;
                try { Refresh(); Refresh(); } catch (Exception) { escaped = true; }
                Check(!escaped && host.deferredNativeRefreshError is InvalidOperationException, "a changed setting object is kept for the run to fail on, and does not escape into the game");
            }
            Console.WriteLine("CLOSING MODE LEASE PASS=" + passed + " FAIL=" + failed + " (offline)");
            return failed == 0 ? 0 : 1;
        }
    }
}
