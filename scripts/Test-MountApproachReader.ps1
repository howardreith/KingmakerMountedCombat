# The reader of the traced Mount orders (runtime/MountApproachChecks.ps1: horse-fades, horse-fades-tb) through the plans' own assert files, on made-up evidence.
# It shows which records decide the question and which do not; it proves nothing about the game. Offline.
# Afterwards the trace itself, on the built product: its hooks go on the two product methods it reads, one trace at a time, and come off again.
param([string]$Product = (Join-Path $PSScriptRoot '../bin/Release/KingmakerMountedCombat.dll'))
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$passed = 0; $enlarge = '4f139d125bb602f48bfaec3d3e1937cb'; $growth = '3fca5d38053677044a7ffd9a872d3a0a'
function Case([string]$Name, [scriptblock]$Body) { & $Body }
# A walk of 0.5 m a row from ten metres away to the distance the order keeps. With -Stale the order keeps the distance of its click; else one that is legal for both bodies.
function New-Walk([string]$Step, [string]$Fades = '', [double]$Ends = 0, [switch]$Taken, [switch]$Medium, [switch]$Stale, [switch]$Turn, [double]$From = 10) {
    $rows = New-Object 'System.Collections.Generic.List[object]'; $f = 1000; $s = 500.0; $x = $From; $big = 0.7576; $small = 0.5; $huge = 1.2424; $horse = 0.82
    $row = {
        param([string]$At, $Radius, [bool]$Moving, [bool]$Started, [bool]$Acted, [bool]$Finished, [bool]$Mounted, [double]$Cost)
        $walked = $From - $x; $gone = $Fades -and ($walked -ge $Ends); $now = $(if ($Turn) { 500.0 } else { $s })
        $rider = $(if ($Medium -or ($gone -and $Fades -ceq 'rider')) { $small } else { $big }); $pet = $(if ($gone -and $Fades -ceq 'mount') { $horse } else { $huge })
        $due = 500.0 + $Ends / 3; $lasts = { param($Is) if ($Is) { @(($due - $now), $due) } else { @(200.0, 700.0) } }
        $r = [ordered]@{ at = $At; f = $f; s = $now; paused = $false; apart = $x; legal = $rider + $pet + 1.5; adjacent = $x -le $rider + $pet + 1.5; sight = $true; moving = $Moving; mounted = $Mounted
            rider = @{ size = $(if ($rider -eq $big) { 'Large' } else { 'Medium' }); body = $rider; drawn = 1.0; where = @($x, 0.0, 0.0); actions = @(0.0, $Cost, 0.0); facts = @() }
            mount = @{ size = $(if ($pet -eq $huge) { 'Huge' } else { 'Large' }); body = $pet; drawn = 1.5; where = @(0.0, 0.0, 0.0); actions = @(0.0, 0.0, 0.0); facts = @() } }
        if ($rider -eq $big) { $r.rider.facts = @(,(@($enlarge) + @(& $lasts ($Fades -ceq 'rider' -and -not $Taken)))) }
        if ($pet -eq $huge) { $r.mount.facts = @(,(@($growth) + @(& $lasts ($Fades -ceq 'mount')))) }
        if ($Turn) { $r.turn = @('owner', 'Acting') }
        if ($At -cne 'click') { $r.order = 7; $r.radius = $Radius; $r.started = $Started; $r.acted = $Acted; $r.finished = $Finished }
        if ($At -cin 'deliver','delivered') { $r.caster = 'owner'; $r.target = 'pet' }
        $rows.Add($r)
    }
    $safe = $small + $huge + 1.45; $kept = $(if ($Medium -or -not $Stale) { $safe } else { $big + $huge + 1.45 })
    & $row 'click' $kept $false $false $false $false $false 0; & $row 'init' $kept $false $false $false $false $false 0
    while ($x -gt $kept) { $f++; $s += 0.5 / 3; $x = [Math]::Max($kept, $x - 0.5); & $row 'frame' $kept $true $false $false $false $false 0; if ($Taken -and $From - $x -ge $Ends -and @($rows | Where-Object { $_.at -ceq 'removed' }).Count -eq 0) { & $row 'removed' $kept $true $false $false $false $false 0 } }
    $f++; & $row 'start' $kept $false $true $false $false $false 3; $f += 20; if (-not $Turn) { $s += 0.6 }
    & $row 'act' $kept $false $true $true $false $false 3; & $row 'deliver' $kept $false $true $true $false $false 3
    $last = $rows[$rows.Count - 1]; $size = $last.rider.size -ceq $last.mount.size; $up = $last.adjacent -and -not $size
    & $row 'delivered' $kept $false $true $true $false $up 3; $rows[$rows.Count - 1].accepted = $up
    $f++; & $row 'end' $kept $false $true $true $true $up 3; & $row 'settled' $kept $false $true $true $true $up 3
    $reason = $(if ($size) { 'Your size does not allow this.' } elseif (-not $up) { 'Move next to your companion before mounting.' })
    $result = @{ trace = $rows.ToArray(); orders = 1; dropped = 0; order = @{ id = 7; result = 'Success'; started = $true; acted = $true; finished = $true }; orderActed = $true; mounted = $up
        counted = @{ shells = 1; bindings = 1; requests = 1; accepted = [int]$up; rejected = [int](-not $up); refused = 0 }; refusal = $(if ($up) { $null } else { @{ kind = 'MountCompanion'; caster = 'owner'; target = 'pet'; reason = $reason } }) }
    if ($up) { $result.pair = @{ id = '11111111-2222-3333-4444-555555555555'; generation = 3; rider = 'owner'; mount = 'pet' } }
    if ($Taken) { $result.removed = @{ f = 1002; injected = $true } }
    return @{ id = $Step; do = 'mount'; result = $result }
}
function New-Run([string]$Plan, [switch]$Stale) {
    $steps = if ($Plan -ceq 'horse-fades') { (New-Walk 'plain' -Medium), (New-Walk 'held' -Stale:$Stale), (New-Walk 'gone' 'mount' 2 -Stale:$Stale), (New-Walk 'fresh' -Stale:$Stale), (New-Walk 'faded' 'rider' 2 -Stale:$Stale), @{ id = 'end'; do = 'observe'; result = @{ seat = @(@{ mounted = $true; riderSize = 'Medium'; pair = @{ id = '11111111-2222-3333-4444-555555555555' } }) } } }
        else { (New-Walk 'plain' -Medium -Turn -From 6.5), (New-Walk 'frozen' -Turn -From 6.5 -Stale:$Stale), (New-Walk 'lost' 'rider' 0.5 -Taken -Turn -From 6.5 -Stale:$Stale) }
    if ($Plan -ceq 'horse-fades-tb') { foreach ($r in $steps[1].result.trace) { foreach ($x in @($r.rider.facts)) { $x[1] = 1.0; $x[2] = 501.0 } } }
    $events = @(@('gone','riderMount',$growth), @('faded','rider',$enlarge) | ForEach-Object { @{ n = 1; step = $_[0]; k = 'buff-'; unit = $_[1]; buff = 'X:' + $_[2]; t = 500.6667; f = 1004 } })
    $run = @{ steps = @($steps); events = $events; units = @{ rider = @{ id = 'owner' }; riderMount = @{ id = 'pet' } }; finish = @{ mounted = 0 } }
    return ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $run -Depth 20 -Compress)
}
function Read-Mount([string]$Plan, [scriptblock]$Change = { }, [switch]$Stale) {
    $run = New-Run $Plan -Stale:$Stale; $of = { param($Step) @($run.steps | Where-Object { $_.id -ceq $Step })[0].result }; $row = { param($Step, $At) @((& $of $Step).trace | Where-Object { $_.at -ceq $At })[0] }
    & $Change; & (Join-Path $PSScriptRoot "runtime/cavalier-plans/$Plan.assert.ps1") $run
}
function Good([string]$What, [scriptblock]$Body) { try { $null = & $Body } catch { throw "FAIL ${What}: $($_.Exception.Message)" }; $script:passed++; Write-Output "PASS $What" }
function Refused([string]$What, [string]$Reason, [scriptblock]$Body) {
    $said = $null; try { $null = & $Body } catch { $said = $_.Exception.Message }
    if ($null -eq $said -or $said -cnotlike "*$Reason*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS refused: $What"
}
$rt = 'horse-fades'; $tb = 'horse-fades-tb'
Good 'real time: every order that may, puts its rider up' { Read-Mount $rt }
Good 'in a turn: every order puts its rider up' { Read-Mount $tb }
# The defect in question, as the engine's code predicts it: only the order whose rider shrinks on the way fails.
Refused 'real time: the order keeps the distance of its click' 'faded was delivered 3.45 m away, where 3.2424 m are legal: the order had kept 3.45 m. Refusal: Move next' { Read-Mount $rt -Stale }
Refused 'in a turn: the order keeps the distance of its click' 'lost was delivered 3.45 m away' { Read-Mount $tb -Stale }
$cases = @(
    @('clicked next to the companion', 'already next to the companion', { (& $row 'faded' 'click').apart = 3.3 }),
    @('clicked without the effect', 'was clicked without the effect', { (& $row 'faded' 'click').rider.facts = @() }),
    @('the effect outlives the order', 'outlived the order', { foreach ($r in (& $of 'faded').trace) { $r.rider.facts = (& $row 'faded' 'click').rider.facts } }),
    @('the effect ends before the first step', 'before the rider walked', { $t = (& $of 'faded').trace; $t[1].rider.facts = @() ; $t[2].rider.facts = @(); $t[3].rider.facts = @(); $t[4].rider.facts = @(); $t[5].rider.facts = @() }),
    @('the effect ends when the order has begun', 'when the order had begun', { foreach ($r in @((& $of 'faded').trace | Where-Object { $_.at -cin 'init','frame' })) { $r.rider.facts = (& $row 'faded' 'click').rider.facts } }),
    @('the plan takes the effect away', 'the effect was taken away', { (& $of 'faded') | Add-Member removed ([pscustomobject]@{ f = 1 }) }),
    @('no end of the effect by the game', 'did not run out by itself', { $run.events = @($run.events | Where-Object { $_.step -cne 'faded' }) }),
    @('an end before its time', 'did not run out by itself', { @($run.events | Where-Object { $_.step -ceq 'faded' })[0].t = 500.2 }),
    @('a second order', 'is not one order', { (& $of 'faded').orders = 2 }),
    @('rows of another order', 'mixes two orders', { (& $row 'faded' 'start').order = 8 }),
    @('delivered for another pair', 'for somebody else', { (& $row 'faded' 'deliver').target = 'other' }),
    @('the companion walks', 'let the companion move', { (& $row 'faded' 'start').mount.where = @(1.0, 0.0, 0.0) }),
    @('a detour', 'the lane was not clear', { (& $of 'faded').trace[5].rider.where = @(8.0, 0.0, 3.0) }),
    @('something in between', 'lost the line of sight', { (& $of 'faded').trace[5].sight = $false }),
    @('a cut trace', 'lost 3 rows', { (& $of 'faded').dropped = 3 }),
    @('a pause on the way', 'was paused', { (& $of 'faded').trace[5].paused = $true }),
    @('the Horse shrinks as well', 'did not stay Huge', { (& $row 'faded' 'settled').mount.size = 'Large' }),
    @('mounted, but refused as well', 'did not mount', { (& $of 'faded').refusal = [pscustomobject]@{ reason = 'x' } }),
    @('accepted twice', 'was counted as', { (& $of 'faded').counted.accepted = 2 }),
    @('another companion', 'does not identify the declared rider and pet', { (& $of 'faded').pair.mount = 'other' }),
    @('a free order', 'the plain order 3 s', { (& $row 'faded' 'settled').rider.actions = @(0.0, 0.0, 0.0) }),
    @('an order that costs a second action', 'cost 3 s of action 0', { (& $row 'faded' 'settled').rider.actions = @(3.0, 3.0, 0.0) }),
    @('a pair that ends at once', 'did not last', { (& $of 'end').seat[0].mounted = $false }),
    @('an enlarged rider who was not', 'has a Medium rider', { (& $row 'held' 'click').rider.size = 'Medium' }),
    @('a Large rider on a Large Horse', 'mounted a Large Horse', { (& $of 'gone').mounted = $true }),
    @('a refusal for the distance instead of the size', 'for another reason', { (& $of 'gone').refusal.reason = 'Move next to your companion before mounting.' }))
foreach ($c in $cases) { Refused "real time: $($c[0])" $c[1] { Read-Mount $rt $c[2] } }
$cases = @(
    @('game time passes', 'passed inside the turn', { (& $row 'frozen' 'deliver').s = 500.4; foreach ($at in 'delivered','end','settled') { (& $row 'frozen' $at).s = 500.4 } }),
    @('the effect has long to go', 'not in its last second', { (& $row 'frozen' 'click').rider.facts[0][1] = 9.0 }),
    @('another turn', 'left the rider''s own turn', { (& $row 'lost' 'settled').turn = @('pet', 'Acting') }),
    @('a spent action before', 'began with a spent action', { (& $row 'lost' 'click').rider.actions = @(6.0, 0.0, 0.0) }),
    @('an unpaid order', 'cost only', { (& $row 'lost' 'settled').rider.actions = @(0.0, 0.0, 0.0) }),
    @('nothing taken away', 'took nothing away', { (& $row 'lost' 'removed').at = 'frame' }))
foreach ($c in $cases) { Refused "in a turn: $($c[0])" $c[1] { Read-Mount $tb $c[2] } }
# ---- the step's vocabulary, by the launcher's own validator
function Read-Plan([string]$Step, [scriptblock]$Change) {
    $plan = ConvertFrom-Json -InputObject (Read-KmcPlanText (Join-Path $PSScriptRoot 'runtime/cavalier-plans/horse-fades.json'))
    $it = @($plan.steps | Where-Object { $_.id -ceq $Step })[0]; & $Change; Assert-KmcCavalierPlanDocument $plan
}
Good 'the reviewed real-time plan' { Read-Plan 'faded' { } }
foreach ($c in @(
    @('a fading effect without a trace', 'faded', 'is not traced', { $it.PSObject.Properties.Remove('traced') }),
    @('a refusal without a trace', 'gone', 'is not traced', { foreach ($n in 'traced','fades','of','left') { $it.PSObject.Properties.Remove($n) } }),
    @('traced: false', 'faded', 'traces no one order', { $it.traced = $false }),
    @('traced as a word', 'faded', 'is not true or false', { $it.traced = 'yes' }),
    @('an effect that fades and is taken away', 'faded', 'traces no one order', { $it | Add-Member loses $it.fades }),
    @('an effect of nobody', 'faded', 'traces no one order', { $it.PSObject.Properties.Remove('of') }),
    @('an effect of another unit', 'faded', 'traces no one order', { $it.of = 'main' }),
    @('a holder without an effect', 'plain', 'traces no one order', { $it | Add-Member of 'rider' }),
    @('a click with too much time left', 'faded', 'traces no one order', { $it.left = 9 }),
    @('a click after the end', 'faded', 'traces no one order', { $it.left = 0 }),
    @('a refusal as a word', 'gone', 'is not true or false', { $it.refuse = 'yes' }),
    @('a second order while riding', 'off-plain', 'traces no one order', { $it.do = 'mount'; $it | Add-Member traced $true }))) { Refused "the step: $($c[0])" $c[2] { Read-Plan $c[1] $c[3] } }
# ---- the trace's own hooks
function Check([bool]$Is, [string]$What) { if (-not $Is) { throw "FAIL $What" }; $script:passed++; Write-Output "PASS $What" }
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$layout = (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path ([IO.Path]::GetFullPath((Join-Path $root '../..'))) 'environment-intake.json')))).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'; $resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $wanted)
    $short = ($wanted.Name -split ',')[0]; if ($short.EndsWith('.resources') -or $resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1; if ($loaded) { return $loaded }
    $resolving[$short] = $true
    try { foreach ($dir in $managed, (Join-Path $managed 'UnityModManager')) { $path = Join-Path $dir "$short.dll"; if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }; return $null } finally { $resolving.Remove($short) } })
