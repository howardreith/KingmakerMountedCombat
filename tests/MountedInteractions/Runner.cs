using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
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
    // How many other scenarios it plays itself, one after the other (Runner.Child). It gets the time of each of them besides its own; all others keep theirs.
    public int Plays;
    public const string OnFoot = " on foot";
    public ScenarioAttribute(string title, params string[] cases) { Title = title; Cases = cases; }
}

sealed class CheckFailed : Exception
{
    public CheckFailed(string message) : base(message) { }
}

// Runs every scenario in a process of its own, several at a time: the game keeps its whole state in static fields.
//   MountedInteractions.exe <Managed folder> <mod DLL> [filter]     all scenarios whose name contains the filter
//   MountedInteractions.exe <Managed folder> <mod DLL> =<name>      exactly this scenario, with everything it printed
//   MountedInteractions.exe <Managed folder> <mod DLL> --run <name> what the runner starts for each scenario, and tells to begin
static class Runner
{
    private static readonly string Here = AppDomain.CurrentDomain.BaseDirectory;

    static int Main(string[] args)
    {
        // Whoever starts a scenario says when it may begin: once it is sure that they end together. Nobody left to say so is no beginning.
        if (args.Length == 4 && args[2] == "--run" && !(Console.In.ReadLine() ?? "").EndsWith(Begin)) return 3;
        string managed = Path.GetFullPath(args[0]).TrimEnd('\\', '/'), modPath = Path.GetFullPath(args[1]);
        var folders = new[] { Path.Combine(Here, "unity"), Here, managed, Path.Combine(managed, "UnityModManager") };
        AppDomain.CurrentDomain.AssemblyResolve += (sender, wanted) =>
        {
            var file = folders.Select(folder => Path.Combine(folder, new AssemblyName(wanted.Name).Name + ".dll")).FirstOrDefault(File.Exists);
            return file == null ? null : Assembly.LoadFrom(file);
        };
        // The rewritten Unity modules first: later the game's own folder would supply its originals.
        foreach (var file in Directory.GetFiles(folders[0], "*.dll")) Assembly.LoadFrom(file);
        return args.Length == 4 && args[2] == "--run" ? RunOne(modPath, args[3]) : RunAll(managed, modPath, args.Length > 2 ? args[2] : "");
    }

    private sealed class Scenario
    {
        public string Name, Title;
        public int Plays;
        public Action Run;
        public int Seconds => 60 * (1 + Plays);
    }

