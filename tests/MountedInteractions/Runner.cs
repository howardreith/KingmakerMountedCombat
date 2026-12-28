using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

[AttributeUsage(AttributeTargets.Method)]
sealed class ScenarioAttribute : Attribute
{
    public readonly string Title;
    // A scenario that takes a parameter runs once for each of these.
    public readonly string[] Cases;
    // Also played on foot, where only the game itself decides: the reference for the mounted pair. An ordinary run plays the
    // first case that way, KMC_EVERY_ON_FOOT=1 (the script's -EveryOnFoot) all of them.
    public bool AlsoOnFoot;
    public const string OnFoot = " on foot";
    public ScenarioAttribute(string title, params string[] cases) { Title = title; Cases = cases; }
}

sealed class CheckFailed : Exception
{
    public CheckFailed(string message) : base(message) { }
}

// Runs every scenario in a process of its own, several at a time: the game keeps its whole state in static fields.
//   MountedInteractions.exe <Managed folder> <mod DLL> [filter]          all scenarios whose name contains the filter
//   MountedInteractions.exe <Managed folder> <mod DLL> =<name>           one scenario in this process, with its trace
static class Runner
{
    private static readonly string Here = AppDomain.CurrentDomain.BaseDirectory;

    static int Main(string[] args)
    {
        string managed = args[0], modPath = Path.GetFullPath(args[1]), selection = args.Length > 2 ? args[2] : "";
        var folders = new[] { Path.Combine(Here, "unity"), Here, managed, Path.Combine(managed, "UnityModManager") };
        AppDomain.CurrentDomain.AssemblyResolve += (sender, wanted) =>
        {
            var file = folders.Select(folder => Path.Combine(folder, new AssemblyName(wanted.Name).Name + ".dll")).FirstOrDefault(File.Exists);
            return file == null ? null : Assembly.LoadFrom(file);
        };
        // The rewritten Unity modules first: later the game's own folder would supply its originals.
        foreach (var file in Directory.GetFiles(folders[0], "*.dll")) Assembly.LoadFrom(file);
        return selection.StartsWith("=") ? RunOne(modPath, selection.Substring(1)) : RunAll(args, selection);
    }

    private sealed class Scenario
    {
        public string Name, Title;
        public Action Run;
    }

    private static IEnumerable<Scenario> Scenarios(bool everyOnFoot)
    {
        foreach (var method in typeof(Runner).Assembly.GetTypes().SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)))
        {
            var mark = (ScenarioAttribute)method.GetCustomAttributes(typeof(ScenarioAttribute), false).FirstOrDefault();
            if (mark == null) continue;
            var name = method.DeclaringType.Name + "." + method.Name;
            if (mark.Cases.Length == 0) yield return new Scenario { Name = name, Title = mark.Title, Run = () => method.Invoke(null, null) };
            foreach (var item in mark.AlsoOnFoot ? mark.Cases.Concat(mark.Cases.Take(everyOnFoot ? mark.Cases.Length : 1).Select(item => item + ScenarioAttribute.OnFoot)) : mark.Cases) yield return new Scenario { Name = name + ":" + item, Title = mark.Title, Run = () => method.Invoke(null, new object[] { item }) };
        }
    }

    // KMC_UNANSWERED=1 with one scenario lists what the game asked of Unity and got no real answer to.
    private static bool Asked => Environment.GetEnvironmentVariable("KMC_UNANSWERED") == "1";

    private static int RunOne(string modPath, string name)
    {
        Trace("mod: " + modPath);
        UnityStandIn.DataFolder = Path.Combine(Here, "data", name.Replace(':', '.')).Replace('\\', '/');
        try
        {
            Table.ModPath = modPath;
            Scenarios(true).Single(scenario => scenario.Name == name).Run();
            if (ErrorLog.Errors.Count > 0) throw new CheckFailed("the game reported an error: " + ErrorLog.Errors[0]);
            if (Asked) foreach (var native in UnityStandIn.Unanswered.OrderBy(native => native)) Trace("no answer: " + native);
            Console.WriteLine("PASS");
            return 0;
        }
        catch (Exception error)
        {
            while (error is TargetInvocationException && error.InnerException != null) error = error.InnerException;
            foreach (var reported in ErrorLog.Errors.Distinct().Take(3)) Trace("error reported: " + reported);
            Console.WriteLine("FAIL " + (error is CheckFailed ? error.Message : error + "\nlast thrown: " + ErrorLog.LastThrown));
            return 1;
        }
    }

    public static void Trace(string line) => Console.WriteLine("    " + line);

    private static int RunAll(string[] args, string filter)
    {
        var scenarios = Scenarios(Environment.GetEnvironmentVariable("KMC_EVERY_ON_FOOT") == "1").Where(scenario => scenario.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(scenario => scenario.Name).ToArray();
        if (scenarios.Length == 0) { Console.WriteLine("No scenario matches '" + filter + "'."); return 2; }
        var clock = Stopwatch.StartNew();
        var results = new string[scenarios.Length];
        var next = -1;
        var workers = Enumerable.Range(0, Math.Max(2, Environment.ProcessorCount * 3 / 4)).Select(_ => new Thread(() =>
        {
            for (int index; (index = Interlocked.Increment(ref next)) < scenarios.Length;) results[index] = RunChild(args[0], args[1], scenarios[index].Name);
        })).ToArray();
        foreach (var worker in workers) worker.Start();
        foreach (var worker in workers) worker.Join();
        var failed = 0;
        for (var index = 0; index < scenarios.Length; index++)
        {
            var passed = results[index].EndsWith("PASS");
            if (!passed) failed++;
            Console.WriteLine((passed ? "PASS " : "FAIL ") + scenarios[index].Name + " - " + scenarios[index].Title);
            if (!passed) Console.WriteLine(AfterStart(results[index]));
        }
        Console.WriteLine("Mounted interaction behaviour: " + (scenarios.Length - failed) + " passed, " + failed + " failed, " + clock.Elapsed.TotalSeconds.ToString("F0") + " s.");
        return failed == 0 ? 0 : 1;
    }

    // What the mod logs while it loads is the same every time.
    private static string AfterStart(string output)
    {
        var mounted = output.IndexOf("services and native mounted abilities enabled", StringComparison.Ordinal);
        return mounted < 0 ? output : output.Substring(output.IndexOf('\n', mounted) + 1);
    }

    private static string RunChild(string managed, string modPath, string name)
    {
        var start = new ProcessStartInfo(typeof(Runner).Assembly.Location, "\"" + managed + "\" \"" + modPath + "\" \"=" + name + "\"")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        using (var child = new Process { StartInfo = start })
        {
            var output = new StringBuilder();
            DataReceivedEventHandler collect = (sender, line) => { if (line.Data != null) lock (output) output.AppendLine(line.Data); };
            child.OutputDataReceived += collect;
            child.ErrorDataReceived += collect;
            child.Start();
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();
            if (!child.WaitForExit(60000))
            {
                child.Kill();
                child.WaitForExit();
                lock (output) output.AppendLine("FAIL no end after 60 s");
            }
            child.WaitForExit();
            lock (output) return output.ToString().TrimEnd();
        }
    }
}
