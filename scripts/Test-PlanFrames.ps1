param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductDll, [switch]$KeepSample)
# The frame recorder of the plan step record and its reader (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Offline: the compiled recorder finds and hooks its methods and measures
# made-up frames; the readers take a sound recording of each workload and refuse each spoiled one for its own reason. No game, no save, and no word about how fast a build is.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); if (-not $ProductDll) { $ProductDll = Join-Path $root "bin\$Configuration\KingmakerMountedCombat.dll" }
$script:pass = 0; $script:fail = 0
function Check([bool]$Value, [string]$Label) { if ($Value) { $script:pass++; Write-Output "PASS $Label" } else { $script:fail++; Write-Output "FAIL $Label" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $root '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data\Managed'; $script:resolving = @{}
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
    $short = ($eventArgs.Name -split ',')[0]; if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1; if ($loaded) { return $loaded }
    if ($unity.ContainsKey($short)) { return [Reflection.Assembly]::Load([byte[]]$unity[$short]) }
    $script:resolving[$short] = $true
    try { foreach ($dir in $managed, (Join-Path $managed 'UnityModManager')) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }; return $null } finally { $script:resolving.Remove($short) } })
[void][Reflection.Assembly]::LoadFile((Join-Path $managed 'Assembly-CSharp.dll')); $h12 = [Reflection.Assembly]::LoadFile((Join-Path $managed 'UnityModManager\0Harmony12.dll'))
$kmc = [Reflection.Assembly]::LoadFile([IO.Path]::GetFullPath($ProductDll)); $any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
Add-Type -ReferencedAssemblies 'System.Core' -TypeDefinition @'
using System; using System.Diagnostics; using System.Reflection; using System.Runtime.Remoting.Messaging; using System.Runtime.Remoting.Proxies;
// Stands in for the running game: frame numbers, one second of walking in each, and what the test sets.
public sealed class KmcFakeFrames : RealProxy {
    public int Frame = 100, State, Units = 2; public float Residual = -1f, Step = .05f, Delta = .002f; public float[] X = new float[8];
    public KmcFakeFrames(Type world) : base(world) { }
    public override IMessage Invoke(IMessage message) {
        var call = (IMethodCallMessage)message; object value = null; var args = call.Args;
        switch (call.MethodName) {
            case "get_Frame": value = Frame; break; case "get_Delta": value = Delta; break; case "get_State": value = State; break; case "get_Units": value = Units; break; case "get_Residual": value = Residual; break;
            case "Where": args[1] = X[(int)args[0]]; args[2] = 0f; break; case "GetType": value = GetProxiedType(); break; case "GetHashCode": value = 1; break; case "ToString": value = "frames"; break; default: throw new MissingMethodException(call.MethodName); }
        return new ReturnMessage(value, args, args.Length, call.LogicalCallContext, call); }
}
public static class KmcFramePlayer {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    public static object Make(Type recorder, KmcFakeFrames world) { return recorder.GetConstructors(F)[0].Invoke(new[] { world.GetTransparentProxy() }); }
    // One made-up frame: the frame's own begin and end, with some measured calls inside it, as the hooks make them.
    public static void Play(object recorder, KmcFakeFrames world, int count, int spinTicks, int[] inside) {
        var type = recorder.GetType(); var mark = type.GetMethod("Mark", F); var enter = type.GetMethod("Enter", F); var leave = type.GetMethod("Leave", F);
        for (var i = 0; i < count; i++) {
            var began = Stopwatch.GetTimestamp(); world.Frame++; for (var u = 0; u < world.X.Length; u++) world.X[u] += world.Step;
            mark.Invoke(recorder, null); var whole = new object[] { null }; enter.Invoke(recorder, whole);
            foreach (var span in inside) { var part = new object[] { null }; enter.Invoke(recorder, part); leave.Invoke(recorder, new object[] { span, part[0] }); }
            leave.Invoke(recorder, new object[] { 0, whole[0] });
            while (Stopwatch.GetTimestamp() - began < spinTicks) { } }
    }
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
Check ((Reason { New-Recorder (New-World) }) -clike '*already installed*') 'a second recorder is refused'
[KmcFramePlayer]::Play($recorder, $world, 5, 1000, [int[]](1, 5))
Check ((Member 'Count' $recorder) -eq 0 -and -not (Member 'Recording' $recorder)) 'nothing is recorded before the window is asked for'
Check ((Reason { Call 'Arm' $recorder @([double]0) }) -clike '*empty*') 'an empty window is refused'
Call 'Arm' $recorder @([double]0.3); [KmcFramePlayer]::Play($recorder, $world, 20, 20000, [int[]](1, 5, 5))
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
    $world.Delta = .002; $raw = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound)
    $length = ($raw.CloseAt - $raw.Column('start')[0]) / $raw.Frequency
    Check ($raw.Rows -eq $rows -and $length -ge 0.3 -and $length -lt 0.4) 'the reader takes what the recorder wrote'
    Check ($raw.Sum('update_n') -eq $rows -and $raw.Sum('shield_n') -eq 2 * $rows -and $raw.Sum('update_in') -ge $raw.Sum('update_ex') + $raw.Sum('host_in') + $raw.Sum('shield_in')) 'a call inside another is counted in the outer one and not in what is the outer one''s own'
    $moved = $raw.Column('moved_mm'); Check (@($moved | Where-Object { [Math]::Abs($_ - 100) -gt 1 }).Count -eq 0 -and $raw.Column('moving')[0] -eq 2) 'the way of the party is counted in the frame in which it was walked'

    # A measured call allocates nothing: 20,000 of them, by the recorder's own calibration.
    [AppDomain]::MonitoringIsEnabled = $true; $recorder = New-Recorder (New-World); $calibrate = [Delegate]::CreateDelegate([Action], $recorder, $type.GetMethod('Calibrate', $any)); $calibrate.Invoke(); [GC]::Collect()
    $was = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize; $calibrate.Invoke(); [GC]::Collect(); $made = [AppDomain]::CurrentDomain.MonitoringTotalAllocatedMemorySize - $was; $recorder.Dispose()
    Check ($made -lt 100000) "20,000 measured calls allocate nothing of their own ($made bytes with the test's own calls)"

    # ---- the readers, on one sound recording of each workload and on spoiled ones
    $spans = $script:KmcFrameSpans
    # Made-up numbers of a sound run: 30 ms frames for a little more than the window, one collection every ten seconds.
    function New-Lines([string]$Workload, [hashtable]$Id, [bool]$Mounted) {
        $n = 4000; $at = 5000000L; $out = New-Object 'System.Collections.Generic.List[string]'; $state = $(if ($Mounted) { 32 } else { 0 }) + $(if ($Workload -ceq 'fight') { 2 } else { 0 })
        $tail = (@(foreach ($s in $spans) { switch -CaseSensitive ($s) { 'update' { '1,3000,1000' } 'host' { '1,900,900' } 'shield' { '2,200,200' } default { '1,50,50' } } }) -join ',')
        for ($i = 0; $i -lt $n; $i++) {
            $walk = $Workload -ceq 'walk' -and ($i % 200) -ge 10; $orders = if ($Workload -ceq 'walk') { 5 + [Math]::Floor($i / 200) } else { 0 }
            $out.Add((@($i, (7000 + $i), $at, 30000, [Math]::Floor($i / 333), (400000000 + ($i % 333) * 100000), $state, $(if ($walk) { 5 } else { 0 }), $(if ($walk) { 500 } else { 0 }), $(if ($Mounted) { 200 } else { -1 }), $orders, 40) -join ',') + ',' + $tail); $at += 300000
        }
        $first = '# kmc-frames 1 ' + (@(foreach ($k in 'run','token','commit','dll','mvid','plan','workload') { "$k=$($Id[$k])" }) -join ' ') + " frequency=10000000 rows=$n"
        return ,(@($first, $script:KmcFrameColumns) + $out.ToArray() + @("close,$(7000 + $n),$at,$([Math]::Floor($n / 333)),400000000,$n"))
    }
    $sound = @{}
    function Get-Sound([string]$Name) {
        if ($sound.ContainsKey($Name)) { return $sound[$Name] }
        $selection = Get-KmcCavalierPlanSelection "cav08-plan-$Name-01"; $plan = ConvertFrom-Json -InputObject $selection.text; $work = [string]@($plan.steps | Where-Object { $_.do -ceq 'record' })[0].workload; $mounted = $Name -cin 'frames-mounted','frames-fight'
        $id = @{ run = "cav08-plan-$Name-01"; token = ('a' * 64); commit = ('b' * 40); dll = ('c' * 64); mvid = '00000000-0000-0000-0000-000000000001'; plan = $selection.sha256; workload = $work }
        $party = @('owner','ownerMount','main','rider','riderMount'); $moved = [ordered]@{}; foreach ($u in $party) { $moved[$u] = @(380.0, 20) }
        $conditions = @{ area = 'x'; screen = @(1280, 720, 60, 'Windowed'); frameCap = -1; vSync = 0; quality = 3; textures = 0; background = $true; fixedDelta = 0.02; machine = 'm'; mods = @('KingmakerMountedCombat 0.3.7'); units = 9; pets = @('rider:riderMount:Medium'); buffs = @('rider:0')
            cavalier = @{ state = 'Registered'; privatelyPublished = $false; ordinaryOffer = $true; offered = $false; rotation = 9; stockOffered = 9; patches = $null; refusal = $null } }
        $legs = @(if ($work -ceq 'walk') { foreach ($i in 0..24) { @{ f = 6000 + $i * 200; armed = $i -gt 4; took = 5 - [int]$mounted; seconds = 6.0; gap = 3.0 } } })
        $result = @{ workload = $work; party = $party; selected = $party; pair = $(if ($mounted) { @('rider','riderMount') } else { $null }); route = @(@(0,0,0), @(24,0,0), 24.0); conditions = $conditions; conditionsAfter = $conditions; warmup = 30.01; reselected = 0; legs = $legs; moved = $moved; pairTicks = 3.0
            camera = @{ at = @(1,2,3); turn = 0.0; zoom = 30.0; drift = 0.0; turned = 0.0 }; file = @{ name = 'cavalier-frames.csv'; bytes = 0; sha256 = ''; rows = 4000 } }
        $n = 0; $events = @(if ($work -ceq 'fight') { foreach ($i in 0..24) { foreach ($by in 'rider','riderMount') { $n++; @{ n = $n; k = 'attack'; step = 'window'; by = $by; to = 't-long'; t = 100.0 + $i * 6 } } } })
        $sound[$Name] = @{ lines = (New-Lines $work $id $mounted); json = (ConvertTo-Json -Depth 12 -Compress -InputObject @{ request = @{ runId = $id.run; transactionToken = $id.token; commit = $id.commit; dllSha256 = $id.dll; dllMvid = $id.mvid; evidenceRoot = $folder; cavalierPlan = @{ sha256 = $id.plan } }
            party = $party; plan = $plan; recorder = @{ released = $true; complete = $true; fault = $null }; events = $events; steps = @(@{ id = 'window'; do = 'record'; t = 98.0; done = @{ t = 252.0 }; result = $result }) }) }
        return $sound[$Name]
    }
    function Case([string]$Name, [scriptblock]$Body) { & $Body }
    # Change works on the run and Lines on the file. Unless Stale is set, the run tells the changed file's own size and hash, so that the reader has to find the defect itself.
    function Test-Frames([string]$Name, [string]$What, [string]$Refusal, [scriptblock]$Change = { }, [scriptblock]$Lines = $null, [switch]$Stale) {
        $good = Get-Sound $Name; $run = ConvertFrom-Json -InputObject $good.json; $text = [string[]]$good.lines.Clone(); if ($Lines) { $text = @(& $Lines $text) }
        $file = Join-Path $folder 'cavalier-frames.csv'; [IO.File]::WriteAllText($file, (($text -join "`n") + "`n")); $told = @($run.steps)[0].result.file
        if ($Stale) { $told.bytes = 1; $told.sha256 = 'e' * 64 } else { $told.bytes = (Get-Item -LiteralPath $file).Length; $told.sha256 = (Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant() }
        & $Change $run $run.steps[0].result; $said = Reason { & (Join-Path $PSScriptRoot "runtime/cavalier-plans/$Name.assert.ps1") $run }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said }) ("${Name}: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (!$Refusal -and $said)) { " (said: $said)" }))
    }
    function Cell([string[]]$Text, [int]$Row, [string]$Column, [string]$Value) { $cells = $Text[$Row + 2] -split ','; $cells[[Array]::IndexOf(($script:KmcFrameColumns -split ','), $Column)] = $Value; $Text[$Row + 2] = $cells -join ','; return $Text }
    foreach ($name in 'frames-idle','frames-foot','frames-mounted','frames-fight') { Test-Frames $name 'a sound recording' '' }
    $foot = 'frames-foot'
    foreach ($key in 'runId','transactionToken','commit','dllSha256','dllMvid') { Test-Frames $foot "a file of another $key" 'belongs to another' { param($run) $run.request.$key = 'f' * 40 } }
    Test-Frames $foot 'a file of another plan' 'belongs to another plan' { param($run) $run.request.cavalierPlan.sha256 = 'f' * 64 }
    Test-Frames $foot 'a file with another hash than the run told' 'not the one its run wrote' -Stale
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
    Test-Frames $foot 'a frame without the plan engine' 'The time of host is missing' -Lines { param($t) Cell (Cell (Cell $t 10 'host_n' '0') 10 'host_in' '0') 10 'host_ex' '0' }
    foreach ($bit in 'paused','loading','turns','scaled','otherMode') { $value = $script:KmcFrameState[$bit]; Test-Frames $foot "a frame that was $bit" "was $bit" -Lines ([scriptblock]::Create("param(`$t) Cell `$t 10 'state' '$value'")) }
    Test-Frames $foot 'a window that lost the focus' 'focus' -Lines { param($t) Cell $t 10 'state' '8' }
    Test-Frames $foot 'a fight on the way' 'were in combat' -Lines { param($t) Cell $t 10 'state' '2' }
    Test-Frames $foot 'a rider in the saddle' 'say otherwise who rides' -Lines { param($t) Cell $t 10 'state' '32' }
    Test-Frames $foot 'a pair that the plan does not have' 'The mounted pair' { param($run, $r) $r.pair = @('rider','riderMount') }
    Test-Frames $foot 'a party without its animal' 'not the plan' { param($run, $r) $r.party = @($r.party | Where-Object { $_ -cne 'riderMount' }) }
    Test-Frames $foot 'a camera that moved' 'camera moved' { param($run, $r) $r.camera.drift = 0.4 }
    Test-Frames $foot 'a changed frame cap' 'frameCap changed' { param($run, $r) $r.conditionsAfter.frameCap = 60 }
    Test-Frames $foot 'a class still published' 'not registered and withdrawn' { param($run, $r) $r.conditions.cavalier.privatelyPublished = $true; $r.conditionsAfter.cavalier.privatelyPublished = $true }
    Test-Frames $foot 'a short warm-up' 'warm-up' { param($run, $r) $r.warmup = 12.0 }
    Test-Frames $foot 'hooks left behind' 'take back its hooks' { param($run) $run.recorder.released = $false }
    Test-Frames $foot 'a recorder that failed' 'take back its hooks' { param($run) $run.recorder.fault = 'more than 40000 frames' }
    Test-Frames $foot 'an order that one of them did not take' 'taken by 4 of 5' { param($run, $r) $r.legs[3].took = 4 }
    Test-Frames $foot 'somebody stuck on the way' 'stopped 14 m' { param($run, $r) $r.legs[3].gap = 14.0 }
    Test-Frames $foot 'a unit that covered no ground' 'main covered only' { param($run, $r) $r.moved.main = @(12.0, 900) }
    Test-Frames $foot 'a party that stopped early' 'walked' -Lines { param($t) foreach ($i in 2000..3999) { $c = $t[$i + 2] -split ','; $c[7] = '0'; $t[$i + 2] = $c -join ',' }; $t }
    Test-Frames $foot 'too few orders' 'new orders' -Lines { param($t) foreach ($i in 0..3999) { $c = $t[$i + 2] -split ','; $c[10] = '5'; $t[$i + 2] = $c -join ',' }; $t }
    Test-Frames $foot 'an order in every frame' 'new orders' -Lines { param($t) foreach ($i in 0..3999) { $c = $t[$i + 2] -split ','; $c[10] = [string]$i; $t[$i + 2] = $c -join ',' }; $t }
    Test-Frames 'frames-mounted' 'a rider left behind by their mount' 'from their mount' -Lines { param($t) Cell $t 10 'residual_mm' '4000' }
    Test-Frames 'frames-mounted' 'a pair that is on foot in one frame' 'say otherwise who rides' -Lines { param($t) Cell $t 10 'state' '0' }
    Test-Frames 'frames-idle' 'a party that walked' 'The party moved' -Lines { param($t) Cell $t 10 'moved_mm' '5000' }
    Test-Frames 'frames-idle' 'an order in the window' 'order(s)' { param($run) $run.events = @([pscustomobject]@{ n = 1; k = 'command'; step = 'window'; unit = 'main' }) }
    Test-Frames 'frames-fight' 'a fight that paused' 'in combat' -Lines { param($t) Cell $t 10 'state' '32' }
    Test-Frames 'frames-fight' 'a pair that stopped striking' 's between two strikes' { param($run) $run.events = @($run.events | Where-Object { $_.t -lt 160 -or $_.t -gt 200 }) }
    Test-Frames 'frames-fight' 'an animal that never struck' 'riderMount struck' { param($run) $run.events = @($run.events | Where-Object { $_.by -ceq 'rider' }) }

    # ---- numbers and export
    [IO.File]::WriteAllText($path, (((Get-Sound $foot).lines -join "`n") + "`n")); $file = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound); $m = Measure-KmcFrames $file
    Check ([Math]::Abs($m.median_ms - 30) -lt 1e-9 -and $m.max_ms -eq 30 -and $m.'gt33.3_per_min' -eq 0 -and $m.gc -ceq 'counted' -and $m.collections -eq 12 -and [Math]::Abs($m.product_us - 210) -lt 1e-9 -and $m.shield_calls -eq 2) 'the numbers of a sound recording'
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
        $side = @('b','9')[$At % 2]; $text = [string[]]$pairLines.Clone(); $shift = [long]$At * 10000000000; $run = ConvertFrom-Json -InputObject (Get-Sound 'frames-mounted').json
        $text[0] = $text[0].Replace('mounted-01', "mounted-0$($At + 1)").Replace(('a' * 64), ([string]$At * 64)).Replace(('b' * 40), ($side * 40)).Replace(('c' * 64), ($side * 64)).Replace('mvid=00000000', "mvid=0000000$side")
        for ($i = 2; $i -lt $text.Count; $i++) { $c = $text[$i] -split ',', 4; $c[2] = [string]([long]$c[2] + $shift); $text[$i] = $c -join ',' }
        $where = Join-Path $folder "pair-$At.csv"; [IO.File]::WriteAllText($where, (($text -join "`n") + "`n")); return [pscustomobject]@{ file = [KmcFrameFile]::Read($where, $script:KmcFrameColumns, $script:KmcFrameBound); row = $run.steps[0] }
    }
    function Matched([string]$What, [string]$Refusal, [scriptblock]$Change) { $six = @(0..3 | ForEach-Object { New-Entry $_ }); $six = @(& $Change $six); $said = Reason { Assert-KmcFramesMatched $six }
        Check $(if ($Refusal) { [string]$said -clike "*$Refusal*" } else { $null -eq $said }) ("comparison: $What" + $(if ($Refusal) { ' is refused' } else { ' is taken' }) + $(if ($said -and [string]$said -cnotlike "*$Refusal*" -or $said -and !$Refusal) { " (said: $said)" })) }
    Matched 'A B A B' '' { param($s) $s }
    Matched 'three runs' 'same number of runs' { param($s) $s[0..2] }
    Matched 'the same run twice' 'twice' { param($s) $s[0], $s[1], $s[0], $s[3] }
    Matched 'the order A B B A' 'than the first run of its side' { param($s) $s[0], $s[1], $s[3], $s[2] }
    Matched 'runs in another order than their launches' 'not recorded after' { param($s) $s[2], $s[1], $s[0], $s[3] }
    Matched 'one build on both sides' 'the same commit' { param($s) foreach ($e in $s) { foreach ($k in 'commit','dll','mvid') { $e.file.Identity[$k] = 'x' } }; $s }
    Matched 'another plan' 'another plan' { param($s) $s[2].file.Identity['plan'] = 'x'; $s }
    Matched 'another frame cap' 'another frameCap' { param($s) $s[3].row.result.conditions.frameCap = 60; $s }
    Matched 'other mods' 'another mods' { param($s) $s[1].row.result.conditions.mods = @('Other 1.0'); $s }
    Matched 'another camera' 'another route or view' { param($s) $s[1].row.result.camera.at[0] = 1.5; $s }
    Matched 'another route' 'another route or view' { param($s) $s[1].row.result.route[1][2] = 3.0; $s }
    Matched 'another pair' 'another pair' { param($s) $s[1].row.result.pair = @('second','secondMount'); $s }

    # ---- names, artifacts and the plan's own rules
    foreach ($id in 'cav08-plan-frames-idle-05','cav08-plan-frames-foot-09','cav08-plan-frames-swim-01','cav07-plan-frames-foot-01','cav08-plan-frames-foot-05b') { Check (-not (Test-KmcFrameRun $id) -and $null -ne (Reason { Get-KmcCavalierPlanSelection $id })) "$id is no recorded run" }
    $protocol = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeRequest', $true); $bad = @()
    foreach ($id in @(foreach ($w in 'idle','foot','mounted','fight','swim') { foreach ($k in 0..9) { "cav08-plan-frames-$w-0$k" } }) + 'cav07-plan-frames-foot-01','cav08-plan-frames-foot-11','cav08-plan-world-use-01') {
        if ([bool]$protocol.GetMethod('FrameRun', $any).Invoke($null, @($id)) -ne [bool](Test-KmcFrameRun $id)) { $bad += $id }
        if ((Test-KmcFrameRun $id) -and -not $protocol.GetMethod('IsPlanRun', $any).Invoke($null, @($id))) { $bad += $id } }
    Check ($bad.Count -eq 0) ('the product and the scripts admit the same recorded runs' + $(if ($bad.Count) { ': not ' + ($bad -join ', ') }))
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