[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')); $kmc = [Reflection.Assembly]::LoadFile([IO.Path]::GetFullPath($Product))
$any = [Reflection.BindingFlags]'Public,NonPublic,Static,Instance'; $type = $kmc.GetType('KingmakerMountedCombat.Diagnostics.MountApproachTrace', $true)
$own = $kmc.GetTypes() | Where-Object { $_.Name -cin 'NativeMountedControlService','MountedPlayerActionController' }
$targets = @(@($own | ForEach-Object { $_.GetMethods($any) }) | Where-Object { $_.Name -ceq 'PrepareNativeMountApproach' -or ($_.Name -ceq 'TryExecuteNativeMount' -and $_.GetParameters().Count -eq 3) })
Check ($targets.Count -eq 2) 'the two product methods the trace reads exist once each'
$harmony = [Harmony12.HarmonyInstance]::Create('KmcTestMountApproach')
function Get-Hooks { $n = 0; $patched = @($harmony.GetPatchedMethods()); foreach ($m in $targets) { if ($patched -notcontains $m) { continue }; $info = $harmony.GetPatchInfo($m); if ($null -ne $info) { $n += @(@($info.Prefixes) + @($info.Postfixes) | Where-Object { $null -ne $_ -and $_.owner -ceq 'KingmakerMountedCombat.Diagnostics.MountApproach' }).Count } }; return $n }
$new = { $type.GetConstructors($any)[0].Invoke(@($null, $null, $null, [string[]]@('a','b','a'), $null)) }
Check ((Get-Hooks) -eq 0) 'nothing is hooked before a trace'
$trace = & $new; Check ((Get-Hooks) -eq 3) 'a trace hooks the start of the order and both sides of its delivery'
$second = $null; try { $null = & $new } catch { $second = $_.Exception.ToString() }; Check ($second -clike '*Another mount order is being traced*' -and (Get-Hooks) -eq 3) 'a second trace is refused and leaves the first'
$trace.Dispose(); Check ((Get-Hooks) -eq 0) 'its end takes every hook back'; $trace.Dispose()
$trace = & $new; $trace.Dispose(); Check ((Get-Hooks) -eq 0) 'the next one works like the first'
# Ordinary play makes none: the one place is the traced step of a native plan.
$made = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.cs' | Where-Object { [IO.File]::ReadAllText($_.FullName).Contains('new MountApproachTrace(') } | ForEach-Object { $_.Name })
Check (($made -join ',') -ceq 'RuntimeAutomationHost.MountApproach.cs') 'only the plan engine makes a trace'
Write-Output "Mount approach: $passed checks passed"