    private static IEnumerable<Scenario> Scenarios(bool everyOnFoot)
    {
        foreach (var method in typeof(Runner).Assembly.GetTypes().SelectMany(type => type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)))
        {
            var mark = (ScenarioAttribute)method.GetCustomAttributes(typeof(ScenarioAttribute), false).FirstOrDefault();
            if (mark == null) continue;
            var name = method.DeclaringType.Name + "." + method.Name;
            if (mark.Cases.Length == 0) yield return new Scenario { Name = name, Title = mark.Title, Plays = mark.Plays, Run = () => method.Invoke(null, null) };
            foreach (var item in mark.AlsoOnFoot ? mark.Cases.Concat(mark.Cases.Take(everyOnFoot ? mark.Cases.Length : 1).Select(item => item + ScenarioAttribute.OnFoot)) : mark.Cases) yield return new Scenario { Name = name + ":" + item, Title = mark.Title, Plays = mark.Plays, Run = () => method.Invoke(null, new object[] { item }) };
        }
    }

    private static int RunOne(string modPath, string name)
    {
        Trace("mod: " + modPath);
        UnityStandIn.DataFolder = Path.Combine(Here, "data", name.Replace(':', '.')).Replace('\\', '/');
        try
        {
            Table.ModPath = modPath;
            var wanted = Scenarios(true).Single(scenario => scenario.Name == name);
            mayPlay = wanted.Plays;
            wanted.Run();
            if (ErrorLog.Errors.Count > 0) throw new CheckFailed("the game reported an error: " + ErrorLog.Errors[0]);
            // The type's default is not an answer: whoever adds a scenario that needs a new one decides what Unity would say.
            var unanswered = UnityStandIn.Unanswered.Except(UnityStandIn.Harmless).OrderBy(native => native).ToArray();
            if (unanswered.Length > 0) throw new CheckFailed("the game asked Unity something the stand-in does not answer: " + string.Join(", ", unanswered));
            Console.WriteLine(Passed);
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

    private const string Passed = "SCENARIO PASSED", Begin = "BEGIN";

    private static int mayPlay;

    // Another scenario in a process of its own, for one that compares two whole runs: what it printed, if it passed.
    public static string Child(string name)
    {
        if (--mayPlay < 0) throw new CheckFailed("the scenario plays more others than it says (Plays), and has no time for " + name);
        var wanted = Scenarios(true).Single(scenario => scenario.Name == name);
        // Its time is counted once: a scenario that plays others is not played by another one.
        if (wanted.Plays > 0) throw new CheckFailed(name + " plays others itself");
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(Table.ModPath), "child", string.Concat(name.Where(char.IsLetterOrDigit)))).FullName;
        var copy = Path.Combine(folder, Path.GetFileName(Table.ModPath));
        File.Copy(Table.ModPath, copy, true);
        var result = RunChild(Environment.GetCommandLineArgs()[1], copy, folder, wanted);
        if (!result.Passed) throw new CheckFailed(name + " did not pass:\n" + result.Output);
        return result.Output;
    }

    private struct Result
    {
        public bool Passed;
        public string Output;
    }

    private static int RunAll(string managed, string modPath, string filter)
    {
        var exact = filter.StartsWith("=");
        var scenarios = Scenarios(exact || Environment.GetEnvironmentVariable("KMC_EVERY_ON_FOOT") == "1").Where(scenario => exact ? scenario.Name == filter.Substring(1) : scenario.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(scenario => scenario.Name).ToArray();
        if (scenarios.Length == 0) { Console.WriteLine("No scenario matches '" + filter + "'."); return 2; }
        var clock = Stopwatch.StartNew();
        var results = new Result[scenarios.Length];
        var next = -1;
        var workers = Enumerable.Range(0, Math.Max(2, Environment.ProcessorCount * 3 / 4)).Select(worker => new Thread(() =>
        {
            for (int index; (index = Interlocked.Increment(ref next)) < scenarios.Length;)
            {
                // The mod may write beside itself and into the current folder: each scenario has its own.
                var folder = Directory.CreateDirectory(Path.Combine(Here, "scenario" + index)).FullName;
                var copy = Path.Combine(folder, Path.GetFileName(modPath));
                File.Copy(modPath, copy);
                results[index] = RunChild(managed, copy, folder, scenarios[index]);
            }
        })).ToArray();
        foreach (var worker in workers) worker.Start();
        foreach (var worker in workers) worker.Join();
        var failed = 0;
        for (var index = 0; index < scenarios.Length; index++)
        {
            var passed = results[index].Passed;
            if (!passed) failed++;
            Console.WriteLine((passed ? "PASS " : "FAIL ") + scenarios[index].Name + " - " + scenarios[index].Title);
            if (!passed || exact) Console.WriteLine(exact ? results[index].Output : AfterStart(results[index].Output));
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

    private static Result RunChild(string managed, string modPath, string folder, Scenario scenario)
    {
        var start = new ProcessStartInfo(typeof(Runner).Assembly.Location, "\"" + managed + "\" \"" + modPath + "\" --run \"" + scenario.Name + "\"")
        {
            WorkingDirectory = folder,
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        using (var family = new Family())
        using (var child = new Process { StartInfo = start })
        {
            var output = new StringBuilder();
            DataReceivedEventHandler collect = (sender, line) => { if (line.Data != null) lock (output) output.AppendLine(line.Data); };
            child.OutputDataReceived += collect;
            child.ErrorDataReceived += collect;
            child.Start();
            family.Add(child);
            // If it has ended already, its exit code says so.
            try { child.StandardInput.WriteLine(Begin); child.StandardInput.Close(); }
            catch (IOException) { }
            child.BeginOutputReadLine();
            child.BeginErrorReadLine();
            var ended = child.WaitForExit(scenario.Seconds * 1000);
            if (!ended)
            {
                // With whatever it has started itself. The case has failed, even if it ends by itself in this very moment.
                family.End();
                child.WaitForExit();
                lock (output) output.AppendLine("FAIL no end after " + scenario.Seconds + " s");
            }
            child.WaitForExit();
            string text;
            lock (output) text = output.ToString().TrimEnd();
            var passed = ended && child.ExitCode == 0 && text.EndsWith(Passed);
            if (!passed && text.EndsWith(Passed)) text += "\nFAIL the process ended with " + child.ExitCode;
            return new Result { Passed = passed, Output = text };
        }
    }

    // A process and all that it starts, and they start: a Windows job. They end together, at the latest when this process ends, however that happens.
    private sealed class Family : IDisposable
    {
        private IntPtr job;

        public Family()
        {
            job = CreateJobObject(IntPtr.Zero, null);
            // JOBOBJECT_EXTENDED_LIMIT_INFORMATION (9) of a 64-bit process: 144 bytes, LimitFlags at 16. Kill on close is 0x2000.
            var limits = new byte[144];
            limits[17] = 0x20;
            if (job == IntPtr.Zero || !SetInformationJobObject(job, 9, limits, limits.Length)) throw new System.ComponentModel.Win32Exception();
        }

        // It has started nothing yet: it waits for its beginning. One that has already ended is no matter.
        public void Add(Process process)
        {
            if (AssignProcessToJobObject(job, process.Handle)) return;
            var error = new System.ComponentModel.Win32Exception();
            if (process.HasExited) return;
            process.Kill();
            throw error;
        }

        public void End() { if (!TerminateJobObject(job, 1)) throw new System.ComponentModel.Win32Exception(); }

        public void Dispose()
        {
            if (job != IntPtr.Zero) CloseHandle(job);
            job = IntPtr.Zero;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr CreateJobObject(IntPtr security, string name);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetInformationJobObject(IntPtr job, int kind, byte[] limits, int length);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool TerminateJobObject(IntPtr job, uint exitCode);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr handle);
    }
}
