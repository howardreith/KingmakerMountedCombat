param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductDll, [switch]$KeepSample)
# The frame recorder of the plan step record and its reader (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Offline: the compiled recorder finds and hooks its methods and measures
# made-up frames; the readers take a sound recording of each workload and refuse each spoiled one for its own reason. No game, no save, and no word about how fast a build is.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); if (-not $ProductDll) { $ProductDll = Join-Path $root "bin\$Configuration\KingmakerMountedCombat.dll" }
$script:pass = 0; $script:fail = 0
function Check([bool]$Value, [string]$Label) { if ($Value) { $script:pass++; Write-Output "PASS $Label" } else { $script:fail++; Write-Output "FAIL $Label" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $root '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data\Managed'; $resolving = @{}
# Hooks compile the mod's methods, and those call Unity's native side. The prepared modules of the mounted interaction tests stand in for it, held in memory: the folder with the
# game's code does not outlive this block.
$compiler = 'C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { $compiler = [string](@(& (Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe') -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe') | Select-Object -First 1) }
$unity = @{}; $made = Join-Path $root ('obj/PlanFrames/' + [guid]::NewGuid().ToString('N')); [void](New-Item -ItemType Directory -Path (Join-Path $made 'unity'))
try {
    $interactions = Join-Path $root 'tests/MountedInteractions'; Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/dnlib.dll') -Destination $made
    & $compiler /nologo /langversion:7.3 /platform:x64 '/nowarn:0618,0649' "/out:$made/UnityRewriter.exe" "/reference:$made/dnlib.dll" (Join-Path $interactions 'UnityRewriter.cs'); if ($LASTEXITCODE) { throw 'The rewriter does not compile.' }
    & $compiler /nologo /langversion:7.3 /platform:x64 '/nowarn:0618,0649' /target:library "/out:$made/UnityStandIn.dll" @('', '.CoreModule', '.AnimationModule', '.PhysicsModule', '.UI' | ForEach-Object { "/reference:$managed/UnityEngine$_.dll" }) (Join-Path $interactions 'UnityStandIn.cs'); if ($LASTEXITCODE) { throw 'The stand-in for Unity does not compile.' }
    & "$made/UnityRewriter.exe" $managed "$made/unity" "$made/UnityStandIn.dll"; if ($LASTEXITCODE) { throw 'The Unity modules could not be prepared.' }
    foreach ($file in @(Get-ChildItem -LiteralPath "$made/unity" -Filter '*.dll') + (Get-Item -LiteralPath "$made/UnityStandIn.dll")) { $unity[$file.BaseName] = [IO.File]::ReadAllBytes($file.FullName) }
}
finally { Remove-Item -LiteralPath $made -Recurse -Force }
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]; if ($short.EndsWith('.resources') -or $resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1; if ($loaded) { return $loaded }
    if ($unity.ContainsKey($short)) { return [Reflection.Assembly]::Load([byte[]]$unity[$short]) }
    $resolving[$short] = $true
    try { foreach ($dir in $managed, (Join-Path $managed 'UnityModManager')) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }; return $null } finally { $resolving.Remove($short) } }.GetNewClosure())
[void][Reflection.Assembly]::LoadFile((Join-Path $managed 'Assembly-CSharp.dll')); $h12 = [Reflection.Assembly]::LoadFile((Join-Path $managed 'UnityModManager\0Harmony12.dll'))
$kmc = [Reflection.Assembly]::LoadFile([IO.Path]::GetFullPath($ProductDll)); $any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
Add-Type -ReferencedAssemblies 'System.Core' -TypeDefinition @'
using System; using System.Diagnostics; using System.Reflection; using System.Runtime.CompilerServices; using System.Runtime.Remoting.Messaging; using System.Runtime.Remoting.Proxies;
// Stands in for the running game: frame numbers, a walk whose step is another one in each of five frames, the true length of the frame before, and what the test sets.
public sealed class KmcFakeFrames : RealProxy {
    public int Frame = 100, State, Units = 2; public float Residual = -1f, Delta = .002f; public float[] X = new float[8];
    public KmcFakeFrames(Type world) : base(world) { }
    public static float Step(int frame) { return .01f * (frame % 5 + 1); }
    long at; public void Next() { var now = Stopwatch.GetTimestamp(); if (at != 0) Delta = (now - at) / (float)Stopwatch.Frequency; at = now; Frame++; for (var u = 0; u < X.Length; u++) X[u] += Step(Frame); }
    public override IMessage Invoke(IMessage message) {
        var call = (IMethodCallMessage)message; object value = null; var args = call.Args;
        switch (call.MethodName) {
            case "get_Frame": value = Frame; break; case "get_Delta": value = Delta; break; case "get_State": value = State; break; case "get_Units": value = Units; break; case "get_Residual": value = Residual; break;
            case "Where": args[1] = X[(int)args[0]]; args[2] = 0f; break; case "GetType": value = GetProxiedType(); break; case "GetHashCode": value = 1; break; case "ToString": value = "frames"; break; default: throw new MissingMethodException(call.MethodName); }
        return new ReturnMessage(value, args, args.Length, call.LogicalCallContext, call); }
}
public static class KmcFramePlayer {
    public static int Custody(System.Action<int, string> look, System.Func<string, bool> launch, System.Func<string, bool> held, string[] paths, string root, int frames)
    {
        int n = 0; for (int i = 0; i < frames; i++) { if (launch(root) && held(root) && held(root)) n++; for (int k = 0; k < paths.Length; k++) look(k, paths[k]); } return n;
    }
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    public static object Make(Type recorder, KmcFakeFrames world) { return recorder.GetConstructors(F)[0].Invoke(new[] { world.GetTransparentProxy() }); }
    // One made-up frame: the frame's own begin and end, with some measured calls inside it, as the hooks make them.
    public static void Play(object recorder, KmcFakeFrames world, int count, int spinTicks, int[] inside) {
        var type = recorder.GetType(); var mark = type.GetMethod("Mark", F); var enter = type.GetMethod("Enter", F); var leave = type.GetMethod("Leave", F);
        for (var i = 0; i < count; i++) {
            var began = Stopwatch.GetTimestamp(); world.Next();
            mark.Invoke(recorder, null); var whole = new object[] { null }; enter.Invoke(recorder, whole);
            foreach (var span in inside) { var part = new object[] { null }; enter.Invoke(recorder, part); leave.Invoke(recorder, new object[] { span, part[0] }); }
            leave.Invoke(recorder, new object[] { 0, whole[0] });
            if (world.Frame % 7 == 0) GC.Collect();
            while (Stopwatch.GetTimestamp() - began < spinTicks) { } }
    }
    // Measured methods of the test itself, patched with the recorder's own hooks: what they give the recorder goes through Harmony.
    static object held; static int spin; static bool fail, stop; public static int Left;
    [MethodImpl(MethodImplOptions.NoInlining)] public static void Whole(int a) { Wait(spin); try { Part(a); } catch (InvalidOperationException) { } Part(a); Left++; }
    [MethodImpl(MethodImplOptions.NoInlining)] public static void Part(int a) { Wait(spin * 2); if (fail) { fail = false; throw new InvalidOperationException(); } if (stop) { stop = false; ((IDisposable)held).Dispose(); } if (a < 0) throw new ArgumentException(); }
    // Fewer than 65,535 calls in the running frame, the bound of the counter.
    public static void Inner(int count) { spin = 0; for (var i = 0; i < count; i++) Part(i); }
    static void Wait(int ticks) { var began = Stopwatch.GetTimestamp(); while (Stopwatch.GetTimestamp() - began < ticks) { } }
    // Another mod's prefix on the same method: it has to stay when the recorder's hooks go.
    public static int Seen; public static void Other() { Seen++; }
    public static void Run(object recorder, KmcFakeFrames world, int count, int spinTicks, int failAt, int stopAt) {
        held = recorder; spin = spinTicks; for (var i = 0; i < count; i++) { world.Next(); fail = i == failAt; stop = i == stopAt; Whole(i); } }
}
'@
$type = $kmc.GetType('KingmakerMountedCombat.Diagnostics.FrameRecorder', $true); $worldType = $kmc.GetType('KingmakerMountedCombat.Diagnostics.IFrameWorld', $true)
function Member([string]$Name, $On) { $p = $type.GetProperty($Name, $any); if ($p) { return $p.GetValue($On, $null) }; return $type.GetField($Name, $any).GetValue($On) }
function Call([string]$Name, $On, [object[]]$With) { for ($i = 0; $i -lt $With.Count; $i++) { $With[$i] = $With[$i].PSObject.BaseObject }; try { return $type.GetMethod($Name, $any).Invoke($On, $With) } catch { $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }; throw $e.Message } }
function New-World { return New-Object KmcFakeFrames $worldType }
function New-Recorder($World) { try { return [KmcFramePlayer]::Make($type, $World) } catch { $e = $_.Exception; while ($e.InnerException) { $e = $e.InnerException }; throw ($e.GetType().Name + ': ' + $e.Message) } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1'); . (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1'); . (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/cavalier-plans/Frames.ps1')

# ---- the recorder, compiled
$targets = @(Call 'Targets' $null @()); $names = @(Member 'Names' $null)
Check ($targets.Count -eq $names.Count -and ($names -join ',') -ceq ($script:KmcFrameSpans -join ',')) "the $($targets.Count) measured methods stand in the product, in the order the reader knows"
Check ((Member 'Columns' $null) -ceq $script:KmcFrameColumns -and (Member 'Bound' $null) -eq $script:KmcFrameBound) 'the recorder and the reader have the same columns and the same bound'
foreach ($bit in $script:KmcFrameState.Keys) { if ((Member ('State' + $bit.Substring(0, 1).ToUpperInvariant() + $bit.Substring(1)) $null) -ne $script:KmcFrameState[$bit]) { Check $false "the state $bit has the same bit on both sides" } }
$harmonyType = $h12.GetType('Harmony12.HarmonyInstance', $true); $owner = 'kmc.diagnostics.frame-recorder'; $look = $harmonyType.GetMethod('Create').Invoke($null, @('kmc.test.look'))
function Hooked { $n = 0; foreach ($method in @($look.GetPatchedMethods())) { if ($targets -contains $method -and @($look.GetPatchInfo($method).Owners) -ccontains $owner) { $n++ } }; return $n }
$world = New-World; $before = Hooked; $recorder = New-Recorder $world
Check ($before -eq 0 -and (Hooked) -eq $targets.Count) "an ordinary game has none of its hooks; the step adds all $($targets.Count)"
$wrong = @(for ($i = 0; $i -lt $targets.Count; $i++) { $info = $look.GetPatchInfo($targets[$i]); $first = @($info.Prefixes | Where-Object { $_.owner -ceq $owner }); $last = @($info.Postfixes | Where-Object { $_.owner -ceq $owner })
    if ($first.Count -ne 1 -or $last.Count -ne 1 -or $first[0].patch.Name -cne $(if ($i) { 'Begin' } else { 'BeginFrame' }) -or $last[0].patch.Name -cne ('End{0:00}' -f $i) -or [BitConverter]::ToInt32($last[0].patch.GetMethodBody().GetILAsByteArray(), 0) -eq 0) { $names[$i] } })
Check ($wrong.Count -eq 0) "each method has its own pair of hooks$(if ($wrong.Count) { ': not ' + ($wrong -join ', ') })"
Check ((Reason { New-Recorder (New-World) }) -clike '*already installed*') 'a second recorder is refused'
[KmcFramePlayer]::Play($recorder, $world, 5, 1000, [int[]](1, 5))
Check ((Member 'Count' $recorder) -eq 0 -and -not (Member 'Recording' $recorder)) 'nothing is recorded before the window is asked for'
Check ((Reason { Call 'Arm' $recorder @([double]0) }) -clike '*empty*') 'an empty window is refused'
Call 'Arm' $recorder @([double]0.6); [KmcFramePlayer]::Play($recorder, $world, 20, 20000, [int[]](1, 5, 5))
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-frames-' + [guid]::NewGuid().ToString('N')); [void](New-Item -ItemType Directory -Path $folder)
try {
    $identity = New-Object 'System.Collections.Generic.Dictionary[string,string]'; $request = [pscustomobject]@{ runId = 'cav08-plan-frames-foot-01'; transactionToken = ('a' * 64); commit = ('b' * 40); dllSha256 = ('c' * 64); dllMvid = '00000000-0000-0000-0000-000000000001'; evidenceRoot = $folder; cavalierPlan = [pscustomobject]@{ sha256 = ('d' * 64) } }
    foreach ($pair in @('run',$request.runId),@('token',$request.transactionToken),@('commit',$request.commit),@('dll',$request.dllSha256),@('mvid',$request.dllMvid),@('plan',$request.cavalierPlan.sha256),@('workload','walk')) { $identity.Add($pair[0], $pair[1]) }
    $path = Join-Path $folder 'cavalier-frames.csv'
    Check ((Reason { Call 'Write' $recorder @($path, $identity) }) -clike '*not whole*' -and -not (Test-Path -LiteralPath $path)) 'an unfinished window writes no file'
    [KmcFramePlayer]::Play($recorder, $world, 400, 20000, [int[]](1, 5, 5, 6, 8))
    $rows = [int](Member 'Count' $recorder); $world.Frame += 50; [KmcFramePlayer]::Play($recorder, $world, 5, 1000, [int[]](1))
    Check ((Member 'Complete' $recorder) -and $rows -gt 20 -and (Member 'Count' $recorder) -eq $rows) "the window ends by itself after its time ($rows frames) and holds nothing of later frames"
    $recorder.Dispose(); Check ((Hooked) -eq 0 -and (Member 'Released' $recorder)) 'every hook is taken back'
    Call 'Write' $recorder @($path, $identity)
    Check ((Reason { Call 'Write' $recorder @($path, $identity) }) -clike '*exists*') 'a file that exists is never written over'
    $raw = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound)
    $length = ($raw.CloseAt - $raw.Column('start')[0]) / $raw.Frequency
    Check ($raw.Rows -eq $rows -and $length -ge 0.6 -and $length -lt 0.8) 'the reader takes what the recorder wrote'
    Check ($raw.Sum('update_n') -eq $rows -and $raw.Sum('shield_n') -eq 2 * $rows -and $raw.Sum('update_in') -ge $raw.Sum('update_ex') + $raw.Sum('host_in') + $raw.Sum('shield_in')) 'a call inside another is counted in the outer one and not in what is the outer one''s own'
    $moved = $raw.Column('moved_mm'); $number = $raw.Column('frame'); $gc = $raw.Column('gc'); $shifted = @(for ($i = 0; $i -lt $rows; $i++) { if ([Math]::Abs($moved[$i] - 2000 * [KmcFakeFrames]::Step($number[$i] + 1)) -gt 1) { $i } })
    Check ($shifted.Count -eq 0 -and $raw.Column('moving')[0] -eq 2) 'the way of the party is counted in the frame in which it was walked'
    # The test collects in every seventh frame; the runtime may add a collection of its own anywhere.
    $asked = @(for ($i = 0; $i -lt $rows - 1; $i++) { if ($number[$i] % 7 -eq 0) { $i } }); $late = @($asked | Where-Object { $gc[$_ + 1] -le $gc[$_] }); Check ($asked.Count -ge 2 -and $late.Count -eq 0) "a collection is counted in the frame in which it ran ($($asked.Count) asked for, $($late.Count) missed)"

    # The recorder's own hooks on two methods of this test, called as the game calls the mod's: a call inside a call, one that throws, and hooks taken back while both are running.
    $hookType = $h12.GetType('Harmony12.HarmonyMethod', $true); function Hook([string]$Name) { return [Activator]::CreateInstance($hookType, @([Reflection.MethodInfo]$type.GetMethod($Name, $any))) }
    function New-Hooked($World) { $r = New-Recorder $World; $own = $harmonyType.GetMethod('Create').Invoke($null, @($owner)); [void]$own.Patch([KmcFramePlayer].GetMethod('Whole'), (Hook 'BeginFrame'), (Hook 'End00'), $null); [void]$own.Patch([KmcFramePlayer].GetMethod('Part'), (Hook 'Begin'), (Hook 'End01'), $null); return $r }
    $world = New-World; $recorder = New-Hooked $world; Call 'Arm' $recorder @([double]0.2); [KmcFramePlayer]::Run($recorder, $world, 400, 10000, -1, -1); $recorder.Dispose()
    $own = Join-Path $folder 'own.csv'; Call 'Write' $recorder @($own, $identity); $nested = [KmcFrameFile]::Read($own, $script:KmcFrameColumns, $script:KmcFrameBound); $n = $nested.Rows; $ms = $nested.Frequency / 1000 * $n
    Check ($n -gt 20 -and $nested.Sum('update_n') -eq $n -and $nested.Sum('host_n') -eq 2 * $n -and $nested.Sum('update_ex') -ge $ms -and [Math]::Abs($nested.Sum('update_in') - $nested.Sum('update_ex') - $nested.Sum('host_in')) -le 2 * $n -and $nested.Sum('host_in') -ge 4 * $ms -and $nested.Sum('update_in') -ge 5 * $ms) 'through Harmony: each call is counted once, and its time stands with the method that spent it'
    $world = New-World; $recorder = New-Hooked $world; Call 'Arm' $recorder @([double]0.2); [KmcFramePlayer]::Run($recorder, $world, 400, 10000, 5, -1)
    Check ([string](Member 'Fault' $recorder) -clike '*did not end*' -and -not (Member 'Complete' $recorder) -and (Reason { Call 'Write' $recorder @((Join-Path $folder 'thrown.csv'), $identity) }) -clike '*not whole*') 'a measured call that throws, caught by its caller, ends the recording'
    $recorder.Dispose(); $other = $harmonyType.GetMethod('Create').Invoke($null, @('another.mod')); [void]$other.Patch([KmcFramePlayer].GetMethod('Part'), ([Activator]::CreateInstance($hookType, @([Reflection.MethodInfo][KmcFramePlayer].GetMethod('Other')))), $null, $null)
    $world = New-World; $recorder = New-Hooked $world; Call 'Arm' $recorder @([double]5); [KmcFramePlayer]::Seen = 0; $left = [KmcFramePlayer]::Left; [KmcFramePlayer]::Run($recorder, $world, 40, 1000, -1, 10)
    Check ([KmcFramePlayer]::Left -eq $left + 40 -and (Member 'Released' $recorder) -and (Hooked) -eq 0 -and @($look.GetPatchInfo([KmcFramePlayer].GetMethod('Whole')).Owners) -cnotcontains $owner) 'hooks taken back while two measured methods run leave those calls and every later one whole'
    Check ([KmcFramePlayer]::Seen -eq 80 -and (@($look.GetPatchInfo([KmcFramePlayer].GetMethod('Part')).Owners) -join ',') -ceq 'another.mod') 'another mod''s hook on a measured method stays and goes on'
    # Every end hook writes its own columns: each is put on one method in turn, and only its own name may have been counted.
    $mixed = @(for ($k = 1; $k -lt $names.Count; $k++) {
        $world = New-World; $recorder = New-Recorder $world; $own = $harmonyType.GetMethod('Create').Invoke($null, @($owner)); [void]$own.Patch([KmcFramePlayer].GetMethod('Whole'), (Hook 'BeginFrame'), (Hook 'End00'), $null); [void]$own.Patch([KmcFramePlayer].GetMethod('Part'), (Hook 'Begin'), (Hook ('End{0:00}' -f $k)), $null)
        [void](Call 'Arm' $recorder @([double]0.005)); [KmcFramePlayer]::Run($recorder, $world, 40, 2000, -1, -1); $recorder.Dispose(); $each = Join-Path $folder "end-$k.csv"; [void](Call 'Write' $recorder @($each, $identity))
        $rowOf = ([IO.File]::ReadAllLines($each)[2] -split ','); $counted = @(for ($s = 0; $s -lt $names.Count; $s++) { if ($rowOf[12 + 3 * $s] -ne '0') { $names[$s] + $rowOf[12 + 3 * $s] } }) -join ','
        if ($counted -cne "update1,$($names[$k])2") { "$k gave $counted" } })
    Check ($mixed.Count -eq 0) "each end hook counts for its own method only$(if ($mixed.Count) { ': ' + ($mixed -join '; ') })"

    # A measured call allocates nothing: 20,000 of them, by the recorder's own calibration.
    [AppDomain]::MonitoringIsEnabled = $true; $recorder = New-Recorder (New-World); $calibrate = [Delegate]::CreateDelegate([Action], $recorder, $type.GetMethod('Calibrate', $any)); $calibrate.Invoke(); [GC]::Collect()
    $was = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize; $calibrate.Invoke(); [GC]::Collect(); $made = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize - $was; $recorder.Dispose()
    $world = New-World; $recorder = New-Hooked $world; Call 'Arm' $recorder @([double]60); [KmcFramePlayer]::Run($recorder, $world, 50, 0, -1, -1); [KmcFramePlayer]::Inner(1000); [GC]::Collect(); $was = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize; [KmcFramePlayer]::Inner(20000); [GC]::Collect()
    $hooked = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize - $was; Check ($null -eq (Member 'Fault' $recorder) -and $hooked -lt 100000) "nor through Harmony's own wrappers ($hooked bytes)"; $recorder.Dispose()
    Check ($made -lt 100000) "20,000 measured calls allocate nothing of their own ($made bytes with the test's own calls)"

    # ---- the custody of a recorded run reads its files in every frame and judges them anew when anything has changed
    $files = $kmc.GetType('KingmakerMountedCombat.Diagnostics.JudgedFiles', $true); $judge = [Activator]::CreateInstance($files, $any, $null, @(2, 1), $null)
    $one = Join-Path $folder 'one.json'; $two = Join-Path $folder 'two.json'; $big = '{"a":"' + ('x' * 200000) + '"}'; [IO.File]::WriteAllText($one, $big); [IO.File]::WriteAllText($two, '{"b":1}')
    function Ask([string]$First = $one, [string]$Second = $two, [string]$Other = 'token') { foreach ($call in @('Look', @(0, $First)), @('Look', @(1, $Second)), @('Rest', @(0, $Other))) { [void]$files.GetMethod($call[0], $any).Invoke($judge, $call[1]) }; return [bool]$files.GetProperty('Stands', $any).GetValue($judge) }
    function Judged { [void]$files.GetMethod('Judge', $any).Invoke($judge, @()) }
    Check (-not (Ask) -and -not (Ask)) 'files that nobody has judged do not stand, however often they are read'
    Check ($files.GetMethod('Text', $any).Invoke($judge, @(0)) -ceq $big -and $files.GetMethod('Text', $any).Invoke($judge, @(1)) -ceq [IO.File]::ReadAllText($two)) 'the text to be judged is the whole text of the file'
    Judged; Check ((Ask) -and (Ask)) 'the same files stand after they were judged'
    [IO.File]::WriteAllText($one, $big.Remove(199999, 1).Insert(199999, 'y')); Check (-not (Ask) -and -not (Ask) -and $files.GetMethod('Text', $any).Invoke($judge, @(0))[199999] -ceq 'y') 'one other byte, with the length unchanged, has to be judged anew'
    [IO.File]::WriteAllText($one, $big); Check (-not (Ask)) 'the old bytes come back as something that has to be judged'; Judged
    [IO.File]::WriteAllText("$two.new", '{"b":2}'); [IO.File]::Replace("$two.new", $two, "$two.old"); Check (-not (Ask)) 'a file that the launcher replaces has to be judged anew'; Judged
    [IO.File]::WriteAllText($two, '{"b":2'); Check (-not (Ask)) 'a shortened file has to be judged anew'; [IO.File]::WriteAllText($two, '{"b":2}'); [void](Ask); Judged
    Check (-not (Ask -Other 'another')) 'another token has to be judged anew'; [void](Ask); Judged
    [IO.File]::WriteAllText("$one.copy", $big); Check (-not (Ask -First "$one.copy")) 'the same bytes at another place have to be judged anew'; [void](Ask); Judged
    Remove-Item -LiteralPath $two; Check ([string](Reason { Ask }) -like '*two.json*') 'a file that is gone ends the check'
    [IO.File]::WriteAllText($two, '{"b":2}'); Check (Ask) 'and stands again only as the very bytes that were judged'
    $writer = [IO.File]::Open($two, 'Open', 'Write', 'Read'); try { Check ($null -ne (Reason { Ask })) 'a file that somebody is writing ends the check, as before' } finally { $writer.Dispose() }

    # The lock of the launcher: held is only what nobody else may open at this moment.
    $lock = Join-Path $folder 'active.lock'; function Held([string]$At = $lock, [bool]$BesideAWriter = $true) { return [bool]$files.GetMethod('HeldByAnother', $any).Invoke($null, @($At, $BesideAWriter)) }
    Check (-not (Held)) 'a lock that is not there is not held'
    $holder = [IO.File]::Open($lock, 'Create', 'ReadWrite', 'None'); try { Check ((Held) -and (Held)) 'a lock that the launcher keeps for itself is held' } finally { $holder.Dispose() }
    Check (-not (Held)) 'a lock file left behind is not held'
    $holder = [IO.File]::Open($lock, 'Open', 'Read', 'ReadWrite'); try { Check (-not (Held)) 'a lock file that others may open is not held' } finally { $holder.Dispose() }
    New-Item -ItemType Directory -Path "$lock.d" | Out-Null; Check (-not (Held "$lock.d")) 'something that refuses for another reason is not held'
    # The launch phase: held while the launcher may write, whatever it lets others do, and no longer when it only reads.
    $holder = [IO.File]::Open($lock, 'Open', 'ReadWrite', 'ReadWrite'); try { Check ((Held $lock $false) -and -not (Held)) 'a file that somebody may write is held as a launch phase, not as a lock' } finally { $holder.Dispose() }
    $holder = [IO.File]::Open($lock, 'Open', 'Read', 'Read'); try { Check (-not (Held $lock $false)) 'a file that is only read is no launch phase' } finally { $holder.Dispose() }
    Check (-not (Held $lock $false) -and -not (Held "$lock.none" $false)) 'nor is one that was let go or is not there'
    # The same answers as the two questions of every other run, in each state of the launcher.
    $lab = Join-Path $folder 'lab'; $root = Join-Path $lab 'runtime-evidence\run-01'; [void](New-Item -ItemType Directory -Path $root, (Join-Path $lab 'runtime-state') -Force); $live = Join-Path $lab 'runtime-state\cavalier-publication-live.lock'; $gate = Join-Path $lab 'runtime-state\active-transaction.lock'
    $locks = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RecordedLocks', $true); $asked = [Activator]::CreateInstance($locks, $true); $host0 = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost', $true); $switch = $host0.GetField('RecordedLocks', $any); $odd = @()
    function Both([string]$At) { $plain = "$($host0.GetMethod('LaunchPhaseHeld', $any).Invoke($null, @($At))) $($host0.GetMethod('LockStillHeld', $any).Invoke($null, @($At)))"; $switch.SetValue($null, $asked); try { $fast = "$($host0.GetMethod('LaunchPhaseHeld', $any).Invoke($null, @($At))) $($host0.GetMethod('LockStillHeld', $any).Invoke($null, @($At)))" } finally { $switch.SetValue($null, $null) }; return "$plain / $fast" }
    Check ($null -eq $switch.GetValue($null)) 'a run that records no frames asks for its locks as before'
    if ((Both $root) -cne 'False False / False False') { $odd += 'neither file' }
    $a = [IO.File]::Open($live, 'Create', 'ReadWrite', 'Read'); $b = [IO.File]::Open($gate, 'Create', 'ReadWrite', 'None')
    try { if ((Both $root) -cne 'True True / True True') { $odd += 'both held' }; $a.Dispose(); if ((Both $root) -cne 'False True / False True') { $odd += 'settlement' }; $b.Dispose(); if ((Both $root) -cne 'False False / False False') { $odd += 'both let go' } } finally { $a.Dispose(); $b.Dispose() }
    $a = [IO.File]::Open($live, 'Open', 'ReadWrite', 'Read'); $b = [IO.File]::Open($gate, 'Open', 'ReadWrite', 'None'); try { foreach ($other in (Join-Path $folder 'elsewhere\runtime-evidence\run-01'), 'C:\', '') { if ((Both $other) -cne 'False False / False False') { $odd += "another root '$other'" } }; if ((Both $root) -cne 'True True / True True') { $odd += 'back again' } } finally { $a.Dispose(); $b.Dispose() }
    Check ($odd.Count -eq 0) ('a recorded run gets the same answers about both locks as any other run' + $(if ($odd.Count) { ': not ' + ($odd -join ', ') }))
    # The names of the files of custody follow the run and both roots.
    $named = [Activator]::CreateInstance($kmc.GetType('KingmakerMountedCombat.Diagnostics.CustodyNames', $true), $true); function Names([string]$Evidence, [string]$Saves, [string]$Run) { [void]$named.GetType().GetMethod('For', $any).Invoke($named, @($Evidence, $Saves, $Run)); return @('State','Launch','Pinned','Owner' | ForEach-Object { ([string]$named.GetType().GetProperty($_, $any).GetValue($named)).Substring($lab.Length + 1) }) -join ' ' }
    $saves = Join-Path $lab 'saves\one\root'; $first = 'runtime-state\run-transactions\run-01.json runtime-evidence\run-01\orchestration.json runtime-evidence\run-01\runtime-request.json saves\one\owner.json'
    Check ((Names $root $saves 'run-01') -ceq $first -and (Names $root $saves 'run-01') -ceq $first -and (Names $root (Join-Path $lab 'saves\two\root') 'run-01') -ceq $first.Replace('one', 'two')) 'the files of custody are named after the run and its save root'
    [void](Names $root $saves 'run-01'); Check ((Reason { Names $root $saves 'run-02' }) -like '*Missing transaction lock*' -and (Reason { Names $root $saves 'run-02' }) -like '*Missing transaction lock*') 'another run at the same place is refused, every time'
    Check ((Names (Join-Path $lab 'runtime-evidence\run-02') $saves 'run-02') -ceq $first.Replace('run-01', 'run-02') -and (Reason { Names (Join-Path $lab 'other\run-02') $saves 'run-02' }) -like '*Missing transaction lock*') 'and another run at its own place has its own files'
    # Who gets the quiet way: the admission itself decides, before its first check, and only for a run that records frames.
    $admission = $kmc.GetType('KingmakerMountedCombat.Diagnostics.CavalierCombatFixtureAdmission', $true).GetMethod('Recorded', $any); $odd = @()
    foreach ($run in 'cav08-plan-world-use-01','cav08-plan-frames-stack-07','cav01-own-01','') { if ($null -ne $admission.Invoke($null, @($run)) -or $null -ne $switch.GetValue($null)) { $odd += "'$run'" } }
    foreach ($run in 'cav08-plan-frames-idle-01','cav08-plan-frames-stack-01','cav07-plan-frames-stack-06') { try { if ($null -eq $admission.Invoke($null, @($run)) -or $null -eq $switch.GetValue($null)) { $odd += $run } } finally { $switch.SetValue($null, $null) } }
    # The compiled constructor, with requests that hold nothing but their run and so fail their first live check: by then the choice has been made.
    $asks = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeRequest', $true); $made = $kmc.GetType('KingmakerMountedCombat.Diagnostics.CavalierCombatFixtureAdmission', $true).GetConstructors($any)[0]
    foreach ($case in @('cav08-plan-frames-stack-01', $true), @('cav08-plan-world-use-01', $false)) {
        $ask = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($asks); $asks.GetProperty('RunId', $any).SetValue($ask, $case[0], $null); $is = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($made.DeclaringType); $said = Reason { $made.Invoke($is, [object[]]@($ask, $null, $null, $null, $null, $null)) }
        if ($null -eq $said -or ($null -ne $switch.GetValue($null)) -ne $case[1] -or ($null -ne $made.DeclaringType.GetField('frames', $any).GetValue($is)) -ne $case[1]) { $odd += "the constructor for $($case[0])" }; $switch.SetValue($null, $null) }
    Check ($odd.Count -eq 0) ('only a recorded run is given the quiet custody, before its first check' + $(if ($odd.Count) { ': not ' + ($odd -join ', ') }))
    # One thousand frames of custody, four files and both locks as the plan and the admission ask for them, leave no garbage.
    $four = [Activator]::CreateInstance($files, $any, $null, @(4, 1), $null); $paths = [string[]]@(0..3 | ForEach-Object { $at = Join-Path $folder "custody-$_.json"; [IO.File]::WriteAllText($at, ('{"n":"' + ('z' * (3000 * ($_ + 1))) + '"}')); $at })
    $holder = [IO.File]::Open($gate, 'Open', 'ReadWrite', 'None'); $launching = [IO.File]::Open($live, 'Open', 'ReadWrite', 'Read'); $switch.SetValue($null, $asked)
    try {
        $lookAt = [Delegate]::CreateDelegate([Action[int,string]], $four, $files.GetMethod('Look', $any)); $isHeld = [Delegate]::CreateDelegate([Func[string,bool]], $host0.GetMethod('LockStillHeld', $any)); $isLive = [Delegate]::CreateDelegate([Func[string,bool]], $host0.GetMethod('LaunchPhaseHeld', $any))
        [KmcFramePlayer]::Custody($lookAt, $isLive, $isHeld, $paths, $root, 10); [GC]::Collect(); $was = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize
        $locked = [KmcFramePlayer]::Custody($lookAt, $isLive, $isHeld, $paths, $root, 1000); [GC]::Collect(); $made = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize - $was
    } finally { $switch.SetValue($null, $null); $holder.Dispose(); $launching.Dispose() }
    Check ($locked -eq 1000 -and $made -lt 100000) "1,000 frames of custody leave no garbage of their own ($made bytes with the test's own calls)"

    # ---- the readers, on one sound recording of each workload and on spoiled ones
    $spans = $script:KmcFrameSpans
    # Made-up numbers of a sound run: 30 ms frames for a little more than the window, one collection every ten seconds.
    function New-Lines([string]$Workload, [hashtable]$Id, [bool]$Mounted) {
        $n = 4000; $at = 5000000L; $out = New-Object 'System.Collections.Generic.List[string]'; $state = $(if ($Mounted) { 32 } else { 0 }) + $(if ($Workload -ceq 'fight') { 2 } else { 0 })
        $tail = (@(foreach ($s in $spans) { switch -CaseSensitive ($s) { 'update' { '1,3000,1000' } 'host' { '1,900,800' } 'shield' { '2,200,200' } default { '1,50,50' } } }) -join ',')
        for ($i = 0; $i -lt $n; $i++) {
            $walk = $Workload -ceq 'walk' -and ($i % 200) -ge 10; $orders = if ($Workload -ceq 'walk') { 6 + [Math]::Floor($i / 200) } else { 0 }
            $out.Add((@($i, (7000 + $i), $at, 30000, [Math]::Floor($i / 333), (400000000 + ($i % 333) * 100000), $state, $(if ($walk) { 5 } else { 0 }), $(if ($walk) { 500 } else { 0 }), $(if ($Mounted) { 200 } else { -1 }), $orders, 40) -join ',') + ',' + $tail); $at += 300000
        }
        $first = '# kmc-frames 1 ' + (@(foreach ($k in 'run','token','commit','dll','mvid','plan','workload') { "$k=$($Id[$k])" }) -join ' ') + " frequency=10000000 rows=$n"
        return ,(@($first, $script:KmcFrameColumns) + $out.ToArray() + @("close,$(7000 + $n),$at,$([Math]::Floor($n / 333)),400000000,$n"))
    }
    $sound = @{}
    function Get-Sound([string]$Name) {
        if ($sound.ContainsKey($Name)) { return $sound[$Name] }
        $selection = Get-KmcCavalierPlanSelection "cav08-plan-$Name-01"; $plan = ConvertFrom-Json -InputObject $selection.text; $work = [string]@($plan.steps | Where-Object { $_.do -ceq 'record' })[0].workload; $mounted = $Name -cin 'frames-mounted','frames-fight','frames-stack'
        $id = @{ run = "cav08-plan-$Name-01"; token = ('a' * 64); commit = ('b' * 40); dll = ('c' * 64); mvid = '00000000-0000-0000-0000-000000000001'; plan = $selection.sha256; workload = $work }
        $party = @('owner','ownerMount','main','rider','riderMount'); $moved = [ordered]@{}; foreach ($u in $party) { $moved[$u] = $(if ($work -ceq 'walk') { @(380.0, 0.3) } else { @(0.0, 120.0) }) }
        $conditions = @{ area = 'x'; screen = @(1280, 720, 60, 'Windowed'); frameCap = -1; vSync = 0; quality = 3; textures = 0; background = $true; fixedDelta = 0.02; machine = 'm'; mods = @(@{ id = 'KingmakerMountedCombat'; version = '0.3.7' }); units = 9; pets = @('owner:ownerMount:Medium','ownerMount:none:Large','main:none:Medium','rider:riderMount:Medium','riderMount:none:Large'); actors = @($party | ForEach-Object { "${_}:$('a' * 32):3" }); buffs = @($party | ForEach-Object { "${_}:0:" })
            cavalier = @{ state = 'Registered'; privatelyPublished = $false; ordinaryOffer = $true; offered = $false; rotation = 9; stockOffered = 9; patches = $null; refusal = $null } }
        $legs = @(if ($work -ceq 'walk') { foreach ($i in 0..24) { @{ f = 6000 + $i * 200; armed = $i -gt 4; took = @($party | Where-Object { -not $mounted -or $_ -cne 'rider' }); short = @(@(0.2) * (5 - [int]$mounted)); aside = @(@(0.1) * (5 - [int]$mounted)); commands = @(1..(5 - [int]$mounted) | ForEach-Object { 5000 + $i * 10 + $_ }); by = @($party | Where-Object { -not $mounted -or $_ -cne 'rider' }); others = 0; seconds = 6.0; gap = 3.0 } } })
        $result = @{ workload = $work; party = $party; selected = $party; pair = $(if ($mounted) { @('rider','riderMount') } else { $null }); arena = @(@(0,0,0), @(11,0,0)); order = @('t-long', 1); places = @(foreach ($x in 0, 20) { $p = [ordered]@{}; $n = 0; foreach ($u in $party) { $n++; $p[$u] = @(($x + $n), 0, 0) }; $p }); route = @(@(0,0,0), @(24,0,0), 24.0); conditions = $conditions; conditionsAfter = $conditions; warmup = 30.01; reselected = 0; modWindow = @{ found = $true; open = $false }; legs = $legs; moved = $moved; pairTicks = 3.0
            camera = @{ at = @(1,2,3); turn = 0.0; zoom = 30.0; drift = 0.0; turned = 0.0; zoomed = 0.0; shaken = 0.0; shaking = 0; lens = @(1,5,3) }; file = @{ name = 'cavalier-frames.csv'; bytes = 0; sha256 = ''; rows = 4000 } }
        $n = 0; $events = @(if ($work -ceq 'fight') { foreach ($i in -5..24) { foreach ($by in 'rider','riderMount') { $n++; @{ n = $n; f = 7080 + $i * 160; k = 'attack'; step = 'window'; by = $by; to = 't-long'; opportunity = $false; order = 1000 + $n; t = 100.0 + $i * 6 } } } }
            if ($work -ceq 'fight') { foreach ($k in 1..60) { @{ n = 100 + $k; f = 7000; k = 'command'; step = 'window'; unit = @('riderMount','rider')[$k % 2]; phase = 'act'; to = 't-long'; type = 'MountedPairAttackCommand'; command = 1000 + $k; t = 100.0 } } }
            if ($work -ceq 'walk') { foreach ($i in 0..24) { foreach ($by in @($party | Where-Object { -not $mounted -or $_ -cne 'rider' })) { $n++; @{ n = $n; f = 6001 + $i * 200; k = 'command'; step = 'window'; unit = $by; phase = 'start'; type = 'UnitMoveTo'; command = 5000 + $i * 10 + 1 + ($n - 1) % (5 - [int]$mounted); t = 100.0 + $i * 6 } } } })
        $sound[$Name] = @{ lines = (New-Lines $work $id $mounted); json = (ConvertTo-Json -Depth 12 -Compress -InputObject @{ request = @{ runId = $id.run; scenario = 'cavalier-plan'; transactionToken = $id.token; commit = $id.commit; branch = 'codex/x'; productVersion = '0.3.10'; dllSha256 = $id.dll; dllMvid = $id.mvid; evidenceRoot = $folder; cavalierPlan = @{ sha256 = $id.plan } }
            party = $party; plan = $plan; recorder = @{ released = $true; complete = $true; fault = $null }; events = $events; steps = @(@{ id = 'window'; do = 'record'; t = 98.0; done = @{ t = 252.0 }; result = $result }) }) }
        return $sound[$Name]
    }
    function Case([string]$Name, [scriptblock]$Body) { & $Body }
    # The loader's own list as the game writes it, and its line among the run's artifacts.
    function New-Loaded($Request, [object[]]$Entries) {
        $list = [ordered]@{ schemaVersion = 1; evidenceKind = 'runtime-loader-inventory' }; foreach ($k in 'runId','scenario','branch','commit','productVersion','dllSha256','dllMvid') { $list[$k] = $Request.$k }
        $list.createdAtUtc = '2026-12-31T10:00:00Z'; $list.status = 'PASS'; $list.observations = @{ modEntries = @($Entries | ForEach-Object { @{ id = $_[0]; enabled = $_[1]; active = $_[2] } }) }; $list.errors = @(); return [pscustomobject]$list }
    function Write-Loaded($List) { $at = Join-Path $folder 'runtime-loader-inventory.json'; [IO.File]::WriteAllText($at, (ConvertTo-Json -Depth 6 -InputObject $List)); return @{ relativePath = 'runtime-loader-inventory.json'; kind = 'runtime-loader-inventory'; length = (Get-Item -LiteralPath $at).Length; sha256 = (Get-FileHash -LiteralPath $at).Hash.ToLowerInvariant() } }
    # Change works on the run and Lines on the file. Unless Stale is set, the run tells the changed file's own size and hash, so that the reader has to find the defect itself.
    function Test-Frames([string]$Name, [string]$What, [string]$Refusal, [scriptblock]$Change = { }, [scriptblock]$Lines = $null, [switch]$Stale) {
        $good = Get-Sound $Name; $run = ConvertFrom-Json -InputObject $good.json; $text = [string[]]$good.lines.Clone(); if ($Lines) { $text = @(& $Lines $text) }
        $file = Join-Path $folder 'cavalier-frames.csv'; [IO.File]::WriteAllText($file, (($text -join "`n") + "`n")); $told = @($run.steps)[0].result.file
        if ($Stale) { $told.bytes = 1; $told.sha256 = 'e' * 64 } else { $told.bytes = (Get-Item -LiteralPath $file).Length; $told.sha256 = (Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant() }
        [IO.File]::WriteAllText((Join-Path $folder 'runtime-artifacts.json'), (ConvertTo-Json -Depth 5 -InputObject @{ schemaVersion = 1; scenario = 'cavalier-plan'; createdAtUtc = '2026-12-31T10:00:00Z'; runId = $run.request.runId; artifacts = @((Write-Loaded (New-Loaded $run.request @(, @('KingmakerMountedCombat', $true, $true)))), @{ relativePath = 'cavalier-frames.csv'; kind = 'cavalier-frames'; length = $told.bytes; sha256 = $told.sha256 }) }))
        & $Change $run $run.steps[0].result; $said = Reason { & (Join-Path $PSScriptRoot "runtime/cavalier-plans/$Name.assert.ps1") $run }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said }) ("${Name}: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (!$Refusal -and $said)) { " (said: $said)" }))
    }
    function Cell([string[]]$Text, [int]$Row, [string]$Column, [string]$Value) { $cells = $Text[$Row + 2] -split ','; $cells[[Array]::IndexOf(($script:KmcFrameColumns -split ','), $Column)] = $Value; $Text[$Row + 2] = $cells -join ','; return $Text }
    foreach ($name in 'frames-idle','frames-foot','frames-mounted','frames-fight','frames-stack') { Test-Frames $name 'a sound recording' '' }
    Test-Frames 'frames-stack' 'a second mod beside the one that was to be alone' 'without another mod' { param($run, $r) foreach ($c in $r.conditions, $r.conditionsAfter) { $c.mods = @($c.mods) + [pscustomobject]@{ id = 'Other'; version = '2.0' } } }
    foreach ($c in @('actors', "rider:$('a' * 32):3", 'rider::3'), @('actors', "rider:$('a' * 32):3", "rider:$('a' * 32)"), @('pets', 'rider:riderMount:Medium', 'rider:stranger:Medium'), @('buffs', 'rider:0:', 'rider:2:aa'), @('buffs', 'rider:0:', 'rider:1:aa'), @('buffs', 'rider:0:', 'rider:0:+'), @('buffs', 'rider:0:', "rider:2:$('b' * 32)"), @('buffs', 'rider:0:', "rider:2:$('c' * 32)+$('b' * 32)")) { Test-Frames 'frames-stack' "$($c[0]) that tell '$($c[2])'" "The $($c[0]) tell" ([scriptblock]::Create("param(`$run, `$r) `$r.conditionsAfter.$($c[0]) = @(`$r.conditionsAfter.$($c[0]) | ForEach-Object { if (`$_ -ceq '$($c[1])') { '$($c[2])' } else { `$_ } })")) }
    foreach ($pair in "'rider', '', 'riderMount'", "'riderMount', 'rider'", "'rider'", '$null') { Test-Frames 'frames-mounted' "the pair $pair" 'The mounted pair is' ([scriptblock]::Create("param(`$run, `$r) `$r.pair = @($pair)")) }
    foreach ($pair in "@('')", "@('rider', 'riderMount')", "''") { Test-Frames 'frames-foot' "the pair $pair of a party on foot" 'The mounted pair is' ([scriptblock]::Create("param(`$run, `$r) `$r.pair = $pair")) }
    foreach ($bad in "version = @('1.0')", "id = @('KingmakerMountedCombat')", "version = ' '", 'version = 1') { Test-Frames 'frames-foot' "a mod whose $bad" 'without its name or version' ([scriptblock]::Create("param(`$run, `$r) foreach (`$c in `$r.conditions, `$r.conditionsAfter) { `$c.mods[0].$bad }")) }
    Test-Frames 'frames-stack' 'buffs of the game and of another mod' '' { param($run, $r) foreach ($c in $r.conditions, $r.conditionsAfter) { $c.buffs = @($c.buffs | ForEach-Object { if ($_ -ceq 'rider:0:') { "rider:2:$('b' * 32)+$('c' * 32)#more:1" } else { $_ } }) } }
    Test-Frames 'frames-stack' 'one line for two of the party' 'each of the party once' { param($run, $r) foreach ($c in $r.conditions, $r.conditionsAfter) { $c.actors = @($c.actors | Where-Object { $_ -cnotlike 'main:*' -and $_ -cnotlike 'owner:*' }) + "main,owner:$('a' * 32):3" } }
    Test-Frames 'frames-foot' 'a mod without its version' 'without its name or version' { param($run, $r) foreach ($c in $r.conditions, $r.conditionsAfter) { $c.mods[0].version = '' } }
    foreach ($field in 'actors','pets','buffs') { foreach ($at in 'conditions','conditionsAfter') { Test-Frames 'frames-stack' "$field without the main character in the $at" 'each of the party once' ([scriptblock]::Create("param(`$run, `$r) `$r.$at.$field = @(`$r.$at.$field | Where-Object { `$_ -cnotlike 'main:*' })")) } }
    $foot = 'frames-foot'
    foreach ($key in 'transactionToken','commit','dllSha256','dllMvid') { Test-Frames $foot "a file of another $key" 'belongs to another' { param($run) $run.request.$key = 'f' * 40 } }
    Test-Frames $foot 'a file of another runId' 'identity does not match' { param($run) $run.request.runId = 'f' * 40 }
    $list = Join-Path $folder 'runtime-artifacts.json'
    Test-Frames $foot 'a run without a list of its artifacts' 'no list of its artifacts' { Remove-Item -LiteralPath $list }
    Test-Frames $foot 'a list of another scenario' 'identity does not match' { [IO.File]::WriteAllText($list, [IO.File]::ReadAllText($list).Replace('cavalier-plan', 'cavalier-own-cold')) }
    Test-Frames $foot 'a list without its schema' 'runtime artifact manifest' { [IO.File]::WriteAllText($list, ([IO.File]::ReadAllText($list) -replace '"schemaVersion":\s*1', '"other": 1')) }
    Test-Frames $foot 'a list with a second artifact that is not allowed' 'outside the exact allowlist' { $o = ConvertFrom-Json ([IO.File]::ReadAllText($list)); $o.artifacts = @($o.artifacts) + (ConvertFrom-Json (ConvertTo-Json $o.artifacts[0])); $o.artifacts[1].relativePath = 'more.csv'; [IO.File]::WriteAllText($list, (ConvertTo-Json -Depth 5 $o)) }
    Test-Frames $foot 'a list with another hash' 'do not match the manifest' { [IO.File]::WriteAllText($list, ([IO.File]::ReadAllText($list) -replace '"sha256":\s*"[0-9a-f]{8}', '"sha256": "00000000')) }
    Test-Frames $foot 'a file of another plan' 'belongs to another plan' { param($run) $run.request.cavalierPlan.sha256 = 'f' * 64 }
    Test-Frames $foot 'a file with another hash than the run told' 'not the one its run wrote' -Stale
    Test-Frames $foot 'a file whose end was moved away' 'clock and the recorder' -Lines { param($t) $c = $t[-1] -split ','; $c[2] = [string]([long]$c[2] + 100000000); $t[-1] = $c -join ','; $t }
    Test-Frames $foot 'a frame shorter than the plan engine''s part of it' 'longer than it left' -Lines { param($t) Cell (Cell $t 10 'host_in' '5000') 10 'host_ex' '5000' }
    Test-Frames $foot 'an update that claims the time of its parts' 'longer than it left' -Lines { param($t) Cell $t 10 'update_ex' '3000' }
    Test-Frames $foot 'a plan engine that claims the time of its parts' 'parts of the plan engine' -Lines { param($t) Cell $t 10 'host_ex' '900' }
    foreach ($span in 'controls','persistence','saddles','shield','custody','trace','pairs','observer','turn') { Test-Frames $foot "a build that never came to $span" "The time of $span is missing" -Lines ([scriptblock]::Create("param(`$t) foreach (`$k in 0..3999) { `$t = Cell (Cell (Cell `$t `$k '${span}_n' '0') `$k '${span}_in' '0') `$k '${span}_ex' '0' }; `$t")) }
    Test-Frames $foot 'more walkers than there are' 'movement is impossible' -Lines { param($t) Cell $t 100 'moving' '6' }
    Test-Frames $foot 'walkers that covered no way' 'movement is impossible' -Lines { param($t) Cell $t 100 'moved_mm' '0' }
    Test-Frames $foot 'ways that do not add up' 'way of each unit' { param($run, $r) $r.moved.main = @(500.0, 0.3) }
    Test-Frames $foot 'a view that shook' 'view shook' { param($run, $r) $r.camera.shaken = 0.3 }
    Test-Frames $foot 'an order that is no walk' 'no part of this workload' { param($run) $run.events[3].type = 'UnitUseAbility' }
    Test-Frames $foot 'more calls than can be counted' 'is impossible' -Lines { param($t) Cell $t 10 'pairs_n' '65536' }
    Test-Frames $foot 'a view that was zoomed' 'camera moved' { param($run, $r) $r.camera.zoomed = 3.0 }
    Test-Frames $foot 'a file of another workload' 'belongs to another workload' -Lines { param($t) $t[0] = $t[0].Replace('workload=walk', 'workload=idle'); $t }
    Test-Frames $foot 'a run of another workload' 'not walk' { param($run, $r) $r.workload = 'idle' }
    Test-Frames $foot 'a short window' 'The window lasted' -Lines { param($t) $k = 3000; $close = $t[$k + 2] -split ','; @($t[0].Replace('rows=4000', "rows=$k")) + $t[1..($k + 1)] + @("close,$($close[1]),$($close[2]),$($close[4]),400000000,$k") } -Change { param($run, $r) $r.file.rows = 3000 }
    Test-Frames $foot 'a window longer than its plan' 'went on after' { param($run) @($run.plan.steps | Where-Object { $_.do -ceq 'record' })[0].seconds = 119 }
    Test-Frames $foot 'a file cut off at the end' 'closing row' -Lines { param($t) @($t[0].Replace('rows=4000', 'rows=3999')) + $t[1..($t.Count - 2)] }
    Test-Frames $foot 'a file that names more rows' 'rows it names' -Lines { param($t) $t[0] = $t[0].Replace('rows=4000', 'rows=4001'); $t }
    Test-Frames $foot 'a dropped row' 'dropped, repeated' -Lines { param($t) @($t[0].Replace('rows=4000', 'rows=3999')) + $t[1..99] + $t[101..($t.Count - 2)] + $t[-1].Replace(',4000', ',3999') }
    Test-Frames $foot 'a repeated frame' 'dropped or repeated' -Lines { param($t) Cell $t 50 'frame' '7049' }
    Test-Frames $foot 'a missing frame before the end' 'dropped or repeated' -Lines { param($t) $t[-1] = $t[-1].Replace('close,11000', 'close,11001'); $t }
    Test-Frames $foot 'a clock that runs back' 'runs back' -Lines { param($t) Cell $t 50 'start' '5000001' }
    Test-Frames $foot 'a clock unlike the game''s' 'clock and the recorder' -Lines { param($t) foreach ($i in 0..3999) { $t[$i + 2] = $t[$i + 2].Replace(',30000,', ',15000,') }; $t }
    Test-Frames $foot 'a collection counter that falls' 'memory counters' -Lines { param($t) Cell $t 3000 'gc' '1' }
    Test-Frames $foot 'a number that is none' 'no whole number' -Lines { param($t) Cell $t 10 'heap' '1.5' }
    Test-Frames $foot 'too many rows' 'overflowed' -Lines { param($t) $t[0] = $t[0].Replace('rows=4000', 'rows=40001'); @($t[0..4001]) + @('0') * 36001 + $t[-1] }
    Test-Frames $foot 'other columns' 'other columns' -Lines { param($t) $t[1] = $t[1] + ',more'; $t }
    Test-Frames $foot 'a call longer than its frame' 'is impossible' -Lines { param($t) Cell $t 10 'pairs_in' '400000' }
    Test-Frames $foot 'more time alone than in all' 'is impossible' -Lines { param($t) Cell $t 10 'pairs_ex' '60' }
    Test-Frames $foot 'a frame without the plan engine' 'The time of host is missing' -Lines { param($t) foreach ($part in 'host','custody','trace') { foreach ($c in '_n','_in','_ex') { $t = Cell $t 10 "$part$c" '0' } }; $t }
    foreach ($bit in 'paused','loading','turns','scaled','otherMode') { $value = $script:KmcFrameState[$bit]; Test-Frames $foot "a frame that was $bit" "was $bit" -Lines ([scriptblock]::Create("param(`$t) Cell `$t 10 'state' '$value'")) }
    Test-Frames 'frames-stack' 'a run whose mod window was closed already' '' { param($run, $r) $r.modWindow.found = $false }
    Test-Frames 'frames-stack' 'one frame under the mod loader''s window' 'open in 1 recorded frame' -Lines { param($t) Cell $t 10 'state' '288' }
    foreach ($bad in '$r.PSObject.Properties.Remove("modWindow")', '$r.modWindow = $null', '$r.modWindow.open = $true', '$r.modWindow.open = $null', '$r.modWindow.open = "False"', '$r.modWindow.PSObject.Properties.Remove("open")', '$r.modWindow.PSObject.Properties.Remove("found")') {
        Test-Frames 'frames-stack' "a run with $bad" 'was not closed for the whole window' ([scriptblock]::Create("param(`$run, `$r) $bad")) }
    Test-Frames $foot 'a window that lost the focus' 'focus' -Lines { param($t) Cell $t 10 'state' '8' }
    Test-Frames $foot 'a fight on the way' 'were in combat' -Lines { param($t) Cell $t 10 'state' '2' }
    Test-Frames $foot 'a rider in the saddle' 'say otherwise who rides' -Lines { param($t) Cell $t 10 'state' '32' }
    Test-Frames $foot 'a pair that the plan does not have' 'The mounted pair' { param($run, $r) $r.pair = @('rider','riderMount') }
    Test-Frames 'frames-mounted' 'one name for both of the pair' 'The mounted pair' { param($run, $r) $r.pair = @('rider,riderMount') }
    Test-Frames $foot 'one name for two of the party' 'not the plan' { param($run, $r) $r.party = @('main','owner,ownerMount','rider','riderMount') }
    Test-Frames $foot 'a version that is no text' 'without its name or version' { param($run, $r) foreach ($c in $r.conditions, $r.conditionsAfter) { $c.mods[0].version = $false } }
    Test-Frames $foot 'a party without its animal' 'not the plan' { param($run, $r) $r.party = @($r.party | Where-Object { $_ -cne 'riderMount' }) }
    Test-Frames $foot 'a camera that moved' 'camera moved' { param($run, $r) $r.camera.drift = 0.4 }
    Test-Frames $foot 'a changed frame cap' 'frameCap changed' { param($run, $r) $r.conditionsAfter.frameCap = 60 }
    Test-Frames $foot 'a class still published' 'not registered and withdrawn' { param($run, $r) $r.conditions.cavalier.privatelyPublished = $true; $r.conditionsAfter.cavalier.privatelyPublished = $true }
    Test-Frames $foot 'a short warm-up' 'warm-up' { param($run, $r) $r.warmup = 12.0 }
    Test-Frames $foot 'hooks left behind' 'take back its hooks' { param($run) $run.recorder.released = $false }
    Test-Frames $foot 'a recorder that failed' 'take back its hooks' { param($run) $run.recorder.fault = 'more than 40000 frames' }
    Test-Frames $foot 'an order that one of them did not take' 'rider did not take the order' { param($run, $r) $r.legs[3].took = @($r.legs[3].took | Where-Object { $_ -cne 'rider' }); $r.legs[3].short = @(0.2, 0.2, 0.2, 0.2) }
    Test-Frames $foot 'somebody stuck on the way' 'stopped 14 m' { param($run, $r) $r.legs[3].gap = 14.0 }
    Test-Frames $foot 'a move that came and went between two looks' 'walked by another order' { param($run) @($run.events)[7].command = 9999 }
    Test-Frames $foot 'an order that does not tell who carries it out' 'does not tell who' { param($run, $r) $r.legs[3].PSObject.Properties.Remove('by') }
    Test-Frames $foot 'a command carried out by another member of the party' "was carried out by 'main'" { param($run, $r) $r.legs[3].by[0] = 'main' }
    Test-Frames $foot 'a command carried out by nobody of the plan' "was carried out by ''" { param($run, $r) $r.legs[3].by[1] = $null }
    Test-Frames $foot 'two who changed their commands' 'by the command of' { param($run) $e = @($run.events | Where-Object { $_.k -ceq 'command' }); $one = $e[5].command; $e[5].command = $e[6].command; $e[6].command = $one }
    Test-Frames $foot 'a known command carried out by a stranger' "'stranger' walked at frame" { param($run) @($run.events | Where-Object { $_.k -ceq 'command' })[5].unit = 'stranger' }
    Test-Frames $foot 'a known command told of nobody' "'' walked at frame" { param($run) @($run.events | Where-Object { $_.k -ceq 'command' })[5].unit = $null }
    Test-Frames $foot 'a known command that ends for a stranger after the window' "'stranger' walked at frame" { param($run) $e = @($run.events | Where-Object { $_.k -ceq 'command' })[5]; $more = ConvertFrom-Json (ConvertTo-Json $e); $more.unit = 'stranger'; $more.step = 'finish'; $more.phase = 'end'; $run.events = @($run.events) + $more }
    Test-Frames $foot 'an order of the party after the window' '' { param($run) $e = @($run.events | Where-Object { $_.k -ceq 'command' })[5]; $more = ConvertFrom-Json (ConvertTo-Json $e); $more.command = 99998; $more.step = 'finish'; $run.events = @($run.events) + $more }
    Test-Frames $foot 'a stranger with a command of their own' '' { param($run) $e = @($run.events | Where-Object { $_.k -ceq 'command' })[5]; $more = ConvertFrom-Json (ConvertTo-Json $e); $more.unit = 'stranger'; $more.command = 99999; $run.events = @($run.events) + $more }
    Test-Frames $foot 'one command told for two' 'is told twice' { param($run, $r) $r.legs[3].commands[1] = $r.legs[3].commands[0] }
    Test-Frames $foot 'one command told again in a later order' 'is told twice' { param($run, $r) $r.legs[4].commands[0] = $r.legs[3].commands[0] }
    Test-Frames 'frames-mounted' 'a mount''s command carried out by the rider' "was carried out by 'rider'" { param($run, $r) $k = [Array]::IndexOf(@($r.legs[3].took), 'riderMount'); $r.legs[3].by[$k] = 'rider' }
    Test-Frames 'frames-mounted' 'a rider who walked beside the mount' 'others than the party' { param($run, $r) $l = $r.legs[3]; $l.took = @($l.took) + 'rider'; $l.short = @($l.short) + 0.1; $l.aside = @($l.aside) + 0.1; $l.commands = @($l.commands) + 1; $l.by = @($l.by) + 'rider' }
    Test-Frames $foot 'a second move in one leg' 'by another order' { param($run, $r) $r.legs[3].others = 1 }
    Test-Frames $foot 'a goal beside the formation' 'another place than the formation' { param($run, $r) $r.legs[3].aside = @(0.1, 0.1, 3.0, 0.1, 0.1) }
    Test-Frames $foot 'a goal of nobody''s place' 'another place than the formation' { param($run, $r) $r.legs[3].aside = @(0.1, 0.1, -1.0, 0.1, 0.1) }
    Test-Frames $foot 'one who stopped away from the place in the formation' 'main stopped 7 m' { param($run, $r) $r.legs[3].short = @(0.2, 0.2, 7.0, 0.2, 0.2) }
    Test-Frames $foot 'an order that does not tell where they stopped' 'does not tell where' { param($run, $r) $r.legs[3].short = @(0.2) }
    Test-Frames $foot 'a party of which one was not selected' 'Selected were' { param($run, $r) $r.selected = @($r.selected | Where-Object { $_ -cne 'main' }) }
    Test-Frames $foot 'a party with a stranger selected' 'Selected were' { param($run, $r) $r.selected = @($r.selected) + 'stranger' }
    Test-Frames $foot 'an order cell that is one too high' 'not the ones the run tells of' -Lines { param($t) Cell $t 150 'orders' '7' }
    Test-Frames $foot 'orders told out of their order' 'after a later one' { param($run, $r) $r.legs[10].f = 7800 }
    Test-Frames $foot 'orders that the run does not tell of' 'not the ones' { param($run, $r) $r.legs = @($r.legs | Where-Object { $_.f -ne $r.legs[10].f }) }
    Test-Frames $foot 'five who claim the stand of one' 'together longer' -Lines { param($t) foreach ($i in 0..3999) { $c = $t[$i + 2] -split ','; $c[7] = $(if ($i -ge 1000 -and $i -lt 1200) { '4' } else { '5' }); if ($c[8] -eq '0') { $c[8] = '5' }; $t[$i + 2] = $c -join ',' }; $t } -Change { param($run, $r) foreach ($u in @($r.party)) { $r.moved.$u[1] = 6.0 } }
    Test-Frames $foot 'a shield that took longer than the update' 'parts of the update' -Lines { param($t) Cell (Cell $t 10 'shield_in' '2500') 10 'shield_ex' '2500' }
    Test-Frames $foot 'a recorder and an update longer than their frame' 'longer than the frame' -Lines { param($t) Cell $t 10 'own' '299000' }
    Test-Frames $foot 'one who stood longer than the frames allow' 'do not allow' { param($run, $r) $r.moved.ownerMount = @(380.0, 1.5) }
    Test-Frames $foot 'one who stood shorter than the party' 'do not allow' { param($run, $r) $r.moved.ownerMount = @(380.0, 0.1) }
    Test-Frames $foot 'one who stood still for long' 'stood still' -Lines { param($t) foreach ($i in 1000..1329) { $t = Cell (Cell $t $i 'moving' '4') $i 'moved_mm' '500' }; foreach ($i in 1000..1009 + 1200..1209) { $t = Cell $t $i 'moved_mm' '4' }; $t } -Change { param($run, $r) $r.moved.ownerMount = @(380.0, 9.9) }
    Test-Frames $foot 'two who waited six seconds for the others' '' -Lines { param($t) foreach ($i in 1010..1199) { $t = Cell $t $i 'moving' '3' }; $t } -Change { param($run, $r) $r.moved.rider = @(380.0, 6.0); $r.moved.riderMount = @(380.0, 6.0) }
    Test-Frames $foot 'a unit that covered no ground' 'main covered only' { param($run, $r) $r.moved.main = @(12.0, 0.3); $r.moved.owner = @(748.0, 0.3) }
    Test-Frames $foot 'a party of which most stood most of the time' 'The party walked 0 %' -Lines { param($t) foreach ($i in 0..3999) { $c = $t[$i + 2] -split ','; $c[7] = '3'; if ($c[8] -eq '0') { $c[8] = '4' }; $t[$i + 2] = $c -join ',' }; $t } -Change { param($run, $r) foreach ($u in @($r.party)) { $r.moved.$u[1] = 6.0 } }
    Test-Frames $foot 'a party that stopped early' 'stood still' -Lines { param($t) foreach ($i in 2000..3999) { $c = $t[$i + 2] -split ','; $c[7] = '0'; $c[8] = '0'; $t[$i + 2] = $c -join ',' }; $t } -Change { param($run, $r) foreach ($u in @($r.party)) { $r.moved.$u = @(190.0, 60.0) } }
    Test-Frames $foot 'too few orders' 'new orders' -Lines { param($t) foreach ($i in 0..3999) { $c = $t[$i + 2] -split ','; $c[10] = '6'; $t[$i + 2] = $c -join ',' }; $t } -Change { param($run, $r) $r.legs = @($r.legs)[0..5] }
    Test-Frames $foot 'an order in every frame' 'new orders' -Lines { param($t) foreach ($i in 0..3999) { $c = $t[$i + 2] -split ','; $c[10] = [string](6 + [Math]::Floor($i / 20)); $t[$i + 2] = $c -join ',' }; $t } -Change { param($run, $r) $one = @($r.legs)[0]; $r.legs = @(@($r.legs)[0..4]) + @(foreach ($k in 0..199) { $n = $one | Select-Object *; $n.f = 7000 + 20 * $k; $n.commands = @(1..5 | ForEach-Object { 90000 + 10 * $k + $_ }); $n }) }
    Test-Frames 'frames-mounted' 'a rider left behind by their mount' 'from their mount' -Lines { param($t) Cell $t 10 'residual_mm' '4000' }
    Test-Frames 'frames-mounted' 'a pair that is on foot in one frame' 'say otherwise who rides' -Lines { param($t) Cell $t 10 'state' '0' }
    Test-Frames 'frames-idle' 'a party that walked' 'The party moved' -Lines { param($t) Cell (Cell $t 10 'moved_mm' '5000') 10 'moving' '1' } -Change { param($run, $r) $r.moved.main = @(5.0, $r.moved.main[1]) }
    Test-Frames 'frames-fight' 'one strike of another command' 'by another order' { param($run) @($run.events | Where-Object { $_.k -ceq 'attack' })[20].order = 5 }
    Test-Frames 'frames-fight' 'two strikes of one swing' 'fewer swings' { param($run) $a = @($run.events | Where-Object { $_.k -ceq 'attack' }); $a[22].order = $a[20].order }
    Test-Frames 'frames-fight' 'a strike at somebody else' 'by another order' { param($run) @($run.events | Where-Object { $_.k -ceq 'attack' })[20].to = 'main' }
    Test-Frames 'frames-fight' 'strikes of another command' 'by another order' { param($run) foreach ($e in $run.events) { if ($e.k -ceq 'attack') { $e.order = 5 } } }
    Test-Frames 'frames-fight' 'a held order at somebody else' 'somebody else' { param($run, $r) $r.order[0] = 'main' }
    Test-Frames 'frames-fight' 'an ordinary attack of the rider' 'no part of this workload' { param($run) @($run.events | Where-Object { $_.k -ceq 'command' })[4].type = 'UnitAttack' }
    Test-Frames 'frames-fight' 'a blow that shook the view' '' { param($run, $r) $r.camera.shaken = 0.4; $r.camera.shaking = 90 }
    Test-Frames 'frames-fight' 'a view that stayed away' 'away from its place' { param($run, $r) $r.camera.shaken = 0.4; $r.camera.shaking = 1500 }
    Test-Frames 'frames-fight' 'another member of the party who joined' 'no part of this workload' { param($run) $run.events = @($run.events) + [pscustomobject]@{ n = 99; f = 8000; k = 'command'; step = 'window'; unit = 'main'; type = 'UnitAttack' } }
    Test-Frames 'frames-idle' 'an order in the window' 'no part of this workload' { param($run) $run.events = @([pscustomobject]@{ n = 1; k = 'command'; step = 'window'; unit = 'main' }) }
    Test-Frames 'frames-fight' 'a fight that paused' 'in combat' -Lines { param($t) Cell $t 10 'state' '32' }
    Test-Frames 'frames-fight' 'a pair that stopped striking' 's between two strikes' { param($run) $run.events = @($run.events | Where-Object { $_.k -ceq 'command' -or $_.f -lt 8000 -or $_.f -gt 8900 }) }
    Test-Frames 'frames-fight' 'a pair that struck during the warm-up only' 'struck 0 times' { param($run) foreach ($e in $run.events) { $e.f -= 4000 } }
    Test-Frames 'frames-fight' 'a pair whose blows were all answers' 'struck 0 times' { param($run) foreach ($e in $run.events) { if ($e.k -ceq 'attack') { $e.opportunity = $true } } }
    Test-Frames 'frames-fight' 'a rider away from their mount' 'from their mount' -Lines { param($t) Cell $t 10 'residual_mm' '4000' }
    Test-Frames 'frames-fight' 'an animal that never struck' 'riderMount struck' { param($run) $run.events = @($run.events | Where-Object { $_.k -ceq 'command' -or $_.by -ceq 'rider' }) }

    # ---- numbers and export
    [IO.File]::WriteAllText($path, (((Get-Sound $foot).lines -join "`n") + "`n")); $file = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound); $m = Measure-KmcFrames $file
    Check ([Math]::Abs($m.median_ms - 30) -lt 1e-9 -and $m.max_ms -eq 30 -and $m.'gt33.3_per_min' -eq 0 -and $m.gc -ceq 'counted' -and $m.collections -eq 12 -and [Math]::Abs($m.product_us - 210) -lt 1e-9 -and $m.shield_calls -eq 2) 'the numbers of a sound recording'
    # The list of long frames and the count of them are one: a frame just under the limit, one just over it, the last one, and Unity's number on the other side of the limit each time.
    $mixed = [string[]](Get-Sound $foot).lines.Clone(); $more = 0L; $took = @{ 10 = 333000L; 20 = 333001L; 30 = 600000L; 3999 = 400000L }; $unity = @{ 10 = 40000; 20 = 32157; 30 = 20000; 3999 = 30000 }
    foreach ($i in 0..3999) { $c = $mixed[$i + 2] -split ','; $c[2] = [string]([long]$c[2] + $more); if ($took.ContainsKey($i)) { $more += $took[$i] - 300000L; $c[3] = [string]$unity[$i] }; $mixed[$i + 2] = $c -join ',' }; $c = $mixed[-1] -split ','; $c[2] = [string]([long]$c[2] + $more); $mixed[-1] = $c -join ','
    $where = Join-Path $folder 'mixed.csv'; [IO.File]::WriteAllText($where, (($mixed -join "`n") + "`n")); $odd = [KmcFrameFile]::Read($where, $script:KmcFrameColumns, $script:KmcFrameBound); $list = Join-Path $folder 'mixed-long.csv'; Export-KmcLongFrames $odd $list; $told = [IO.File]::ReadAllLines($list); $m = Measure-KmcFrames $odd
    Check (($told -join ' ') -ceq 'frame,stopwatch_ms,unity_ms,gc_changed 7020,33.3001,32.157,0 7030,60.0000,20.000,0 10999,40.0000,30.000,0') "the long frames are chosen by the stopwatch alone, the last one included (said: $($told -join ' '))"
    Check ([Math]::Abs($m.'gt33.3_per_min' * $m.seconds / 60 - ($told.Count - 1)) -lt 1e-6 -and $m.max_ms -eq 60) 'as many long frames are listed as are counted, and the longest is among them'
    Check ((Reason { Export-KmcLongFrames $odd $list }) -clike '*exists*') 'a list of long frames never replaces an older one'
    $lines = [string[]](Get-Sound $foot).lines.Clone(); foreach ($i in 0..3999) { $c = $lines[$i + 2] -split ','; $c[4] = '0'; $lines[$i + 2] = $c -join ',' }; $lines[-1] = "close,11000,$(($lines[-1] -split ',')[2]),0,400000000,4000"
    [IO.File]::WriteAllText($path, (($lines -join "`n") + "`n")); $blind = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound); $m = Measure-KmcFrames $blind
    Check ($m.gc -ceq 'unknown' -and $null -eq $m.collections -and $null -eq $m.gt50_with_gc) 'a counter that never moves while the heap shrinks stays unknown'
    $export = Join-Path $folder 'walk.csv'; Export-KmcFrames $file $export; $told = [IO.File]::ReadAllLines($export)
    Check ($told.Count -eq 4001 -and $told[0] -ceq 'frame,frame_ms,gc_changed' -and $told[1] -ceq '7000,30.0000,0' -and @($told | Where-Object { $_ -clike '*,1' }).Count -eq 12) 'the export for the comparison tools'
    Check ((Reason { Export-KmcFrames $file $export }) -clike '*exists*') 'an export never replaces an older one'
    Export-KmcFrames $blind (Join-Path $folder 'blind.csv'); Check ([IO.File]::ReadAllLines((Join-Path $folder 'blind.csv'))[1] -ceq '7000,30.0000,') 'an unknown collection stays empty in the export'

    # ---- which runs may be compared
    $pairLines = (Get-Sound 'frames-mounted').lines
    function New-Entry([int]$At) {
        $side = @('b','9')[$At % 2]; $text = [string[]]$pairLines.Clone(); $run = ConvertFrom-Json -InputObject (Get-Sound 'frames-mounted').json
        $text[0] = $text[0].Replace('mounted-01', "mounted-0$($At + 1)").Replace(('a' * 64), ([string]$At * 64)).Replace(('b' * 40), ($side * 40)).Replace(('c' * 64), ($side * 64)).Replace('mvid=00000000', "mvid=0000000$side")
        $where = Join-Path $folder "pair-$At.csv"; [IO.File]::WriteAllText($where, (($text -join "`n") + "`n")); return [pscustomobject]@{ file = [KmcFrameFile]::Read($where, $script:KmcFrameColumns, $script:KmcFrameBound); row = $run.steps[0]; platform = [pscustomobject]@{ gameVersion = '2.1.7b'; ummSha256 = 'u' }; started = ([DateTimeOffset]'2026-12-31T10:00:00Z').AddMinutes(10 * $At); ended = ([DateTimeOffset]'2026-12-31T10:05:00Z').AddMinutes(10 * $At) }
    }
    function Matched([string]$What, [string]$Refusal, [scriptblock]$Change) { $six = @(0..3 | ForEach-Object { New-Entry $_ }); $six = @(& $Change $six); $said = Reason { Assert-KmcFramesMatched $six }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said }) ("comparison: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if ($said -and [string]$said -cnotlike "*$Refusal*" -or $said -and !$Refusal) { " (said: $said)" })) }
    Matched 'A B A B' '' { param($s) $s }
    Matched 'three runs' 'same number of runs' { param($s) $s[0..2] }
    Matched 'the same run twice' 'twice' { param($s) $s[0], $s[1], $s[0], $s[3] }
    Matched 'the order A B B A' 'than the first run of its side' { param($s) $s[0], $s[1], $s[3], $s[2] }
    Matched 'runs in another order than their launches' 'not launched after' { param($s) $s[2], $s[1], $s[0], $s[3] }
    Matched 'two launches at one time' 'not launched after' { param($s) $s[1].ended = $s[1].ended.AddMinutes(20); $s }
    Matched 'one build on both sides' 'the same commit' { param($s) foreach ($e in $s) { foreach ($k in 'commit','dll','mvid') { $e.file.Identity[$k] = 'x' } }; $s }
    Matched 'another plan' 'another plan' { param($s) $s[2].file.Identity['plan'] = 'x'; $s }
    Matched 'another frame cap' 'another frameCap' { param($s) $s[3].row.result.conditions.frameCap = 60; $s }
    Matched 'other mods' 'another mods' { param($s) $s[1].row.result.conditions.mods = @([pscustomobject]@{ id = 'Other'; version = '1.0' }); $s }
    Matched 'another mod loader' 'another ummSha256' { param($s) $s[1].platform.ummSha256 = 'v'; $s }
    Matched 'another camera' 'another route or view' { param($s) $s[1].row.result.camera.at[0] = 1.5; $s }
    Matched 'another route' 'another route or view' { param($s) $s[1].row.result.route[1][2] = 3.0; $s }
    Matched 'another lens' 'another route or view' { param($s) $s[1].row.result.camera.lens[1] = 5.5; $s }
    Matched 'a run without the lane' 'another route or view' { param($s) $s[1].row.result.arena = $null; $s }
    Matched 'two walks without a lane' '' { param($s) foreach ($e in $s) { $e.row.result.arena = $null }; $s }
    Matched 'another lane' 'another route or view' { param($s) $s[1].row.result.arena[1][0] = 9; $s }
    Matched 'another place in the formation' 'another route or view' { param($s) $s[1].row.result.places[1].main[2] = 2; $s }
    Matched 'a mount sent to another place because its rider is selected too' 'another route or view' { param($s) $s[0].row.result.selected = @('owner','ownerMount','main','riderMount'); $s[1].row.result.places[1].rider[2] = 3; $s }
    Matched 'the rider selected in one run and the mount in the other, with one place' '' { param($s) $s[0].row.result.selected = @('owner','ownerMount','main','riderMount'); foreach ($end in 0, 1) { $s[0].row.result.places[$end].riderMount = $s[0].row.result.places[$end].rider; $s[0].row.result.places[$end].PSObject.Properties.Remove('rider'); $s[1].row.result.places[$end].PSObject.Properties.Remove('riderMount') }; $s[1].row.result.selected = @('owner','ownerMount','main','rider'); $s }
    Matched 'a walker whose place is not told' 'where main 1 was sent' { param($s) $s[1].row.result.places[1].PSObject.Properties.Remove('main'); $s }
    Matched 'another actor' 'another actors' { param($s) $s[1].row.result.conditions.actors = @('rider:aa:4'); $s }
    Matched 'another pair' 'another pair' { param($s) $s[1].row.result.pair = @('second','secondMount'); $s }

    # ---- one build by itself and beside the machine's mods
    function Mods { return ,@($args | ForEach-Object { $id, $version = $_ -split ' '; [pscustomobject]@{ id = $id; version = $version } }) }
    function Stacked([string]$What, [string]$Refusal, [scriptblock]$Change) {
        $six = @(0..5 | ForEach-Object { $e = New-Entry $_; $full = $_ -in 1, 2, 5; $e.file.Identity['run'] = "cav0$(8 - [int]$full)-plan-frames-stack-0$(@(1, 1, 2, 2, 3, 3)[$_])"; foreach ($k in 'commit','dll','mvid') { $e.file.Identity[$k] = 'x' }
            if ($full) { $e.row.result.conditions.mods = (Mods 'CallOfTheWild 1.0' 'KingmakerMountedCombat 0.3.7' 'Other 2.0') }; $e })
        $six = @(& $Change $six); $said = Reason { Assert-KmcFramesMatched $six -Stack }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said }) ("beside other mods: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if ($said -and !($Refusal -and [string]$said -clike "*$Refusal*")) { " (said: $said)" })) }
    Stacked 'A B B A A B of one build' '' { param($s) $s }
    Stacked 'B A A B B A, which begins with the full list' '' { param($s) $n = $s[1], $s[0], $s[3], $s[2], $s[5], $s[4]; for ($i = 0; $i -lt 6; $i++) { $n[$i].started = ([DateTimeOffset]'2026-12-31T10:00:00Z').AddMinutes(10 * $i); $n[$i].ended = $n[$i].started.AddMinutes(5) }; $n }
    Stacked 'A B A B, whose order never turns' 'in turning pairs' { param($s) $s[0], $s[1], $s[3], $s[2] }
    Stacked 'two runs of one side' 'in turning pairs' { param($s) $s[0], $s[3] }
    Stacked 'the two trial runs' 'runs 01 to 03' { param($s) foreach ($i in 0, 1) { $s[$i].file.Identity['run'] = $s[$i].file.Identity['run'] -replace '01\z', '04' }; $s[0..1] }
    Stacked 'a trial run in place of a measured one' 'runs 01 to 03' { param($s) $s[5].file.Identity['run'] = 'cav07-plan-frames-stack-04'; $s }
    Stacked 'two pairs of three' 'runs 01 to 03' { param($s) $s[0..3] }
    Stacked 'a run of another plan' 'belongs to no side' { param($s) $s[1].file.Identity['run'] = 'cav08-plan-frames-mounted-02'; $s }
    Stacked 'another build on one side' 'another dll' { param($s) $s[1].file.Identity['dll'] = 'y'; $s }
    Stacked 'a mod beside the one that was to be alone' 'without another mod' { param($s) $s[3].row.result.conditions.mods = Mods 'KingmakerMountedCombat 0.3.7' 'Other 2.0'; $s }
    Stacked 'a mod without a version' 'without its name or version' { param($s) $s[1].row.result.conditions.mods[2].version = ''; $s }
    Stacked 'a full side without mods' 'had none' { param($s) $s[1].row.result.conditions.mods = Mods 'KingmakerMountedCombat 0.3.7'; $s }
    Stacked 'a list without Mounted Combat' 'does not list' { param($s) $s[1].row.result.conditions.mods = Mods 'CallOfTheWild 1.0' 'Other 2.0'; $s }
    Stacked 'a mod listed twice' 'does not list' { param($s) $s[1].row.result.conditions.mods = Mods 'KingmakerMountedCombat 0.3.7' 'Other 2.0' 'Other 2.1'; $s }
    Stacked 'another version of one mod' 'ran beside other mods' { param($s) $s[2].row.result.conditions.mods[2].version = '2.1'; $s }
    Stacked 'the same mods in another order' 'or in another order' { param($s) $m = $s[2].row.result.conditions.mods; $s[2].row.result.conditions.mods = @($m[2], $m[1], $m[0]); $s }
    Stacked 'another Mounted Combat on the full side' 'another Mounted Combat' { param($s) foreach ($i in 1, 2, 5) { $s[$i].row.result.conditions.mods[1].version = '0.3.8' }; $s }
    Stacked 'another size of the mount' 'another pets' { param($s) $s[1].row.result.conditions.pets = @('rider:riderMount:Large'); $s }
    Stacked 'another actor' 'another actors' { param($s) $s[1].row.result.conditions.actors = @('rider:aa:4'); $s }
    Stacked 'another frame cap' 'another frameCap' { param($s) $s[1].row.result.conditions.frameCap = 60; $s }
    Stacked 'another route' 'another route or view' { param($s) $s[1].row.result.route[1][2] = 3.0; $s }
    Matched 'runs of the other question as two builds' 'belongs to the comparison beside other mods' { param($s) $s[0].file.Identity['run'] = 'cav08-plan-frames-stack-03'; $s[1].file.Identity['run'] = 'cav08-plan-frames-stack-04'; $s[0..1] }
    Matched 'two sides of the other question' 'the same commit' { param($s) foreach ($e in $s) { foreach ($k in 'commit','dll','mvid') { $e.file.Identity[$k] = 'x' } }; $s }

    # ---- the launcher's verdict
    $names8 = 'runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken'
    function Verdict([string]$What, [string]$Refusal, [scriptblock]$Change) {
        $three = @(foreach ($k in 0..2) { $o = [pscustomobject]@{ status = 'PASS' }; foreach ($name in $names8) { $o | Add-Member -NotePropertyName $name -NotePropertyValue "x-$name" }; $o }); $v = $three[2]
        foreach ($pair in @('errors',@()),@('modsRestored',$true),@('saveProtectionPassed',$true),@('gameResultSha256','aa'),@('startedAtUtc','2026-12-31T03:17:13.2597325+00:00'),@('completedAtUtc','2026-12-31T03:21:43.8426806+00:00')) { $v | Add-Member -NotePropertyName $pair[0] -NotePropertyValue $pair[1] }
        & $Change $three[0] $three[1] $v; $times = $null; $said = $null; try { $times = @(Assert-KmcFrameVerdict $three[0] $three[1] $v 'aa') } catch { $said = $_.Exception.Message }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said -and $times.Count -eq 2 -and ($times[1] - $times[0]).TotalSeconds -gt 270 }) ("verdict: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if ($said -and !($Refusal -and [string]$said -clike "*$Refusal*")) { " (said: $said)" })) }
    Verdict 'a pass of this run' '' { }
    Verdict 'a bare PASS' 'belongs to another' { param($q, $g, $v) foreach ($name in $names8) { $v.PSObject.Properties.Remove($name) } }
    foreach ($name in $names8) { Verdict "another $name" "another $name" ([scriptblock]::Create("param(`$q, `$g, `$v) `$v.$name = 'other'")) }
    Verdict 'a failed launch of a passed game' 'did not pass' { param($q, $g, $v) $v.status = 'FAIL' }
    Verdict 'a pass with an error' 'did not pass' { param($q, $g, $v) $v.errors = @('x') }
    Verdict 'mods not put back' 'put back' { param($q, $g, $v) $v.modsRestored = $false }
    Verdict 'saves not protected' 'put back' { param($q, $g, $v) $v.saveProtectionPassed = $null }
    Verdict 'another game result' 'another game result' { param($q, $g, $v) $v.gameResultSha256 = 'bb' }
    Verdict 'an end before the start' 'no usable times' { param($q, $g, $v) $v.completedAtUtc = '2026-12-31T03:00:00Z' }

    # ---- the receipt of the launcher's own last checks, and the platform
    function Receipt([string]$What, [string]$Refusal, [scriptblock]$Change) { $q = [pscustomobject]@{ runId = 'r'; transactionToken = 't' }; $o = [pscustomobject][ordered]@{ schemaVersion = 1; runId = 'r'; transactionToken = 't'; resultSha256 = 'v'; gameResultSha256 = 'g'; artifactsSha256 = 'l'; completedAtUtc = 'x' }; & $Change $o; $said = Reason { Assert-KmcFrameReceipt $o $q 'v' 'g' 'l' }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said }) ("receipt: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if ($said -and !$Refusal) { " (said: $said)" })) }
    Receipt 'one of this run' '' { }
    foreach ($name in 'runId','transactionToken','resultSha256','gameResultSha256','artifactsSha256') { Receipt "one with another $name" 'belongs to another' ([scriptblock]::Create("param(`$o) `$o.$name = 'z'")) }
    Receipt 'one without a field' 'no receipt' { param($o) $o.PSObject.Properties.Remove('resultSha256') }
    Check ((Reason { Get-KmcFramePlatform ([pscustomobject]@{ gameVersion = '2.1.7b' }) }) -clike '*does not tell its gameAssemblySha256*') 'a result that does not name its game assembly is refused'
    $launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1')); $lastReader = $launcher.LastIndexOf('-Status completed'); $writes = $launcher.IndexOf('$script:KmcFrameReceipt')
    Check ($lastReader -gt 0 -and $writes -gt $lastReader -and $launcher.IndexOf('$script:KmcFrameReceipt', $writes + 1) -lt 0) 'the launcher writes the receipt once, after its last reader and when its entry is completed'

    # ---- names, artifacts and the plan's own rules
    foreach ($id in 'cav08-plan-frames-idle-05','cav08-plan-frames-foot-09','cav08-plan-frames-swim-01','cav07-plan-frames-foot-01','cav08-plan-frames-foot-05b','cav07-plan-frames-stack-07','cav08-plan-frames-stack-07') { Check (-not (Test-KmcFrameRun $id) -and $null -ne (Reason { Get-KmcCavalierPlanSelection $id })) "$id is no recorded run" }
    $protocol = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeRequest', $true); $bad = @()
    foreach ($id in @(foreach ($w in 'idle','foot','mounted','fight','stack','swim') { foreach ($k in 0..9) { "cav08-plan-frames-$w-0$k"; "cav07-plan-frames-$w-0$k" } }) + 'cav07-plan-frames-foot-01','cav08-plan-frames-foot-11','cav08-plan-world-use-01') {
        if ([bool]$protocol.GetMethod('FrameRun', $any).Invoke($null, @($id)) -ne [bool](Test-KmcFrameRun $id)) { $bad += $id }
        if ((Test-KmcFrameRun $id) -and -not $protocol.GetMethod('IsPlanRun', $any).Invoke($null, @($id))) { $bad += $id } }
    Check ($bad.Count -eq 0) ('the product and the scripts admit the same recorded runs' + $(if ($bad.Count) { ': not ' + ($bad -join ', ') }))
    # Both sides of the comparison with other mods load the one minimal campaign; only the full side takes the installed mods, and nothing lets one side run as the other.
    $pin = '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'; $oldPin = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'; $wrong = @()
    foreach ($id in 'cav08-plan-frames-stack-01','cav07-plan-frames-stack-01') {
        if (-not (Test-KmcPlanFoundation $id 'cav08-minimal-horse-02' $pin) -or (Test-KmcPlanFoundation $id 'cav02-foundation-horse-01' $oldPin) -or (Test-KmcPlanFoundation $id 'cav08-minimal-horse-02' $oldPin)) { $wrong += "$id source" }
        $full = $id -clike 'cav07-*'; if ((Test-KmcFullStackRun $id) -ne $full -or (Test-KmcOrdinaryRun $id) -eq $full -or (Get-KmcBesideMod $id)) { $wrong += "$id side" }
        foreach ($base in $true, $false) { foreach ($more in $true, $false) { $good = -not $more -and $base -ne $full
            # A profile that fits gives its answer; every other one has to be refused by the guard itself and not by the answer.
            if ($good) { if ((Test-KmcOrdinaryProfile $id 'cavalier-plan' $base $more) -ne (-not $full)) { $wrong += "$id $base $more answer" } } elseif ($null -eq (Reason { Test-KmcOrdinaryProfile $id 'cavalier-plan' $base $more })) { $wrong += "$id $base $more" } } }
        if ($null -eq (Reason { Test-KmcOrdinaryProfile $id 'cavalier-isolated-cold' (-not $full) $false })) { $wrong += "$id scenario" } }
    Check ($wrong.Count -eq 0) ('the two sides share one save and each takes its own profile only' + $(if ($wrong.Count) { ': not ' + ($wrong -join ', ') }))
    # The bond's copied pet benefits after the load: unchanged for every run, and the one known row for the side beside the whole mod list, which begins with none.
    function Rows([string]$Json) { return [pscustomobject]@{ Value = @(ConvertFrom-Json -InputObject $Json | ForEach-Object { $_ }) } }
    # The row as the source of the campaign made beside the list recorded it, written down here once more and not taken from the reader.
    $none = '[]'; $row = '[{"fact":"CavalierMountSelection","feature":"ShareFavoredEnemyPet","featureGuid":"cd7b831693c0f3947b019321c0510915","claimsPet":true,"claimCount":1,"petHolds":true,"petRank":1,"petSource":null,"petEarns":false,"nativeGrants":false}]'
    $full = 'cav07-plan-frames-stack-06'; $alone = 'cav08-plan-frames-stack-06'; $odd = @()
    # The final reader's own lines, run on a source and a loaded game that hold nothing else.
    $tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Test-RuntimeResult.ps1'), [ref]$null, [ref]$null)
    $asks = @($tree.FindAll({ param($n) $n -is [Management.Automation.Language.CommandAst] -and $n.GetCommandName() -ceq 'Assert-KmcReloadedBenefits' }, $true)); $takes = @($tree.FindAll({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -cin '$before','$after' -and $n.Right.Extent.Text -clike "*.PSObject.Properties[[]'benefits']*" }, $true))
    Check ($asks.Count -eq 1 -and $takes.Count -eq 2 -and $takes[1].Extent.EndOffset -lt $asks[0].Extent.StartOffset) 'the final reader takes the benefits of both games and asks for them once'
    $judge = [scriptblock]::Create((@($takes | ForEach-Object { $_.Extent.Text }) + $asks[0].Extent.Text) -join "`n")
    function Judged([string]$Id, [string]$Was, [string]$Is) {
        $request = [pscustomobject]@{ runId = $Id }; $spentReload = $chargeReload = $partyReload = $ownReload = $bearBoarReload = $false; $cp = $null
        $producerGame = ConvertFrom-Json -InputObject ('{"cavalierIsolatedCreate":{' + $(if ($Was) { '"benefits":' + $Was }) + '}}'); $coldGame = ConvertFrom-Json -InputObject ('{"cavalierIsolatedCold":{' + $(if ($Is) { '"benefits":' + $Is }) + '}}')
        return Reason { & $judge } }
    foreach ($case in @($full, $none, $row), @($alone, $none, $none), @('cav07-plan-chosen-dogs-01', $row, $row), @('cav08-plan-world-use-01', $none, $none)) { $said = Judged $case[0] $case[1] $case[2]; if ($null -ne $said) { $odd += "$($case[0]): $said" } }
    Check ($odd.Count -eq 0) ('the pet benefits after the load are right for each kind of run' + $(if ($odd.Count) { ': not ' + ($odd -join ', ') }))
    $odd = @(); $changed = @(foreach ($c in @('"petRank":1', '"petRank":2'), @('"claimsPet":true', '"claimsPet":false'), @('"petHolds":true', '"petHolds":false'), @('"claimCount":1', '"claimCount":2'), @('"nativeGrants":false', '"nativeGrants":true'), @('"petEarns":false', '"petEarns":true'), @('"petSource":null', '"petSource":"x"'),
        @('cd7b831693c0f3947b019321c0510915', ('a' * 32)), @('ShareFavoredEnemyPet', 'Other'), @('CavalierMountSelection', 'Other')) { $row.Replace($c[0], $c[1]) }) + ($row.TrimEnd(']') + ',' + $row.TrimStart('['))
    if (@($changed | Where-Object { $_ -ceq $row }).Count -or $changed.Count -ne 11) { $odd += 'a change that changes nothing' }
    foreach ($is in @($none) + $changed) { if ([string](Judged $full $none $is) -cnotlike '*exactly the one shared pet benefit*') { $odd += "full $is" } }
    if ([string](Judged $full $row $row) -cnotlike '*exactly the one shared pet benefit*') { $odd += 'another campaign' }
    foreach ($id in $alone, 'cav08-plan-frames-mounted-01', 'cav07-plan-chosen-dogs-01', 'cav07-plan-frames-stack-07') { foreach ($two in @($none, $row), @($row, $none), @($row, $changed[0])) { if ([string](Judged $id $two[0] $two[1]) -cnotlike '*does not reload the bond pet benefits*') { $odd += "$id $($two[1])" } } }
    foreach ($id in $full, $alone) { if ($null -eq (Judged $id '' $row) -or $null -eq (Judged $id $none '')) { $odd += "$id missing" } }
    Check ($odd.Count -eq 0) ('any other benefit is refused, and no other run may gain or lose one' + $(if ($odd.Count) { ': not ' + ($odd -join ', ') }))
    # The mods of each side are all that the loader had switched on.
    $odd = @(); $three = 'CallOfTheWild','KingmakerMountedCombat','Other'
    # Spoil works on the list, Listing on its line among the artifacts, after the list was written.
    function Listed([string]$Id, [string[]]$Mods, [object[]]$Entries, [scriptblock]$Spoil = { }, [scriptblock]$Listing = { param($line) $line }) {
        $request = [pscustomobject]@{ runId = $Id; scenario = 'cavalier-plan'; branch = 'codex/x'; commit = ('b' * 40); productVersion = '0.3.10'; dllSha256 = ('c' * 64); dllMvid = 'm'; evidenceRoot = $folder }; $list = New-Loaded $request $Entries; & $Spoil $list
        $lines = @(& $Listing (Write-Loaded $list)); [IO.File]::WriteAllText((Join-Path $folder 'runtime-artifacts.json'), (ConvertTo-Json -Depth 5 -InputObject @{ runId = $Id; artifacts = $lines }))
        return Reason { Assert-KmcFrameLoaded $request ([pscustomobject]@{ mods = @($Mods | ForEach-Object { [pscustomobject]@{ id = $_; version = '1.0' } }) }) } }
    $all = @(@('CallOfTheWild', $true, $true), @('KingmakerMountedCombat', $true, $true), @('Other', $true, $true)); $own = @(, @('KingmakerMountedCombat', $true, $true)); $mine = @(, 'KingmakerMountedCombat')
    foreach ($case in @($full, $three, $all, ''), @($full, $three, ($all + , @('Unused', $false, $false)), ''), @($alone, $mine, $own, ''), @($full, $three, ($all + , @('Broken', $true, $false)), 'without Broken'), @($full, $three, ($all[0, 1] + , @('Other', $false, $true)), 'with Other'), @($full, $three, $all[0, 1], 'other mods than'), @($full, $three, $all[1, 0, 2], 'other mods than'), @($alone, $mine, $all, 'other mods than'),
        @($full, $three, ($all[0, 1] + , @('Other', $true, 'true')), 'malformed'), @($full, $three, ($all[0, 1] + , @('Other', 'true', $true)), 'malformed'), @($full, $three, ($all[0, 1] + , @(' ', $true, $true)), 'malformed'), @($full, $three, @(@(@('CallOfTheWild', 'KingmakerMountedCombat'), $true, $true), $all[2]), 'malformed')) {
        $said = Listed $case[0] $case[1] $case[2]; if ($(if ($case[3]) { [string]$said -cnotlike "*$($case[3])*" } else { $null -ne $said })) { $odd += "$($case[0]) '$($case[3])' ($said)" } }
    foreach ($case in @('of another run', 'identity differs', { param($l) $l.runId = 'cav07-plan-frames-stack-04' }), @('that met an error', 'not complete', { param($l) $l.status = 'FAIL'; $l.errors = @('x') }), @('marked as failed', 'not complete', { param($l) $l.status = 'FAIL' }), @('without its mods', 'names no mod', { param($l) $l.observations = @{ } }), @('with no mod', 'names no mod', { param($l) $l.observations = @{ modEntries = @() } })) { $said = Listed $full $three $all $case[2]; if ([string]$said -cnotlike "*$($case[1])*") { $odd += "a list $($case[0]) ($said)" } }
    foreach ($case in @('not among the artifacts', 'manifest binding', { param($line) @() }), @('with other bytes', 'differs from manifest', { param($line) $line.sha256 = 'e' * 64; $line })) { $said = Listed $full $three $all { } $case[2]; if ([string]$said -cnotlike "*$($case[1])*") { $odd += "a list $($case[0]) ($said)" } }
    Check ($odd.Count -eq 0) ('the mods of a run are all that were switched on, and none that did not start' + $(if ($odd.Count) { ': not ' + ($odd -join ', ') }))
    # The request reader keeps the names of recorded runs for the plan scenario; its own lines are run.
    $asked = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'), [ref]$null, [ref]$null); $guard = @($asked.EndBlock.Statements | Where-Object { $_ -is [Management.Automation.Language.IfStatementAst] -and $_.Clauses[0].Item1.Extent.Text -clike '*Test-KmcFrameRun*' }); $odd = @()   # at the top, for requests of every schema
    if ($guard.Count -ne 1) { $odd += "$($guard.Count) guards" } else { $guard = [scriptblock]::Create($guard[0].Extent.Text); foreach ($case in @($full, 'cavalier-plan', $false), @($full, 'cavalier-isolated-cold', $true), @($alone, 'cavalier-own-cold', $true), @('cav08-plan-world-use-01', 'cavalier-plan', $false), @('cav08-minimal-horse-02', 'cavalier-isolated-create', $false)) { $request = [pscustomobject]@{ runId = $case[0]; scenario = $case[1] }; if (($null -ne (Reason { & $guard })) -ne $case[2]) { $odd += "$($case[0]) $($case[1])" } } }
    Check ($odd.Count -eq 0) ('no other scenario may use the name of a recorded run' + $(if ($odd.Count) { ': not ' + ($odd -join ', ') }))
    $one = Get-KmcCavalierPlanSelection 'cav08-plan-frames-stack-01'; $two = Get-KmcCavalierPlanSelection 'cav07-plan-frames-stack-01'; $walk = ConvertFrom-Json (Get-KmcCavalierPlanSelection 'cav08-plan-frames-mounted-01').text; $stack = ConvertFrom-Json $one.text
    Check ($one.text -ceq $two.text -and (ConvertTo-Json $stack.steps -Depth 9) -ceq (ConvertTo-Json $walk.steps -Depth 9) -and (ConvertTo-Json $stack.actors -Depth 9) -ceq (ConvertTo-Json $walk.actors -Depth 9)) 'both sides run one plan, and its walk is the one of frames-mounted'
    function Refused([string]$Name, [string]$What, [string]$Text, [scriptblock]$Change) { $p = ConvertFrom-Json -InputObject (Get-KmcCavalierPlanSelection "cav08-plan-$Name-01").text; & $Change $p @($p.steps | Where-Object { $_.do -ceq 'record' })[0]; $said = Reason { Assert-KmcCavalierPlanDocument $p }; Check ([string]$said -clike "*$Text*") "$What is refused$(if ([string]$said -cnotlike "*$Text*") { " (said: $said)" })" }
    Refused $foot 'a window of 60 s' 'window of 120 s' { param($p, $s) $s.seconds = 60 }
    Refused $foot 'a warm-up of 5 s' 'window of 120 s' { param($p, $s) $s.warmup = 5 }
    Refused $foot 'an unknown workload' 'no known workload' { param($p, $s) $s.workload = 'swim' }
    Refused $foot 'two windows in one run' 'no known workload once' { param($p, $s) $again = ConvertFrom-Json (ConvertTo-Json $s); $again.id = 'twice'; $p.steps = @($p.steps) + $again }
    Refused $foot 'a window in turns' 'in real time' { param($p) $p.steps[0].turnBased = $true }
    Refused 'frames-fight' 'a fight without its held order' 'needs the held attack' { param($p) @($p.steps | Where-Object { $_.do -ceq 'attack' })[0].PSObject.Properties.Remove('hold') }
    Refused 'frames-fight' 'a walk beside a hostile' 'needs a party at peace' { param($p, $s) $s.workload = 'walk' }
}
finally { if ($KeepSample) { Write-Output "Sample kept in $folder" } else { Remove-Item -LiteralPath $folder -Recurse -Force } }
Write-Output "$script:pass passed, $script:fail failed"
if ($script:fail) { exit 1 }
