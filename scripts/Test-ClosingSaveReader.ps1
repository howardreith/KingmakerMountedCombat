[CmdletBinding()]
param()
# The save of a fight while the pair's size runs out, and its load (runtime/ClosingSaveChecks.ps1; plan bearboar-bear-savepaused in real time and paused, plan
# bearboar-bear-saveturns in turns), on made-up records: a sound one passes, and one with a single deliberate defect is refused for that defect. Offline; says nothing
# about the game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierStrikeAttempts.ps1')
$script:pass = 0; $script:fail = 0
function Try-It([string]$What, [string]$Why, [scriptblock]$Body) {
    $said = $null; try { $null = & $Body 6>$null } catch { $said = $_.Exception.Message }
    if ($(if ($Why) { $said -clike "*$Why*" } else { $null -eq $said })) { $script:pass++; Write-Output "PASS $What" } else { $script:fail++; Write-Output "FAIL $What, said '$said'" }
}
function Copy-Json($Value) { return ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 15) }
# The recorder's own conversion of a fight, compiled with the product's own classes, under JSON defaults like the game's (tests/ClosingSave/ClosingFightProbe.cs).
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..')); $probe = Join-Path $repo 'obj/closing-fight-probe'; [void][IO.Directory]::CreateDirectory($probe)
$managed = Join-Path (ConvertFrom-Json ([IO.File]::ReadAllText([IO.Path]::GetFullPath((Join-Path $repo '../../environment-intake.json'))))).requestedLayout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$compiler = @(& (Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe') -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe') | Select-Object -First 1
$sources = @('Integration/MountedSaveData','Integration/SavedCombatData','Domain/PairedActivationSnapshot','Integration/MountedLoadAdmissionPolicy','Integration/MountedArchiveData','Domain/MountedControlSlotPolicy','Domain/NativeMountedControl','Integration/MountedArchiveCodec',
    'Integration/NativeMountedSaveFormat','Integration/RetainedNativeReentryPolicy','Domain/DeclaredSmallRiderBody','Domain/MountedRiderProfileCatalog','Domain/StockCompanionMounts','Domain/MountedRiderPoseProfile','Domain/PoseVector3','Diagnostics/ClosingFightRecord' |
    ForEach-Object { Join-Path $repo "src/KingmakerMountedCombat/$_.cs" }) + (Join-Path $repo 'tests/ClosingSave/ClosingFightProbe.cs')
& $compiler /nologo /nowarn:0649 /target:library /langversion:7.3 "/out:$probe/ClosingFightProbe.dll" "/reference:$managed/Newtonsoft.Json.dll" $sources; if ($LASTEXITCODE -ne 0) { throw 'The recorder''s conversion of a fight does not compile.' }
[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Newtonsoft.Json.dll')); [void][Reflection.Assembly]::LoadFrom((Join-Path $probe 'ClosingFightProbe.dll'))
function New-Recorded($Fight) { return ConvertFrom-Json ([ClosingFightProbe]::Record((ConvertTo-Json -InputObject $Fight -Depth 15))) }
$bear = 'a207eff7953731b44acf1a3fa4354c2d'; $profileId = 'medium-humanoid-bear-v1'; $pair = '11111111-2222-3333-4444-555555555555'; $foe = '99999999-2222-3333-4444-555555555555'; $sha = 'c' * 64
$over = 'This Bear is Medium now. The mount must be at least one size category larger than its rider. It can carry this Medium rider once it is Large or larger.'
function New-Unit([string]$Id, [string]$Blueprint, [string]$Size, $Actions, [int]$Hp) { return @{ id = $Id; name = $Id; customName = $null; blueprint = $Blueprint; size = $Size; originalSize = 'Medium'; level = 1; hp = $Hp; reactions = 1; conscious = $true; dead = $false; inGame = $true; actions = $Actions } }
$wait = 'PairOwnership: dismount after a size change is pending'
# Standard, move and swift action, initiative, reaction, reactions left and at most, the clock of the own round.
# With $Horse another of the party fights too: it shares the Bear's initiative, and both come before the rider.
$script:Horse = $false; $script:BearRandom = 18
function New-All([double]$Gone = 0) { $all = [ordered]@{}; foreach ($u in @(@($foe, 1.0, 0.0, 0.5), @('bear', 4.0, 3.0, 5.0), @('rider', 4.0, 0.0, 2.5)) + @(if ($script:Horse) { ,@('horse', 4.0, 0.0, 1.5) })) {
    $all[$u[0]] = @([Math]::Max(0.0, $u[1] - $Gone), [Math]::Max(0.0, $u[2] - $Gone), 0.0, 0.0, 0.0, 1, 1, (($u[3] + $Gone) % 6)) }; return $all }
function New-Event([int]$N, [string]$Kind, [string]$Unit, [int]$Frame, [int]$Round, [long]$Ticks = 0) { return @{ n = $N; f = $Frame; ticks = $Ticks; k = $Kind; unit = $Unit; round = $Round; current = $Unit; left = @(0.0, 0.0, 0.0); reactions = 1; most = 1 } }
function Add-Event($Of, $Event) { $Of.events = @(@($Of.events) + @(Copy-Json $Event) | Sort-Object { [int]$_.f }); $n = 0; foreach ($e in $Of.events) { $n++; $e.n = $n } }
function New-Row([string]$At, [int]$Frame, [string]$Bear, $Pair, [int]$Deferred, $Why, [bool]$Turns, $Wait = $null, [bool]$Scope = $false) { return @{ at = $At; f = $Frame; ticks = 4320000000; paused = -not $Turns; pair = $Pair; sizes = @('Medium', $Bear); deferred = $Deferred; waitsFor = $Why; wait = $Wait; scope = $Scope
    round = $(if ($Turns) { 2 } else { 0 }); turn = $(if ($Turns) { 'rider' } else { $null }); status = $(if ($Turns) { 'Acting' } else { $null }); rider = @(4.0, 0.0, 0.0); mount = @(4.0, 3.0, 0.0); all = (New-All) } }
function New-Fight($Paired, [bool]$Turns) {
    $actor = { param($Id, $S, $M, $Roll, $Blows = 0, $Random = 10) @{ InitiativeRandom = $Random; Native = @{ Id = $Id; Standard = $S; Move = $M; Swift = 0.0; Initiative = 0.0; Reaction = 0.0; ReactionsRemaining = 1 }; InCombat = $true; Prepared = $true; HitThisRound = $Blows -gt 0; InitiativeRoll = $Roll; CachedInitiative = $Roll; ExecutedAttacks = $Blows } }
    $move = @{ TimeMoved = 0.5; TimeForced = 0.0; TimeStepped = 0.0; MetresStepped = 0.0 }
    $fight = @{ TurnBased = $Turns; Round = 2; NextActor = $null; HasSurpriseRound = $true; StartTicks = 4230000000; RoundStartTicks = 4300000000; TurnStartTicks = 4310000000; TimeSinceStart = 9.0; TimeToNextRound = 4.0; Current = $(if ($Turns) { @{ ActorId = 'rider'; Status = 2; Movement = $move; ActingSurprise = $false } } else { $null })
        Roster = @(@('rider', 1), @('bear', 3), @($foe, 2) | ForEach-Object { @{ ActorId = $_[0]; Sequence = $_[1]; InitiativeProcessed = $true; Surprising = $false; Surprised = $false; ActingSurprise = $false; InitiativeOverride = $null } })
        Actors = @((& $actor 'rider' 4.0 0.0 14 1), (& $actor 'bear' 4.0 3.0 12), (& $actor $foe 1.0 0.0 5)); Paired = $Paired; HasEnemy = $true; HadEnemy = $true; BeforeCombatSelected = 'rider'
        Engagements = @(@{ From = $foe; To = 'bear'; SinceTicks = 4310000000 }); Allocations = @(foreach ($id in 'rider','bear') { @{ ActorId = $id; Round = 2; RoundStartTicks = 4300000000; GrantId = ('e' * 32) + ':1'; Prepared = $true; MoveObserved = $(if ($id -ceq 'bear') { 3.0 } else { 0.0 }); StandardCommitted = $true; Movement = $move } }) }
    if ($script:Horse) { $fight.Actors[1] = & $actor 'bear' 4.0 3.0 19 0 $script:BearRandom; $fight.Actors += & $actor 'horse' 4.0 0.0 19; $fight.Roster = @(@{ ActorId = 'horse'; Sequence = 3; InitiativeProcessed = $true; Surprising = $false; Surprised = $false; ActingSurprise = $false; InitiativeOverride = $null }, $fight.Roster[1], $fight.Roster[0], $fight.Roster[2]) }
    # In real time the product saves the fighters and whom they threaten, and nothing of turns (NativeCombatTurnPersistence.Capture).
    if (-not $Turns) { $fight = @{ TurnBased = $false; Actors = $fight.Actors; Engagements = $fight.Engagements; Roster = @(); Allocations = @() } }
    return New-Recorded $fight
}
function New-Owner([string]$State) { return @{ id = $pair; generation = 1; state = $State; rider = 'rider'; mount = 'bear' } }
# One actor's own turn as the product saves it, and what each of the pair was granted and is known to have spent (the Bear's ride is noted only as the pair is split).
function New-Context([string]$Of) { return @{ ActorId = $Of; Status = 2; Movement = @{ TimeMoved = 0.5; TimeForced = 0.0; TimeStepped = 0.0; MetresStepped = 0.0; StepImmune = $false; AiStep = $false; AutoStop = $false }; AttackMode = 0; MovementLimit = 0; GroundLimit = 0; ModifyCurrent = $false; ModifyRequested = $false; SmartIndex = 0; SmartManual = $false; ActingSurprise = $false; WaitingGetUp = $false; WasProne = $false; CanGetUp = $false; WaitedToEnd = 0.0; DelayTarget = $null } }
function New-Share([double]$S, [double]$M) { return @{ Granted = $true; Prepared = $true; Ended = $false; StandardObserved = $S; MoveObserved = $M; SwiftObserved = 0.0; ForfeitRecorded = $false; ForfeitSettled = $false; ForfeitAdded = 0.0 } }
# On foot in turns the ended pair stays registered to the end of its round; in real time, and at peace, nothing does.
function New-State([bool]$Mounted, [bool]$Turns, [bool]$Fighting = $true, [bool]$Fresh = $false) {
    $size = $(if ($Mounted) { 'Large' } else { 'Medium' }); $split = -not $Mounted -and $Turns -and $Fighting
    $paired = $(if ($Turns) { @{ RiderId = 'rider'; MountId = 'bear'; SplitReleaseRound = $(if ($Mounted) { -1 } else { 2 }); PendingSplitId = $null; PendingSplitRound = 0; RenewalNotBeforeTicks = 4310000000; BoundaryIsCurrent = $true; Boundary = $null; Partner = (New-Context 'bear')
            Activation = @{ EncounterId = 'e' * 32; Sequence = 1; Ending = $false; Finalized = $false; Split = -not $Mounted; Suspended = $false; Rider = (New-Share 4.0 0.0); Mount = (New-Share 4.0 $(if ($Mounted) { 0.0 } else { 3.0 })) } } } else { $null })
    $owners = @(if ($Mounted) { New-Owner 'Active' } elseif ($split) { New-Owner 'Detached' })
    # Set down in a pause, the rider keeps the game's mark against reactions until the fight ticks again.
    $fight = New-Fight $paired $Turns; if (-not $Mounted -and -not $Turns -and -not $Fresh) { $fight.Actors[0].PreventNextReaction = $true }
    return @{ frame = 900; gameSeconds = 43200.5; paused = $Fighting -and -not $Turns; inCombat = $Fighting; mode = $(if ($Turns) { 'Default' } else { 'Pause' }); rider = (New-Unit 'rider' ('a' * 32) 'Medium' @(4.0, 0.0, 0.0) 280); mount = (New-Unit 'bear' $bear $size @(4.0, 3.0, 0.0) 290); petOfRider = 'bear'; masterOfMount = 'rider'
        activePair = $Mounted; pairState = $(if ($Mounted) { 'Mounted' } else { $null }); mounted = $Mounted; pairId = $(if ($Mounted) { $pair } else { $null }); pairGeneration = $(if ($Mounted) { 1 } else { $null }); pairRider = $(if ($Mounted) { 'rider' } else { $null }); pairMount = $(if ($Mounted) { 'bear' } else { $null })
        profile = $(if ($Mounted) { $profileId } else { $null }); refusal = $(if (-not $Mounted) { $over } else { $null }); residue = @{ views = $true; poses = [int]$Mounted; carried = $Mounted; points = [int]$Mounted; owned = $owners.Count; held = $(if ($Fresh) { $null } else { $Mounted }) }; owners = $owners
        ties = $(if ($script:Horse) { @{ rider = @(2, 14, 400); bear = @([int](-not $Mounted), $(if ($Mounted) { 11 } else { 13 }), 300); horse = @(1, 13, 200); $foe = @(1, 12, 100) } } else { @{ rider = @(2, 14, 400); bear = @([int](-not $Mounted), $(if ($Mounted) { 11 } else { 13 }), 300); $foe = @(1, 12, 100) } })
        row = (New-Row 'state' 900 $size $(if ($Mounted) { 'Mounted' } else { $null }) ([int](-not $Mounted)) $null $Turns $(if (-not $Mounted) { 'ReadyToSerialize' } else { $null })); fight = $fight; deferred = [int](-not $Mounted); damage = @{ rider = 0; mount = 0 } }
}
# A saved fight in which the product holds no part of the Bear's in the rider's turn.
function Set-Partless($Fights) { foreach ($f in $Fights) { $f.Paired.Partner = $null } }
# A round in turns, played out by the game's rules one twentieth of a second after another: time passes only between two turns, and everybody's clocks run off with it. The
# next one waits until his initiative and the longer of his standard and move action have run off; then he has nothing to pay and every reaction. The player ends his turns
# at once (6, 3 and 6 s), the enemy's ends by itself (6 s for the standard action), and the rider's first ends the Bear's part too (unless $Open).
# $Plan: round and unit. $Seen: seconds of somebody's wait that are over before the look between the turns. $Freed: who owes no standard action from the first look on. $Shift: seconds by which somebody comes too late, or too early (negative).
function Set-Round($Of, $Plan, $Shift = @{}, [switch]$Open, [string]$Freed, $Seen = @{}) {
    $now = [long]4320000000; $since = 9.0; $until = 4.0; $began = [long]4300000000; $begun = [long]4310000000; $round = 2; $all = New-All; if ($Freed) { $all[$Freed][0] = 0.0 }; $n = 0; $Frame = 950; $events = @(); $turns = @(@{ round = 2; unit = 'rider'; pair = $null; ready = @(4.0, 0.0, 0.0); all = (Copy-Json $all); ended = (Copy-Json $all) }); $last = 'rider'
    foreach ($p in $Plan) {
        $all[$last][0] = 6.0; if ($last -cne $foe) { $all[$last][1] = 3.0; $all[$last][2] = 6.0 }; if ($n -eq 0 -and -not $Open) { $all['bear'][0] = 6.0; $all['bear'][1] = 3.0; $all['bear'][2] = 6.0 }
        if ($p[0] -ne $round) { $round = $p[0]; $began = $now; $until = 6.0 }
        $steps = 0; $who = $all[$p[1]]; $left = $who[3] + [Math]::Max($who[0], $who[1]); while ($left -gt 0.001) { $steps++; $left -= 0.05 }; if ($Shift[$p[1]]) { $steps += [int]($Shift[$p[1]] * 20) }
        $before = $(if ($Seen[$p[1]]) { [int]($Seen[$p[1]] * 20) } else { 0 }); if ($before -gt $steps) { throw 'More seen than waited.' }
        for ($i = 0; $i -le $steps; $i++) {
            if ($i -eq $before) { $turns[-1].over = @{ time = @{ now = $now; start = 4230000000; round = $began; turn = $begun; since = $since; until = $until }; all = (Copy-Json $all) } }
            if ($i -lt $steps) { $now += 500000; $since += 0.05; $until -= 0.05; foreach ($id in @($all.Keys)) { foreach ($k in 0..4) { $all[$id][$k] = [Math]::Max(0.0, $all[$id][$k] - 0.05) } } }
        }
        foreach ($k in 0..4) { $all[$p[1]][$k] = 0.0 }; $all[$p[1]][5] = $all[$p[1]][6]; $last = $p[1]; $Frame += 10; $begun = $now
        foreach ($kind in 'prepared','turn') { $n++; $e = New-Event $n $kind $last $Frame $round $now; if ($kind -ceq 'turn') { $e.all = Copy-Json $all; $e.time = @{ now = $now; start = 4230000000; round = $began; turn = $now; since = $since; until = $until } }; $events += $e }
        $turn = @{ round = $round; unit = $last; pair = $null }; if ($last -cne $foe) { $turn.ready = @(0.0, 0.0, 0.0); $turn.all = Copy-Json $all; $turn.ended = Copy-Json $all }; $turns += $turn
    }
    $turns[-1].Remove('ended'); $round = @{ from = 2; until = $Frame + 10; owners = @(); turns = $turns }
    if ($Of -is [Collections.IDictionary]) { $Of.round = $round; $Of.events = $events } else { $Of.round = Copy-Json $round; $Of.events = @(foreach ($e in $events) { Copy-Json $e }) }
}
# Every look at the clocks of such a round.
function Get-Times($Of) { return @($Of.events | Where-Object { $_.k -ceq 'turn' } | ForEach-Object { $_.time }) + @($Of.round.turns | Where-Object { $_.PSObject.Properties['over'] } | ForEach-Object { $_.over.time }) }
# The rider, the enemy, and in the next round first the rider: his Bear, slower than he, has no turn of its own before his. Or the Bear before him.
$usual = @(@(2, $foe), @(3, 'rider')); $first = @(@(2, $foe), @(3, 'bear'), @(3, 'rider'))
# Seven seconds from $Past on, a look every tenth of a second; each standard action that has run off begins a round of its own.
function New-Clock([double]$Past = 0) { return @(0..70 | ForEach-Object { $s = $_ / 10 + $Past; @{ f = 950 + $_; ticks = 4320000000 + [long]($s * 1e7); pair = $null; all = (New-All $s) } }) }
function New-Rounds([double]$Past = 0) { $n = 0; return @(foreach ($u in @($foe, 1.0), @('bear', 4.0), @('rider', 4.0)) { $n++; $look = [int][Math]::Ceiling([Math]::Round(($u[1] - $Past) * 10, 6)); New-Event $n 'prepared' $u[0] (950 + $look) 0 (4320000000 + [long](($look / 10 + $Past) * 1e7)) }) }
# The enemy struck before the save too, and his action runs off a tenth of a second after it, before the load is looked at: a round of his own begins and clears his blow.
function Set-Recovered($Save, $Load) {
    foreach ($x in $Save.before, $Save.committed) { $x.row.all.$foe[0] = 0.1; $x.fight.Actors[2].Native.Standard = 0.1; $x.fight.Actors[2].ExecutedAttacks = 1; $x.fight.Actors[2].HitThisRound = $true }; foreach ($r in $Save.rows) { $r.all.$foe[0] = 0.1 }
    foreach ($o in $Save, $Load) { foreach ($i in 0..70) { $o.clock[$i].all.$foe[0] = $(if ($o -eq $Save -and $i -eq 0) { 0.1 } else { 0.0 }) }; $e = @($o.events | Where-Object { $_.unit -ceq $foe })[0]; $e.ticks = 4321000000; $e.f = $(if ($o -eq $Save) { 951 } else { 890 }) }
    foreach ($x in $Load.loaded, $Load.later) { $x.row.all.$foe[0] = 0.0; $x.fight.Actors[2].Native.Standard = 0.0 }
}
# Somebody's reaction spent before the save, $Clock seconds of it still to run; it is back from look $Back on.
function Set-Spent($States, $Of, [int]$Back, [double]$Clock = 5.4, [string]$Unit = $foe) {
    foreach ($x in $States) { $x.row.all.$Unit[4] = $Clock; $x.row.all.$Unit[5] = 0; $a = @($x.fight.Actors | Where-Object { $_.Native.Id -ceq $Unit })[0].Native; $a.Reaction = $Clock; $a.ReactionsRemaining = 0 }; foreach ($r in $Of.rows) { $r.all.$Unit[4] = $Clock; $r.all.$Unit[5] = 0 }
    foreach ($i in 0..70) { $Of.clock[$i].all.$Unit[4] = [Math]::Max(0.0, $Clock - $i / 10); $Of.clock[$i].all.$Unit[5] = [int]($i -ge $Back) }
}
# The other order: the Bear stands before the rider and has its own turn in the next round, before his.
function Set-BearFirst($Fight, $Of) {
    foreach ($f in $Fight) { $f.Roster = @($f.Roster[1], $f.Roster[0], $f.Roster[2]); $f.Actors[1].InitiativeRoll = 16; $f.Actors[1].CachedInitiative = 16 }
    foreach ($o in $Of) { Set-Round $o $first }
}
# The rider and the enemy with one initiative, the Bear after them; $Swapped: the fights in which the enemy now stands before the rider, though nothing else tells of it.
function Set-Tied($Fights, $Swapped = @()) { foreach ($f in $Fights) { $f.Actors[2].InitiativeRoll = 14; $f.Actors[2].CachedInitiative = 14; $one, $two, $three = $f.Roster; $f.Roster = @($one, $three, $two) }; foreach ($f in $Swapped) { $one, $two, $three = $f.Roster; $f.Roster = @($two, $one, $three) } }
$behind = @(@(3, $foe), @(3, 'rider')); $alone = @(,@(3, 'rider'))
# DATA, run cav08-plan-bearboar-bear-saveturns-01, had the grown Bear seconds behind the other Horse. With one roll less for that Horse they share an initiative: the Horse comes first
# for its bonus until the growth is over, and in the next round the Bear for its random number (18 against 10; not with 8).
$changed = @(@(2, $foe), @(3, 'bear'), @(3, 'horse'), @(3, 'rider')); $unchanged = @(@(2, $foe), @(3, 'horse'), @(3, 'bear'), @(3, 'rider'))
function New-Four([string]$Of, $Plan, [int]$Random = 18) { $script:Horse = $true; $script:BearRandom = $Random; try { $x = $(if ($Of -ceq 'save') { New-Save $true } else { New-Load $true }); Set-Round $(if ($Of -ceq 'save') { $x } else { $x.bearBoarCold }) $Plan; $x = Copy-Json $x; return $(if ($Of -ceq 'save') { $x } else { $x.bearBoarCold }) } finally { $script:Horse = $false } }
# In a record of a fight in turns, somebody's clocks from the start of turn $From on, wherever they are looked at.
function Set-Later($Of, [int]$From, [string]$Unit, [int]$Field, [double]$Value) {
    for ($i = $From; $i -lt @($Of.round.turns).Count; $i++) { $t = $Of.round.turns[$i]; if ($i) { @($Of.events | Where-Object { $_.k -ceq 'turn' })[$i - 1].all.$Unit[$Field] = $Value; $Of.round.turns[$i - 1].over.all.$Unit[$Field] = $Value }
        foreach ($look in 'all','ended') { if ($t.PSObject.Properties[$look]) { $t.$look.$Unit[$Field] = $Value } }; if ($t.unit -ceq $Unit -and $Field -lt 3 -and $t.PSObject.Properties['ready']) { $t.ready[$Field] = $Value } }
}
function New-Save([bool]$Turns) {
    $rows = @((New-Row 'rest' 905 'Large' 'Mounted' 0 $null $Turns), (New-Row 'ended' 905 'Medium' 'Mounted' 0 $null $Turns), (New-Row 'asked' 905 'Medium' 'Mounted' 1 $wait $Turns), (New-Row 'frame' 906 'Medium' $null 1 $wait $Turns), (New-Row 'frame' 907 'Medium' $null 1 $null $Turns 'ReadyToSerialize' $true), (New-Row 'after' 940 'Medium' $null 1 $null $Turns 'ReadyToSerialize'))
    $save = @{ turns = $Turns; before = (New-State $true $Turns); committed = (New-State $false $Turns); rows = $rows; dismounts = @(@{ f = 906; paused = -not $Turns; trigger = 'CompanionInvalidated'; rider = 'rider'; mount = 'bear'; deferred = 1; scope = $false }); saved = @{ riderId = 'rider'; mountId = 'bear'; pairId = $pair; profile = $profileId; foeId = $foe; gameSeconds = 43200.5; manual = @{ sha256 = $sha } } }
    if ($Turns) { Set-Round $save $usual } else { $save.clock = New-Clock; $save.events = New-Rounds }
    return $save
}
# The last look, at peace: the pair and the register, without the fight.
function New-Last([bool]$Turns) { $s = New-State $false $Turns $false $true; foreach ($name in 'row','fight','ties','deferred','damage') { $s.Remove($name) }; return $s }
# In real time the load is looked at a fifth of a second of game time after the save.
function New-Load([bool]$Turns) {
    $states = @(foreach ($i in 0, 1) { New-State $false $Turns $true $true })
    if (-not $Turns) { foreach ($i in 0, 1) { $s = $states[$i]; $s.paused = $false; $s.mode = 'Default'; $gone = 0.2 + 0.6 * $i; $s.row.all = New-All $gone; $s.row.ticks += [long]($gone * 1e7); $s.row.rider = @((4.0 - $gone), 0.0, 0.0); $s.row.mount = @((4.0 - $gone), (3.0 - $gone), 0.0)
        $s.fight.Actors[0].Native.Standard = 4.0 - $gone; $s.fight.Actors[1].Native.Standard = 4.0 - $gone; $s.fight.Actors[1].Native.Move = 3.0 - $gone; $s.fight.Actors[2].Native.Standard = 1.0 - $gone } }
    $b = @{ producer = "cav08-plan-bearboar-bear-save$(if ($Turns) { 'turns' } else { 'paused' })-01"; expect = 'on-foot'; waitSeconds = 0; riderId = 'rider'; mountId = 'bear'; profileId = $profileId; finished = $true; ending = @(@{ groups = @(@{ id = 'party'; counted = 2; fighters = @('rider','bear') }, @{ id = 'hostile'; counted = 1; fighters = @($foe) }) }, @{ groups = @(@{ id = 'party'; counted = 2; fighters = @('rider','bear') }) }, @{ groups = @() }); admitted = $true; riderFound = $true; mountFound = $true; dismountOrdered = $false; encounter = $true
        restoration = @{ semanticRestores = 3; presentationRestores = 0; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }; restorationAfter = @{ semanticRestores = 3; presentationRestores = 0; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }
        loaded = $states[0]; later = $states[1]; laterRow = @{ unit = 'rider'; mounted = $false }; final = @{ state = (New-Last $Turns); row = @{ mounted = $false; mountControl = @{ enabled = $false } } }; mode = @{ turnBased = $Turns; modeRestored = $true; autoEndRestored = $true }; modeRefreshes = 1 }
    if ($Turns) { Set-Round $b $usual } else { $b.clock = New-Clock 0.2; $b.events = New-Rounds 0.2 }
    return @{ bearBoarCold = $b }
}
function New-Request([bool]$Turns) { $kind = $(if ($Turns) { 'turns' } else { 'paused' }); return Copy-Json @{ scenario = 'bearboar-cold'; runId = "cav08-bearboar-cold-bear-save$kind-01"; cavalierCold = @{ producerRunId = "cav08-plan-bearboar-bear-save$kind-01"; mainId = 'main'; ownerId = 'owner'; petId = 'horse'; chargeTargetId = $foe; manual = @{ sha256 = $sha } }
    bearBoarCold = @{ riderId = 'rider'; mountId = 'bear'; profileId = $profileId; waitSeconds = 0; expect = 'on-foot'; transfer = 'none'; roof = $false } } }

foreach ($c in @(
    @('a sound save', 'both', '', { }),
    @('read as the other kind', 'both', 'the other kind of fight', { $s.turns = -not $s.turns }),
    @('the pause ends during the wait', 'paused', 'is not paused', { $s.rows[3].paused = $false }),
    @('no pause at all', 'paused', 'Not exercised', { $s.before.paused = $false; $s.before.mode = 'Default'; foreach ($r in $s.rows) { $r.paused = $false } }),
    @('a pause in the turn', 'turns', 'is paused', { $s.rows[3].paused = $true }),
    @('the clock runs during the pause', 'paused', 'clock ran', { $s.rows[4].ticks += 160000 }),
    @('the rider is never dismounted', 'both', 'never dismounted', { foreach ($i in 3..5) { $s.rows[$i].pair = 'Mounted'; $s.rows[$i].scope = $false; $s.rows[$i].waitsFor = $wait } }),
    @('written while still mounted', 'both', 'being written with the rider still mounted', { $s.rows[3].pair = 'Mounted'; $s.rows[3].scope = $true; $s.rows[3].waitsFor = $null }),
    @('let go while still mounted', 'both', 'let go before', { $s.rows[3].pair = 'Mounted'; $s.rows[3].waitsFor = $null }),
    @('the effect ended after the first decision', 'both', 'Not exercised', { $s.rows[1].deferred = 1; $s.rows[1].waitsFor = 'Command: ' }),
    @('the effect ended after the save began', 'both', 'Not exercised', { $s.rows[1].scope = $true }),
    @('the effect did not end', 'both', 'Not exercised', { $s.rows[1].sizes = @('Medium', 'Large') }),
    @('dismounted before the request', 'both', 'Not exercised', { $s.rows[1].pair = $null }),
    @('asked a frame later', 'both', 'Not exercised', { $s.rows[2].f = 906 }),
    @('held back by something else', 'both', 'first decision', { $s.rows[2].waitsFor = 'Projectile: ' }),
    @('held back by something else later', 'both', "waited for 'Command: '", { $s.rows[3].waitsFor = 'Command: ' }),
    @('no wait at all', 'both', 'first decision', { $s.rows[2].deferred = 0; $s.rows[2].waitsFor = $null }),
    @('a second wait', 'both', 'waited 2 time(s)', { foreach ($i in 4, 5) { $s.rows[$i].deferred = 2 } }),
    @('a wait that ran out', 'both', "ended with 'TimedOut'", { $s.committed.row.wait = 'TimedOut' }),
    @('no dismount seen', 'both', 'ended 0 time(s)', { $s.dismounts = @() }),
    @('dismounted twice', 'both', 'ended 2 time(s)', { $s.dismounts = @($s.dismounts[0], $s.dismounts[0]) }),
    @('dismounted by an order', 'both', "ended by 'Manual'", { $s.dismounts[0].trigger = 'Manual' }),
    @('another pair dismounted', 'both', 'not by the check of its size', { $s.dismounts[0].mount = 'horse' }),
    @('dismounted before the wait', 'both', 'not ended during the wait', { $s.dismounts[0].deferred = 0 }),
    @('dismounted as it was written', 'both', 'not ended during the wait', { $s.dismounts[0].scope = $true }),
    @('dismounted out of the pause', 'paused', 'not ended during the wait', { $s.dismounts[0].paused = $false }),
    @('the turn passes on during the wait', 'turns', 'the turn of', { $s.rows[4].turn = $foe }),
    @('the attack given back', 'both', 'what the rider owes', { $s.rows[4].rider = @(0.0, 0.0, 0.0) }),
    @('the dismount charged to the rider', 'both', 'what the rider owes', { $s.rows[3].rider = @(4.0, 3.0, 0.0) }),
    @('the attack given back in the saved fight only', 'turns', "the fight's actors", { $s.committed.fight.Actors[0].Native.Standard = 0.0 }),
    @('the rider''s blow forgotten during the wait', 'both', 'After the wait', { $s.committed.fight.Actors[0].ExecutedAttacks = 0 }),
    @('his hit forgotten during the wait', 'paused', 'what everybody owes', { $s.committed.fight.Actors[0].HitThisRound = $false }),
    @('somebody no longer prepared after the wait', 'paused', 'what everybody owes', { $s.committed.fight.Actors[1].Prepared = $false }),
    @('a move of somebody forgotten during the wait', 'paused', 'the fight has Actors.bear.LastMoveTicks as 0', { foreach ($x in $s.before, $s.committed) { foreach ($a in $x.fight.Actors) { $a | Add-Member LastMoveTicks 4319000000 -Force } }; $s.committed.fight.Actors[1].LastMoveTicks = 0 }),
    @('the enemy forgotten during the wait', 'turns', 'the fight has HasEnemy as False', { $s.committed.fight.HasEnemy = $false }),
    @('the rider set down in the pause without the game''s mark', 'paused', 'the fight has Actors.rider.PreventNextReaction as False', { $s.committed.fight.Actors[0].PreventNextReaction = $false }),
    @('the Bear marked with him', 'paused', 'the fight has Actors.bear.PreventNextReaction as True', { $s.committed.fight.Actors[1].PreventNextReaction = $true }),
    @('the enemy marked', 'paused', "the fight has Actors.$foe.PreventNextReaction as True", { $s.committed.fight.Actors[2].PreventNextReaction = $true }),
    @('the rider marked before the save already', 'paused', 'Not exercised: the rider was already barred', { $s.before.fight.Actors[0].PreventNextReaction = $true }),
    @('the mark still there in turns, where the fight ticks', 'turns', 'the fight has Actors.rider.PreventNextReaction as True', { $s.committed.fight.Actors[0].PreventNextReaction = $true }),
    @('no blow before the save', 'both', 'counts no blow of the rider', { foreach ($x in $s.before, $s.committed) { $x.fight.Actors[0].ExecutedAttacks = 0 } }),
    @('the attack given back in the saved fight only', 'paused', 'what everybody owes', { $s.committed.fight.Actors[0].Native.Standard = 0.0 }),
    @('somebody prepared once more', 'turns', "the fight's actors", { $s.committed.fight.Actors[2].Prepared = $false }),
    @('another round in the saved fight', 'turns', "the fight's round", { $s.committed.fight.Round = 3 }),
    @('the walk of the turn given back', 'turns', "the fight's turn", { $s.committed.fight.Current.Movement.TimeMoved = 0.0 }),
    @('the rider hurt by the dismount', 'both', 'hurt the rider', { $s.committed.damage.rider = 6; $s.committed.rider.hp = 274 }),
    @('the Bear hurt by it', 'both', 'hurt the mount', { $s.committed.damage.mount = 6; $s.committed.mount.hp = 284 }),
    @('the Bear''s hit points of the growth gone with it', 'both', '', { $s.committed.mount.hp = 286 }),
    @('somebody else''s action given back during the wait', 'both', 'what everybody owes', { $s.rows[4].all.$foe[0] = 0.0 }),
    @('somebody prepared during the wait', 'both', 'During the wait the game announced', { Add-Event $s (New-Event 0 'prepared' 'bear' 907 2) }),
    @('no record of the announcements', 'both', 'no record', { $s.PSObject.Properties.Remove('events') }),
    @('a fault in that record', 'both', 'faulty record', { $s.events[1].k = 'fault' }),
    @('something left of the mounting', 'both', 'left something of the mounting', { $s.committed.residue.points = 1 }),
    @('a boundary still held', 'both', 'left something of the mounting', { $s.committed.residue.held = $true }),
    @('a pair left behind', 'both', 'still holds a pair', { $s.committed.activePair = $true; $s.committed.pairState = 'Cleaning' }),
    @('an ended pair kept in real time', 'paused', 'still registers 1 pair(s)', { $s.committed.owners = @($s.before.owners); $s.committed.residue.owned = 1 }),
    @('the ended pair forgotten in its round', 'turns', 'registers 0 pairs', { $s.committed.owners = @(); $s.committed.residue.owned = 0 }),
    @('a second registered pair', 'turns', 'registers 2 pairs', { $s.committed.owners = @($s.committed.owners[0], $s.committed.owners[0]); $s.committed.residue.owned = 2 }),
    @('another ended pair', 'turns', 'another pair than the ended one', { $s.committed.owners[0].id = $foe }),
    @('another generation of it', 'turns', 'another pair than the ended one', { $s.committed.owners[0].generation = 2 }),
    @('it is not detached', 'turns', 'another pair than the ended one', { $s.committed.owners[0].state = 'Active' }),
    @('an uncounted registration', 'both', 'registered pairs and names', { $s.committed.residue.owned = 3 }),
    @('the Bear not held back', 'turns', 'hold the Bear back', { $s.committed.fight.Paired.SplitReleaseRound = 1 }),
    @('the pair not split', 'turns', 'hold the Bear back', { $s.committed.fight.Paired.Activation.Split = $false }),
    @('asked before the attack', 'both', 'nothing a load could give back', { $s.before.row.rider = @(0.0, 0.0, 0.0) }),
    @('a second pair in the round', 'turns', 'has a pair again', { $s.round.turns[1].pair = 'Mounted' }),
    @('a round that stops short', 'turns', 'has the turns', { $s.round.turns = @($s.round.turns[0..1]) }),
    @('a round shifted by one', 'turns', 'does not go from', { $s.round.from = 3; foreach ($t in $s.round.turns) { $t.round++ } }),
    @('the Bear before the rider in the order, and its own next turn', 'turns', '', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s) }),
    @('that turn left out', 'turns', 'has the turns', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Round $s $usual }),
    @('that turn never prepared', 'turns', 'native preparations', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); $whole = $s.round; Set-Round $s $usual; $s.round = $whole }),
    @('an order bent by a delay', 'turns', 'Not exercised', { foreach ($f in $s.before.fight, $s.committed.fight) { $f.Roster[2].InitiativeOverride = 13 } }),
    @('an order that is not by initiative', 'turns', 'Not exercised', { foreach ($f in $s.before.fight, $s.committed.fight) { $f.Actors[2].InitiativeRoll = 20 } }),
    @('a turn begun with a reaction too few', 'turns', 'of 1 reactions', { $s.events[2].reactions = 0 }),
    @('the action given back before the turn is ended', 'turns', 'as the turn of rider in round 2 is ended', { $s.round.turns[0].ended.rider[0] = 0.0 }),
    @('the enemy''s action given back as the turn goes on', 'turns', 'his to play', { $s.round.turns[0].all.$foe[0] = 0.0; $s.round.turns[0].ended.$foe[0] = 0.0 }),
    @('the Bear before the rider loses its action between its start and its input', 'turns', 'bear owes 6 s for a standard action', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); $t = $s.round.turns[2]; $t.ready[0] = 6.0; $t.all.bear[0] = 6.0; $t.ended.bear[0] = 6.0 }),
    @('it loses its reaction there', 'turns', 'bear has 0 of 1 reactions', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); $s.round.turns[2].all.bear[5] = 0; $s.round.turns[2].ended.bear[5] = 0 }),
    @('it loses its action until its turn is ended', 'turns', 'as the turn of bear in round 3 is ended', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); $s.round.turns[2].ended.bear[0] = 6.0 }),
    @('its turn without a look', 'turns', 'does not say what everybody owes in the turn of bear', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); $s.round.turns[2].PSObject.Properties.Remove('all') }),
    @('its turn without a look at its end', 'turns', 'does not say what everybody owes in the turn of bear', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); $s.round.turns[2].PSObject.Properties.Remove('ended') }),
    @('the rider''s next turn with a reaction too few', 'turns', 'rider has 0 of 1 reactions', { $s.round.turns[2].all.rider[5] = 0 }),
    @('the Bear''s part of the round left open', 'turns', 'after the turn of rider in round 2: bear owes', { Set-Round $s $usual -Open }),
    @('no part of the Bear''s in that turn, and none paid for', 'turns', '', { Set-Partless @($s.before.fight, $s.committed.fight); Set-Round $s $usual -Open }),
    @('no part of the Bear''s, yet paid for', 'turns', 'after the turn of rider in round 2: bear owes', { Set-Partless @($s.before.fight, $s.committed.fight) }),
    @('a part of somebody else''s', 'turns', 'after the turn of rider in round 2: bear owes', { foreach ($x in $s.before, $s.committed) { $x.fight.Paired.Partner.ActorId = 'rider' } }),
    @('the Bear''s part of the turn lost by the dismount, and not paid for', 'turns', "the fight has Paired.Partner as nothing", { Set-Partless @($s.committed.fight); Set-Round $s $usual -Open }),
    @('the same, the Bear first', 'turns', "the fight has Paired.Partner as nothing", { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Partless @($s.committed.fight); Set-Round $s $first -Open }),
    @('a part of the turn that the Bear had not before', 'turns', "the fight has Paired.Partner as gone", { Set-Partless @($s.before.fight) }),
    @('the turn no longer the pair''s after the dismount', 'turns', 'has Paired.BoundaryIsCurrent as False', { $s.committed.fight.Paired.BoundaryIsCurrent = $false }),
    @('the Bear''s part ended by the dismount', 'turns', 'has Paired.Activation.Mount.Ended as True', { $s.committed.fight.Paired.Activation.Mount.Ended = $true }),
    @('the Bear''s grant taken by the dismount', 'turns', 'has Paired.Activation.Mount.Granted as False', { $s.committed.fight.Paired.Activation.Mount.Granted = $false }),
    @('another grant after the dismount', 'turns', 'has Paired.Activation.Sequence as 2', { $s.committed.fight.Paired.Activation.Sequence = 2 }),
    @('the whole turn closed by the dismount', 'turns', 'has Paired.Activation.Finalized as True', { $s.committed.fight.Paired.Activation.Finalized = $true }),
    @('the Bear''s step given back by the dismount', 'turns', 'has Paired.Partner.Movement.TimeMoved as 0', { $s.committed.fight.Paired.Partner.Movement.TimeMoved = 0.0 }),
    @('another time for the pair''s next turn', 'turns', 'has Paired.RenewalNotBeforeTicks as', { $s.committed.fight.Paired.RenewalNotBeforeTicks = 4370000000 }),
    @('a cost noted that nobody paid', 'turns', 'has Paired.Activation.Mount.MoveObserved as 6', { $s.committed.fight.Paired.Activation.Mount.MoveObserved = 6.0 }),
    @('a cost forgotten', 'turns', 'has Paired.Activation.Rider.StandardObserved as 0', { $s.committed.fight.Paired.Activation.Rider.StandardObserved = 0.0 }),
    @('a cost noted before already', 'turns', '', { $s.before.fight.Paired.Activation.Mount.MoveObserved = 3.0 }),
    @('another choice of the pointer', 'turns', '', { $s.committed.fight.Paired.Partner.AttackMode = 1; $s.committed.fight.Paired.Partner.SmartIndex = 2 }),
    @('two with one initiative', 'turns', '', { Set-Tied @($s.before.fight, $s.committed.fight) }),
    @('two of the party with one initiative, the Bear first once its growth is over', 'turns', '', { $s = New-Four 'save' $changed }),
    @('the old order kept in the next round', 'turns', 'has the turns', { $s = New-Four 'save' $unchanged }),
    @('nothing to exchange them', 'turns', '', { $s = New-Four 'save' $unchanged 8 }),
    @('exchanged without a reason', 'turns', 'has the turns', { $s = New-Four 'save' $changed 8 }),
    @('exchanged in the saved round already', 'turns', 'the fight has Roster.0.ActorId as bear', { $s = New-Four 'save' $changed; $r = $s.committed.fight.Roster; $s.committed.fight.Roster = @($r[1], $r[0], $r[2], $r[3]) }),
    @('exchanged, and the Horse has no turn', 'turns', 'has the turns', { $s = New-Four 'save' @($changed[0], $changed[1], $changed[3]) }),
    @('exchanged, and the Bear has two', 'turns', 'has the turns', { $s = New-Four 'save' @($changed[0], $changed[1], $changed[2], $changed[1], $changed[3]) }),
    @('exchanged, and the Bear is not prepared', 'turns', 'native preparations', { $s = New-Four 'save' $changed; $s.events = @($s.events | Where-Object { -not ($_.k -ceq 'prepared' -and $_.unit -ceq 'bear') }); $n = 0; foreach ($e in $s.events) { $n++; $e.n = $n } }),
    @('exchanged, and the Bear is prepared twice', 'turns', 'native preparations', { $s = New-Four 'save' $changed; Add-Event $s @($s.events | Where-Object { $_.k -ceq 'prepared' -and $_.unit -ceq 'bear' })[0] }),
    @('one initiative, and no word of what parts them', 'turns', 'does not say what parts', { $s = New-Four 'save' $changed; $s.committed.PSObject.Properties.Remove('ties') }),
    @('one initiative, and the bonus as before the end of the growth', 'turns', 'has the turns', { $s = New-Four 'save' $changed; $s.committed.ties.bear = @(0, 11, 300) }),
    @('two alike to the last number, told by the hash', 'turns', '', { $s = New-Four 'save' $changed 10 }),
    @('two alike to the last number, against the hash', 'turns', 'has the turns', { $s = New-Four 'save' $unchanged 10 }),
    @('two alike in all', 'turns', 'Not exercised', { $s = New-Four 'save' $changed 10; $s.committed.ties.bear = @(1, 13, 200) }),
    @('no word of the ties where there is none', 'turns', '', { foreach ($x in $s.before, $s.committed) { $x.PSObject.Properties.Remove('ties') } }),
    @('two with one initiative, exchanged by the dismount: the enemy loses its turn', 'turns', 'the fight has Roster.0.ActorId as 99999999', { Set-Tied @($s.before.fight, $s.committed.fight) @($s.committed.fight); Set-Round $s $behind }),
    @('the enemy gone from the order', 'turns', 'the fight', { $s.committed.fight.Roster = @($s.committed.fight.Roster[0], $s.committed.fight.Roster[1]) }),
    @('a movement given back by the dismount', 'turns', 'has Allocations.bear.MoveObserved as 0', { $s.committed.fight.Allocations[1].MoveObserved = 0.0 }),
    @('another grant of movement', 'turns', 'has Allocations.rider.GrantId as', { $s.committed.fight.Allocations[0].GrantId = ('f' * 32) + ':2' }),
    @('a turn taken back to its preparation', 'turns', 'has Current.Status as 1', { $s.committed.fight.Current.Status = 1 }),
    @('fewer threatened by a smaller Bear', 'turns', '', { $s.committed.fight.Engagements = @() }),
    @('part of a wait over before the look between the turns', 'turns', '', { Set-Round $s $usual @{} -Seen @{ rider = 0.3; $foe = 0.1 } }),
    @('time let pass before that look, with nobody to wait for', 'turns', 'rider begins its turn in round 3 after 0.5 s, and was to wait 0', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Round $s $first @{ rider = 0.5 } -Seen @{ rider = 0.5 } }),
    @('the enemy kept waiting before that look', 'turns', 'begins its turn in round 2 after 1.5 s, and was to wait 1', { Set-Round $s $usual @{ $foe = 0.5 } -Seen @{ $foe = 0.6 } }),
    @('the same, the Bear first: it would have its turn two seconds early', 'turns', 'after the turn of rider in round 2: bear owes', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Round $s $first -Open }),
    @('the Bear begins before its wait is over', 'turns', 'bear begins its turn in round 3 after 4 s, and was to wait 5', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Round $s $first @{ bear = -1 } }),
    @('the rider begins again before his wait is over', 'turns', 'rider begins its turn in round 3 after 4 s, and was to wait 5', { Set-Round $s $usual @{ rider = -1 } }),
    @('the enemy begins before its wait is over', 'turns', 'begins its turn in round 2 after 0.5 s, and was to wait 1', { Set-Round $s $usual @{ $foe = -0.5 } }),
    @('the rider kept waiting', 'turns', 'rider begins its turn in round 3 after 6 s, and was to wait 5', { Set-Round $s $usual @{ rider = 1 } }),
    @('the rider after the Bear kept waiting', 'turns', 'rider begins its turn in round 3 after 0.5 s, and was to wait 0', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Round $s $first @{ rider = 0.5 } }),
    @('no look after a turn', 'turns', 'does not say what the turn of rider in round 2 cost', { $s.round.turns[0].PSObject.Properties.Remove('over') }),
    @('a turn whose end costs half', 'turns', 'after the turn of rider in round 2: rider owes 3 s for a standard action', { $s.round.turns[0].over.all.rider[0] = 3.0 }),
    @('the Bear''s action given back with it', 'turns', 'bear owes 0 s for a standard action', { Set-Later $s 1 'bear' 0 0.0 }),
    @('the enemy''s action written off with it', 'turns', '99999999-2222-3333-4444-555555555555 owes', { Set-BearFirst @($s.before.fight, $s.committed.fight) @($s); Set-Later $s 2 $foe 1 4.0 }),
    @('an action in the round', 'turns', 'is not quiet, rider has acted', { Add-Event $s (New-Event 0 'act' 'rider' 955 2) }),
    @('a reaction in the round', 'turns', 'has taken a reaction', { Add-Event $s (New-Event 0 'reaction' 'bear' 955 2) }),
    @('a turn whose end costs nothing', 'turns', 'rider owes 0 s for a standard action', { Set-Later $s 1 'rider' 0 0.0 }),
    @('the round begun again on the clock', 'turns', 'the start of the round is', { $s.events[1].time.round = 4320000000 }),
    @('the rest of the round begun again', 'turns', 'the rest of the round is', { $s.events[1].time.until = 6.0 }),
    @('the fight begun again on the clock', 'turns', 'the start of the fight is', { foreach ($e in $s.events) { if ($e.k -ceq 'turn') { $e.time.start += 10000000; $e.time.since -= 1.0 } } }),
    @('the time of the fight against the game''s clock', 'turns', 'the fight has gone on for', { $s.events[1].time.since = 0.0 }),
    @('no word of the clocks', 'turns', 'how the clocks of the fight stand', { $s.events[1].PSObject.Properties.Remove('time') }),
    @('no word of what is owed as a turn begins', 'turns', 'does not say what everybody owes', { $s.events[3].PSObject.Properties.Remove('all') }),
    @('time passes without the clocks running off', 'turns', 'as the turn of rider in round 3 begins', { Set-Later $s 2 $foe 0 6.0 }),
    @('the clocks of the fight moved by the wait', 'turns', "the fight's clock", { $s.committed.fight.TimeToNextRound = 6.0 }),
    @('the round of the saved fight begun again', 'turns', "the fight's clock", { $s.committed.fight.RoundStartTicks = 4320000000 }),
    @('the ended pair kept past its round', 'turns', 'still registers 1 pair(s)', { $s.round.owners = @($s.committed.owners[0]) }),
    @('an action given back in the fight afterwards', 'paused', 'owes 0 s for a standard action', { foreach ($i in 10..70) { $s.clock[$i].all.rider[0] = 0.0 } }),
    @('an action given back little by little', 'paused', 'for a standard action', { foreach ($i in 0..70) { $s.clock[$i].all.rider[0] = [Math]::Max(0.0, 4.0 - 0.14 * $i) } }),
    @('an action that stops running off', 'paused', 'for a standard action', { foreach ($i in 10..70) { $s.clock[$i].all.rider[0] = 3.0 } }),
    @('an action owed out of nothing', 'paused', 'for a move action', { foreach ($i in 20..70) { $s.clock[$i].all.bear[1] = [Math]::Max(0.0, 5.0 - $i / 10) } }),
    @('the enemy''s action given back', 'paused', 'for a standard action', { foreach ($i in 3..70) { $s.clock[$i].all.$foe[0] = 0.0 } }),
    @('a new attack afterwards', 'paused', 'is not quiet, rider has acted', { foreach ($i in 45..70) { $s.clock[$i].all.rider[0] = 5.5 - ($i - 45) / 10 }; Add-Event $s (New-Event 0 'act' 'rider' 995 0 $s.clock[45].ticks) }),
    @('a round of the rider''s own too many', 'paused', 'a new round out of its time', { Add-Event $s (New-Event 0 'prepared' 'rider' 970 0 $s.clock[20].ticks) }),
    @('the same round twice', 'paused', 'began 2 rounds of its own', { Add-Event $s (New-Event 0 'prepared' 'rider' 990 0 $s.clock[40].ticks) }),
    @('a round of the enemy''s own lost', 'paused', 'lost the new round', { $s.events = @($s.events[1..2]); $s.events[0].n = 1; $s.events[1].n = 2 }),
    @('a turn in real time', 'paused', 'a turn of its own in real time', { Add-Event $s (New-Event 0 'turn' 'rider' 970 0) }),
    @('an attack before the last one is paid for', 'paused', 'is not quiet, rider has acted', { foreach ($i in 25..70) { $s.clock[$i].all.rider[0] = [Math]::Max(0.0, 5.5 - ($i - 25) / 10) }; Add-Event $s (New-Event 0 'act' 'rider' 975 0 $s.clock[25].ticks) }),
    @('the same without a word', 'paused', 'for a standard action', { foreach ($i in 25..70) { $s.clock[$i].all.rider[0] = [Math]::Max(0.0, 5.5 - ($i - 25) / 10) } }),
    @('a reaction in the fight afterwards', 'paused', 'has taken a reaction', { Add-Event $s (New-Event 0 'reaction' $foe 960 0 $s.clock[10].ticks) }),
    @('a reaction spent before, back in its time', 'paused', '', { Set-Spent @($s.before, $s.committed) $s 54 }),
    @('it is back a look late, its clock a hair above nothing', 'paused', '', { Set-Spent @($s.before, $s.committed) $s 55; $s.clock[54].all.$foe[4] = 0.00000252 }),
    @('it is back too early', 'paused', 'has 1 of 1 reactions, not 0', { Set-Spent @($s.before, $s.committed) $s 51 }),
    @('it is never back', 'paused', 'has 0 of 1 reactions, not 1', { Set-Spent @($s.before, $s.committed) $s 99 }),
    @('a reaction lost', 'paused', 'has 0 of 1 reactions, not 1', { foreach ($i in 10..70) { $s.clock[$i].all.$foe[5] = 0 } }),
    @('a reaction too many', 'paused', 'has 2 of 1 reactions', { foreach ($i in 10..70) { $s.clock[$i].all.rider[5] = 2 } }),
    @('the six seconds of somebody''s round begun again', 'paused', 'into its six seconds', { foreach ($i in 20..70) { $s.clock[$i].all.bear[7] = ($i - 20) / 10 % 6 } }),
    @('somebody gone from the fight', 'paused', 'others in the fight', { $s.clock[30].all.PSObject.Properties.Remove($foe) }),
    @('a pair again afterwards', 'paused', 'has a pair again', { $s.clock[30].pair = 'Mounted' }),
    @('the fight afterwards cut short', 'paused', 'ends too early', { $s.clock = @($s.clock[0..62]) }),
    @('a hole in the frames', 'both', 'does not follow frame', { $s.rows[4].f = 911 }))) {
    foreach ($turns in $(if ($c[1] -ceq 'both') { $false, $true } else { ,($c[1] -ceq 'turns') })) { Try-It "save, $(if ($turns) { 'in turns' } else { 'paused' }): $($c[0])" $c[2] { $s = Copy-Json (New-Save $turns); . $c[3]; Assert-KmcClosingSaveStep $s $turns } }
}
foreach ($c in @(
    @('a sound load', 'both', '', { }),
    @('the mark of the dismount come back with the fight', 'paused', '', { $b.loaded.fight.Actors[0].PreventNextReaction = $true }),
    @('the mark still there as the load has settled', 'paused', 'The later fight bars rider from reactions', { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].PreventNextReaction = $true } }),
    @('somebody else marked by the load', 'both', 'The loaded fight bars bear from reactions', { $b.loaded.fight.Actors[1].PreventNextReaction = $true }),
    @('a stale pair', 'both', 'still holds a pair', { $b.loaded.activePair = $true; $b.loaded.pairState = 'Mounted' }),
    @('a pose left on the rider', 'both', 'left something of the mounting', { $b.later.residue.poses = 1 }),
    @('the rider seated after the load', 'both', 'still seated', { $b.laterRow.mounted = $true }),
    @('a pair shown by the load', 'both', 'showed 1 pair(s)', { foreach ($n in 'restoration','restorationAfter') { $b.$n.presentationRestores = 1 } }),
    @('units given back twice', 'both', 'a second time', { $b.restorationAfter.semanticRestores = 6 }),
    @('the attack given back by the load', 'turns', "loaded fight's actors", { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].Native.Standard = 0.0 } }),
    @('the attack given back by the load', 'paused', 'for a standard action', { foreach ($r in @($b.loaded.row) + @($b.clock)) { $r.all.rider[0] = 0.0 }; $b.events = @($b.events | Where-Object { $_.unit -cne 'rider' }) }),
    @('the attack given back soon after the load', 'paused', 'for a standard action', { foreach ($i in 5..70) { $b.clock[$i].all.rider[0] = 0.0 } }),
    @('the enemy''s action lost by the load', 'paused', 'action, not', { foreach ($r in @($b.loaded.row) + @($b.clock)) { $r.all.$foe[0] = 7.5 - ($r.ticks - 4320000000) / 1e7 }; $b.events = @($b.events | Where-Object { $_.unit -cne $foe }); $n = 0; foreach ($e in $b.events) { $n++; $e.n = $n } }),
    @('somebody''s round begun again by the load', 'paused', 'into its six seconds', { foreach ($r in @($b.loaded.row) + @($b.clock)) { $r.all.bear[7] = (($r.ticks - 4320000000) / 1e7) % 6 } }),
    @('the move lost by the load', 'turns', "loaded fight's actors", { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].Native.Move = 3.0 } }),
    @('the move lost by the load', 'paused', 'action, not', { foreach ($r in @($b.loaded.row) + @($b.clock)) { $r.all.rider[1] = [Math]::Max(0.0, 3.0 - ($r.ticks - 4320000000) / 1e7) } }),
    @('the Bear prepared again after the load', 'turns', "the fight's actors", { $b.later.fight.Actors[1].Native.Move = 0.0 }),
    @('the turn started afresh', 'turns', "loaded fight's turn", { foreach ($n in 'loaded','later') { $b.$n.fight.Current.Movement.TimeMoved = 0.0 } }),
    @('the turn of somebody else', 'turns', "not in the rider's turn", { foreach ($n in 'loaded','later') { $b.$n.fight.Current.ActorId = $foe } }),
    @('another order of turns', 'turns', "loaded fight's order", { foreach ($n in 'loaded','later') { $b.$n.fight.Roster[1].Sequence = 4 } }),
    @('another initiative', 'paused', 'another initiative', { $b.loaded.fight.Actors[1].InitiativeRoll = 13 }),
    @('the enemy left out', 'paused', 'Others fight', { $b.loaded.fight.Actors[2].InCombat = $false }),
    @('the Bear let go by the load', 'turns', 'hold the Bear back', { foreach ($n in 'loaded','later') { $b.$n.fight.Paired.SplitReleaseRound = 0 } }),
    @('another split of the former pair', 'turns', "loaded fight's paired", { foreach ($n in 'loaded','later') { $b.$n.fight.Paired.PendingSplitRound = 2 } }),
    @('the ended pair forgotten by the load', 'turns', 'registers 0 pairs', { $b.loaded.owners = @(); $b.loaded.residue.owned = 0 }),
    @('it came back under another name', 'turns', 'another pair than the ended one', { $b.loaded.owners[0].id = $foe }),
    @('it was replaced after the first look', 'turns', 'another pair than the ended one', { $b.later.owners[0].id = $foe }),
    @('its generation was replaced after the first look', 'turns', 'another pair than the ended one', { $b.later.owners[0].generation = 2 }),
    @('no word of the registered pairs at the end', 'both', 'does not say which pairs', { $b.final.state.PSObject.Properties.Remove('owners') }),
    @('no word of the settings read again', 'both', 'read its settings again', { $b.PSObject.Properties.Remove('modeRefreshes') }),
    @('somebody prepared by the load itself', 'turns', 'native preparations', { Add-Event $b (New-Event 0 'prepared' 'bear' 12 2) }),
    @('somebody''s own round begun by the load itself', 'paused', 'out of its time', { Add-Event $b (New-Event 0 'prepared' 'bear' 12 0) }),
    @('the enemy''s action given back by the load', 'turns', 'what everybody owes', { $b.loaded.row.all.$foe[0] = 0.0; Set-Round $b $usual -Freed $foe }),
    @('the same, seen only as the round is played', 'turns', 'after the turn of rider in round 2: 99999999-2222-3333-4444-555555555555 owes 1 s', { foreach ($a in $b.loaded.row.all, $b.round.turns[0].all, $b.round.turns[0].ended) { $a.$foe[0] = 0.0 } }),
    @('a reaction spent before the save, back by the time of the load', 'paused', '', { Set-Spent @($s.before, $s.committed) $s 1 0.1; $b.loaded.fight.Actors[2].Native.ReactionsRemaining = 1 }),
    @('the rider''s reaction, the same', 'paused', '', { Set-Spent @($s.before, $s.committed) $s 1 0.1 'rider'; foreach ($x in $s.before, $s.committed) { $x.rider.reactions = 0 } }),
    @('it is lost by the load', 'paused', 'reactions, not', { $b.loaded.row.all.rider[5] = 0; $b.loaded.fight.Actors[0].Native.ReactionsRemaining = 0; $b.loaded.rider.reactions = 0 }),
    @('the round of the fight begun again by the load', 'turns', "loaded fight's clock", { foreach ($n in 'loaded','later') { $b.$n.fight.RoundStartTicks = 4320000000; $b.$n.fight.TimeToNextRound = 6.0 }; foreach ($x in (Get-Times $b)) { if ($x.round -eq 4300000000) { $x.round = 4320000000; $x.until += 2.0 } } }),
    @('the time of the fight begun again by the load', 'turns', "loaded fight's clock", { foreach ($n in 'loaded','later') { $b.$n.fight.StartTicks = 4320000000; $b.$n.fight.TimeSinceStart = 0.0 }; foreach ($x in (Get-Times $b)) { $x.start = 4320000000; $x.since -= 9.0 } }),
    @('somebody''s six seconds begun again by the load, in turns', 'turns', 'further into its six seconds', { $b.loaded.row.all.bear[7] = 0.0; Set-Later $b 0 'bear' 7 0.0 }),
    @('the enemy counted twice by the load', 'both', 'the group hostile counts 2 fighters for 1', { $b.ending[0].groups[1].counted = 2 }),
    @('the party counted twice by the load', 'both', 'the group party counts 4 fighters for 2', { $b.ending[0].groups[0].counted = 4 }),
    @('a group left in combat by its dead', 'turns', 'the group hostile counts 1 fighters for 0', { $b.ending[1].groups += (Copy-Json @{ id = 'hostile'; counted = 1; fighters = @() }) }),
    @('no count of the fighters', 'both', 'counts  fighters', { $b.ending[0].groups[1].PSObject.Properties.Remove('counted') }),
    @('one side only at the end', 'both', 'no two sides', { $b.ending[0].groups = @($b.ending[0].groups[0]) }),
    @('nobody looked at the end', 'both', 'was not looked at', { $b.PSObject.Properties.Remove('ending') }),
    @('a hurt rider', 'both', "rider's hp", { $b.loaded.rider.hp = 279 }),
    @('another fight', 'both', 'not the one with the saved hostile', { $b.encounter = $false }),
    @('a look the run does not take', 'both', "no 'first'", { $b | Add-Member first @{ x = 1 } }),
    @('a Dismount ordered', 'both', 'was ordered', { $b.dismountOrdered = $true }),
    @('the preference not returned', 'both', 'lent and given back', { $b.mode.autoEndRestored = $false }),
    @('loaded in the other mode', 'both', 'lent and given back', { $b.mode.turnBased = -not $b.mode.turnBased }),
    @('a registration kept at the end', 'both', 'still registers', { $b.final.state.owners = @((Copy-Json (New-Owner 'Detached'))); $b.final.state.residue.owned = 1 }),
    @('another producer''s hostile', 'both', 'the hostile and the Manual', { $s.saved.foeId = $pair }),
    @('another Manual', 'both', 'the hostile and the Manual', { $s.saved.manual.sha256 = 'd' * 64 }),
    @('loaded minutes later', 'both', 'loaded at game second', { $b.loaded.gameSeconds += 60 }),
    # Wrong in the same way in both processes: the comparison of the two sees nothing, the round itself does.
    @('both rounds give the Bear a further turn', 'turns', 'has the turns', { foreach ($r in $s, $b) { $r.round.turns = @($r.round.turns[0..1]) + @(Copy-Json @{ round = 2; unit = 'bear'; pair = $null; ready = @(4.0, 3.0, 0.0) }) + @($r.round.turns[2]) } }),
    @('both rounds skip the enemy', 'turns', 'has the turns', { foreach ($r in $s, $b) { $r.round.turns = @($r.round.turns[0], $r.round.turns[2]) } }),
    @('both rounds give the enemy two turns', 'turns', 'has the turns', { foreach ($r in $s, $b) { Set-Round $r @(@(2, $foe), @(2, $foe), @(3, 'rider')) } }),
    @('both give the enemy its turn a round later', 'turns', 'has the turns', { foreach ($r in $s, $b) { $r.round.turns[1].round = 3; foreach ($e in $r.events) { $e.round = 3 } } }),
    @('both give a turn to somebody outside the fight', 'turns', 'has the turns', { foreach ($r in $s, $b) { $r.round.turns = @($r.round.turns[0..1]) + @(Copy-Json @{ round = 3; unit = 'horse'; pair = $null }) + @($r.round.turns[2]) } }),
    @('both prepare the Bear once more without a turn', 'turns', 'native preparations', { foreach ($r in $s, $b) { $e = New-Event 0 'prepared' 'bear' 965 2; $e.current = $foe; Add-Event $r $e } }),
    @('both prepare the enemy twice', 'turns', 'native preparations', { foreach ($r in $s, $b) { Add-Event $r (New-Event 0 'prepared' $foe 961 2) } }),
    @('both prepare the turn that goes on', 'turns', 'native preparations', { foreach ($r in $s, $b) { Add-Event $r (New-Event 0 'prepared' 'rider' 945 2) } }),
    @('both prepare the enemy in the turn of another', 'turns', 'in the turn of rider', { foreach ($r in $s, $b) { $r.events[0].current = 'rider' } }),
    @('both first turns begin afresh', 'turns', 'his to play', { foreach ($r in $s, $b) { $r.round.turns[0].ready = @(0.0, 0.0, 0.0); $r.round.turns[0].all.rider[0] = 0.0 } }),
    @('both give the action back before the turn is ended', 'turns', 'as the turn of rider in round 2 is ended', { foreach ($r in $s, $b) { $r.round.turns[0].ended.rider[0] = 0.0 } }),
    @('both rounds a round too late', 'turns', 'does not go from', { foreach ($r in $s, $b) { $r.round.from = 3; foreach ($t in $r.round.turns) { $t.round++ } } }),
    @('the Bear before the rider in both', 'turns', '', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b) }),
    @('it begins in both before its wait is over', 'turns', 'bear begins its turn in round 3 after 4 s', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b); foreach ($r in $s, $b) { Set-Round $r $first @{ bear = -1 } } }),
    @('the rider begins in both before his wait is over', 'turns', 'rider begins its turn in round 3 after 4 s', { foreach ($r in $s, $b) { Set-Round $r $usual @{ rider = -1 } } }),
    @('the Bear''s part of the round ended only where nothing was loaded', 'turns', 'after the turn of rider in round 2: bear owes', { Set-Round $b $usual -Open }),
    @('it is left open in both', 'turns', 'after the turn of rider in round 2: bear owes', { foreach ($r in $s, $b) { Set-Round $r $usual -Open } }),
    @('it is left open in both, the Bear first', 'turns', 'after the turn of rider in round 2: bear owes', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b); foreach ($r in $s, $b) { Set-Round $r $first -Open } }),
    @('no part of the Bear''s, in both', 'turns', '', { Set-Partless @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight); foreach ($r in $s, $b) { Set-Round $r $usual -Open } }),
    @('the Bear''s part lost by the dismount, and in both', 'turns', "the saved fight has Paired.Partner as nothing", { Set-Partless @($s.committed.fight, $b.loaded.fight, $b.later.fight); foreach ($r in $s, $b) { Set-Round $r $usual -Open } }),
    @('the same, the Bear first: it would have its turn at the fourth second', 'turns', "the saved fight has Paired.Partner as nothing", { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b); Set-Partless @($s.committed.fight, $b.loaded.fight, $b.later.fight); foreach ($r in $s, $b) { Set-Round $r $first -Open } }),
    @('the Bear first, with its part paid for', 'turns', '', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b) }),
    @('two with one initiative, in both', 'turns', '', { Set-Tied @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) }),
    @('two with one initiative, exchanged by the dismount, and in both', 'turns', 'the saved fight has Roster.0.ActorId as 99999999', { Set-Tied @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s.committed.fight, $b.loaded.fight, $b.later.fight); foreach ($r in $s, $b) { Set-Round $r $alone } }),
    @('two of the party with one initiative, the Bear first once its growth is over', 'turns', '', { $s = New-Four 'save' $changed; $b = $l.bearBoarCold = New-Four 'load' $changed }),
    @('the old order kept in the next round of both', 'turns', 'The round after the load has the turns', { $s = New-Four 'save' $unchanged; $b = $l.bearBoarCold = New-Four 'load' $unchanged }),
    @('nothing to exchange them', 'turns', '', { $s = New-Four 'save' $unchanged 8; $b = $l.bearBoarCold = New-Four 'load' $unchanged 8 }),
    @('exchanged without a reason after the load', 'turns', 'The round after the load has the turns', { $s = New-Four 'save' $unchanged 8; $b = $l.bearBoarCold = New-Four 'load' $changed 8 }),
    @('exchanged by the load in the saved round already', 'turns', "loaded fight's list", { $s = New-Four 'save' $changed; $b = $l.bearBoarCold = New-Four 'load' $changed; foreach ($x in $b.loaded, $b.later) { $r = $x.fight.Roster; $x.fight.Roster = @($r[1], $r[0], $r[2], $r[3]) } }),
    @('exchanged, and the Horse has no turn after the load', 'turns', 'The round after the load has the turns', { $s = New-Four 'save' $changed; $b = $l.bearBoarCold = New-Four 'load' @($changed[0], $changed[1], $changed[3]) }),
    @('exchanged, and the Bear is prepared twice after the load', 'turns', 'native preparations', { $s = New-Four 'save' $changed; $b = $l.bearBoarCold = New-Four 'load' $changed; Add-Event $b @($b.events | Where-Object { $_.k -ceq 'prepared' -and $_.unit -ceq 'bear' })[0] }),
    @('another Dexterity after the load', 'turns', "loaded fight's ties", { $s = New-Four 'save' $changed; $b = $l.bearBoarCold = New-Four 'load' $changed; foreach ($x in $b.loaded, $b.later) { $x.ties.bear = @(1, 14, 300) } }),
    @('another random number after the load', 'turns', "loaded fight's actors", { $s = New-Four 'save' $changed; $b = $l.bearBoarCold = New-Four 'load' $changed 19 }),
    @('alike to the last number, and another hash after the load', 'turns', '', { $s = New-Four 'save' $changed 10; $b = $l.bearBoarCold = New-Four 'load' $unchanged 10; foreach ($x in $b.loaded, $b.later) { $x.ties.bear = @(1, 13, 100); $x.ties.$foe = @(1, 12, 150) } }),
    @('alike to the last number, and against that hash', 'turns', 'The round after the load has the turns', { $s = New-Four 'save' $changed 10; $b = $l.bearBoarCold = New-Four 'load' $unchanged 10 }),
    @('two with one initiative, exchanged by the load', 'turns', "loaded fight's list", { Set-Tied @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($b.loaded.fight, $b.later.fight); Set-Round $b $alone }),
    @('two with one initiative, exchanged as the load settled', 'turns', 'As the load settled the fight has Roster.0.ActorId', { Set-Tied @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($b.later.fight) }),
    @('the Bear''s part lost as the load settled', 'turns', 'As the load settled the fight has Paired.Partner', { Set-Partless @($b.later.fight) }),
    @('the Bear let go as the load settled', 'turns', 'As the load settled the fight has Paired.SplitReleaseRound as 0', { $b.later.fight.Paired.SplitReleaseRound = 0 }),
    @('a movement given back by the load', 'turns', 'The loaded fight has Allocations.bear.MoveObserved', { foreach ($n in 'loaded','later') { $b.$n.fight.Allocations[1].MoveObserved = 0.0 } }),
    @('the Bear''s part ended by the load', 'turns', 'The loaded fight has Paired.', { foreach ($n in 'loaded','later') { $b.$n.fight.Paired.Activation.Mount.Ended = $true } }),
    @('the Bear''s step given back by the load', 'turns', 'The loaded fight has Paired.', { foreach ($n in 'loaded','later') { $b.$n.fight.Paired.Partner.Movement.TimeMoved = 0.0 } }),
    @('the Bear''s part of the turn lost by the load', 'turns', "loaded fight's paired", { Set-Partless @($b.loaded.fight, $b.later.fight); Set-Round $b $usual -Open }),
    @('time let pass before the look, in both', 'turns', 'after 1.5 s, and was to wait 1', { foreach ($r in $s, $b) { Set-Round $r $usual @{ $foe = 0.5 } -Seen @{ $foe = 0.6 } } }),
    @('the rider''s blow forgotten by the load', 'paused', 'The loaded fight: what rider has done', { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].ExecutedAttacks = 0 } }),
    @('his hit forgotten by the load', 'paused', 'The loaded fight: what rider has done', { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].HitThisRound = $false } }),
    @('somebody no longer prepared by the load', 'paused', 'The loaded fight: what bear has done', { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[1].Prepared = $false } }),
    @('the rider''s blow forgotten soon after the load', 'paused', 'As the load settled: what rider has done', { $b.later.fight.Actors[0].ExecutedAttacks = 0; $b.later.fight.Actors[0].HitThisRound = $false }),
    @('a blow cleared by a round of its own before the first look', 'paused', '', { Set-Recovered $s $b }),
    @('a blow kept beyond that round', 'paused', 'what 99999999-2222-3333-4444-555555555555 has done', { Set-Recovered $s $b; foreach ($n in 'loaded','later') { $b.$n.fight.Actors[2].ExecutedAttacks = 1 } }),
    @('its action lost in both between its start and its input', 'turns', 'bear owes 6 s for a standard action', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b); foreach ($r in $s, $b) { $t = $r.round.turns[2]; $t.ready[0] = 6.0; $t.all.bear[0] = 6.0; $t.ended.bear[0] = 6.0 } }),
    @('its reaction lost there in both', 'turns', 'bear has 0 of 1 reactions', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b); foreach ($r in $s, $b) { $r.round.turns[2].all.bear[5] = 0; $r.round.turns[2].ended.bear[5] = 0 } }),
    @('both begin the round again on the clock', 'turns', 'the start of the round is', { foreach ($r in $s, $b) { $r.events[1].time.round = 4320000000; $r.events[1].time.until = 5.0 } }),
    @('both let the attack come before the last one is paid for', 'paused', 'is not quiet, rider has acted', { foreach ($r in $s, $b) { foreach ($i in 25..70) { $r.clock[$i].all.rider[0] = [Math]::Max(0.0, 5.5 - ($i - 25) / 10) }; Add-Event $r (New-Event 0 'act' 'rider' 975 0 $r.clock[25].ticks) } }),
    @('its next turn left out in both', 'turns', 'has the turns', { Set-BearFirst @($s.before.fight, $s.committed.fight, $b.loaded.fight, $b.later.fight) @($s, $b); foreach ($r in $s, $b) { Set-Round $r $usual } }),
    @('the Bear''s next turn only after the load', 'turns', 'has the turns', { $b.round.turns = @($b.round.turns[0..1]) + @(Copy-Json @{ round = 3; unit = 'bear'; pair = $null; ready = @(0.0, 0.0, 0.0) }) + @($b.round.turns[2]) }),
    @('both clocks give the action back', 'paused', 'for a standard action', { foreach ($r in $s, $b) { foreach ($i in 0..70) { $r.clock[$i].all.rider[0] = [Math]::Max(0.0, $r.clock[$i].all.rider[0] - 0.04 * $i) } } }))) {
    foreach ($turns in $(if ($c[1] -ceq 'both') { $false, $true } else { ,($c[1] -ceq 'turns') })) {
        Try-It "load, $(if ($turns) { 'in turns' } else { 'paused' }): $($c[0])" $c[2] { $request = New-Request $turns; $s = Copy-Json (New-Save $turns); $l = Copy-Json (New-Load $turns); $b = $l.bearBoarCold; . $c[3]; [void](Assert-KmcBearBoarColdEvidence $request $l -PassThru)
            Assert-KmcBearBoarCold $request $l (Copy-Json @{ plan = @{ steps = @(@{ do = 'save'; result = $s }) } }) } }
}
foreach ($c in @(
    @('as the launcher writes it', '', { }),
    @('no hostile named', 'does not name its hostile', { $q.cavalierCold.PSObject.Properties.Remove('chargeTargetId') }),
    @('a wait', 'at once', { $q.bearBoarCold.waitSeconds = 5 }),
    @('a restored pair expected', 'at once', { $q.bearBoarCold.expect = 'restored' }),
    @('a hostile named by another load', 'Only the load of a saved fight', { $q.runId = 'cav08-bearboar-cold-bear-savetimed-01'; $q.cavalierCold.producerRunId = 'cav08-plan-bearboar-bear-savetimed-01' }))) {
    Try-It "request: $($c[0])" $c[1] { $q = New-Request $false; . $c[2]; Assert-KmcBearBoarColdRequest $q }
}
# The made-up records have the very fields the recorder writes: a field that only the test has, or only the game, is a hole in it (as the owners of the last look were).
$code = Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics'; $closing = [IO.File]::ReadAllText((Join-Path $code 'RuntimeAutomationHost.ClosingSave.cs')); $kept = [IO.File]::ReadAllText((Join-Path $code 'RuntimeAutomationHost.BearBoarSave.cs'))
function Get-Fields([string]$Text, [string]$From, [string]$To, [string]$Of = '') { $a = $Text.IndexOf($From, [StringComparison]::Ordinal); if ($a -lt 0) { throw "No '$From'." }; $z = $Text.IndexOf($To, $a, [StringComparison]::Ordinal); if ($z -lt 0) { throw "No '$To'." }
    return ,@([regex]::Matches($Text.Substring($a, $z - $a), [regex]::Escape($Of) + '\["([A-Za-z]+)"\] = ') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) }
function Get-Names($Record) { return ,@($(if ($Record -is [Collections.IDictionary]) { $Record.Keys } else { $Record.PSObject.Properties | ForEach-Object { $_.Name } }) | Sort-Object -Unique) }
$row = Get-Fields $closing 'private JObject ClosingRow' 'private JArray ClosingOwners'; $unit = Get-Fields $kept 'private static JObject BearBoarUnit' "`n        }"
$pairFields = Get-Fields $kept 'private JObject BearBoarPair' 'private GameMountedRelationshipService bearBoarLastPair'; $stateFields = @($pairFields) + (Get-Fields $closing 'private JObject ClosingState' 'return state;' 'state') | Sort-Object -Unique
foreach ($turns in $false, $true) { $s = New-Save $turns; $b = (New-Load $turns).bearBoarCold; $only = @('granted','flatDistance')
    Try-It "fields of a look at the fight ($turns)" '' { foreach ($r in @($s.rows) + @($s.before.row, $b.loaded.row)) { Assert-KmcClosingSame (Get-Names $r) $row 'The fields' } }
    Try-It "fields of the pair and the fight ($turns)" '' { foreach ($r in $s.before, $s.committed, $b.loaded, $b.later) { Assert-KmcClosingSame (Get-Names $r) @($stateFields | Where-Object { $_ -cnotin $only }) 'The fields' } }
    Try-It "fields of the last look ($turns)" '' { $last = @($pairFields) + (Get-Fields $closing 'var end = BearBoarPair' 'bearBoarCold["final"]' 'end') | Sort-Object -Unique; Assert-KmcClosingSame (Get-Names $b.final.state) @($last | Where-Object { $_ -cnotin $only }) 'The fields' }
}
# The conversion itself. Under the game's defaults a bare one keeps nothing of a fight, and such a record is refused in every run; the recorder's keeps all of it and never asks them.
foreach ($turns in $false, $true) { $of = $(if ($turns) { 'in turns' } else { 'in real time' }); $fight = (New-State $true $turns).fight; $text = ConvertTo-Json -InputObject $fight -Depth 15
    Try-It "a bare conversion loses the fight $of" '' { if ([ClosingFightProbe]::Bare($text) -cne '{"$id":"1"}' -or [ClosingFightProbe]::Consulted -eq 0) { throw 'It was kept.' } }
    Try-It "the recorder keeps the fight $of" '' { $kept = ConvertFrom-Json ([ClosingFightProbe]::Record($text)); if ([ClosingFightProbe]::Consulted -ne 0) { throw 'It asked the defaults.' }; if ((ConvertTo-Json $kept -Depth 15 -Compress) -cne (ConvertTo-Json $fight -Depth 15 -Compress)) { throw 'It is another fight.' }
        Assert-KmcClosingSame (Get-Names $kept) @([ClosingFightProbe].Assembly.GetType('KingmakerMountedCombat.Integration.SavedCombatData').GetProperties() | ForEach-Object { $_.Name } | Sort-Object -Unique) 'The fields'
        if ($kept.Actors[0].Native.Standard -ne 4.0 -or $kept.Actors[0].ExecutedAttacks -ne 1 -or @($kept.Roster).Count -ne $(if ($turns) { 3 } else { 0 })) { throw 'Its debts, blows or order are lost.' }
        if ($turns -and ([string]$kept.Current.ActorId -cne 'rider' -or $null -eq $kept.Paired.Partner -or $kept.Paired.Activation.Mount.Granted -ne $true -or $kept.Allocations[1].MoveObserved -ne 3.0)) { throw 'Its turn, the part of the Bear or the movement is lost.' } }
    Try-It "a save with a lost fight, $of" 'Actors' { $s = Copy-Json (New-Save $turns); $s.before.fight = ConvertFrom-Json ([ClosingFightProbe]::Bare($text)); Assert-KmcClosingSaveStep $s $turns }
}
Try-It 'the recorder writes the fight by that conversion, and only between two actions' '' {
    if (-not $closing.Contains('state["fight"] = ClosingFightRecord.Of(persistence.ObserveCombat());') -or $closing.Contains('.FromObject(')) { throw 'Another conversion.' }
    if ([regex]::Matches($closing, 'persistence\.SaveEffectsReady\(\)').Count -ne 3 -or -not $closing.Contains('quiet >= 30 && persistence.SaveEffectsReady()')) { throw 'A look that does not wait.' } }
Try-It 'fields of an announcement' '' { Assert-KmcClosingSame (Get-Names (New-Event 1 'prepared' 'rider' 1 1)) (Get-Fields $closing 'var row = new JObject { ["n"]' 'if (kind == "turn")') 'The fields' }
Try-It 'fields of the start of a turn' '' { $e = @((New-Save $true).events | Where-Object { $_.k -ceq 'turn' })[0]; $all = (Get-Fields $closing 'var row = new JObject { ["n"]' 'if (kind == "turn")') + (Get-Fields $closing 'if (kind == "turn")' '}' 'row') | Sort-Object -Unique
    Assert-KmcClosingSame (Get-Names $e) $all 'The fields'; Assert-KmcClosingSame (Get-Names $e.time) (Get-Fields $closing 'private static JObject ClosingTime' '};') 'The fields' }
Try-It 'fields of a look at the clocks' '' { Assert-KmcClosingSame (Get-Names (New-Clock)[0]) (Get-Fields $closing 'clock.Add(new JObject' '});') 'The fields' }
$root = Join-Path $PSScriptRoot 'runtime/cavalier-plans'
foreach ($c in @(
    @('paused, as written', 'bearboar-bear-savepaused', '', { }),
    @('in turns, as written', 'bearboar-bear-saveturns', '', { }),
    @('the paused save in turns, where the game knows no pause', 'bearboar-bear-savepaused', 'spawn', { $p.steps[0].turnBased = $true }),
    @('the save in turns in real time', 'bearboar-bear-saveturns', 'spawn', { $p.steps = @($p.steps | Where-Object { $_.id -cnotin 'turn-surprise','end-surprise','turn' }); $p.steps[0].turnBased = $false }),
    @('a second hostile', 'bearboar-bear-saveturns', 'spawn', { $p.steps = @($p.steps[0..14]) + @(Copy-Json @{ id = 'more'; do = 'spawn'; target = 'kept'; as = 't-more'; actor = 'rider'; lane = 9 }) + @($p.steps[15..20]) }),
    @('on foot', 'bearboar-bear-saveturns', 'needs its own kind of fight and its mounted pair', { $p.steps = @($p.steps[0..19]) + @(Copy-Json @{ id = 'off'; do = 'dismount'; actor = 'rider' }) + @($p.steps[20]) }),
    @('on foot in the pause', 'bearboar-bear-savepaused', 'needs its own kind of fight and its mounted pair', { $last = $p.steps.Count - 1; $p.steps = @($p.steps[0..($last - 1)]) + @(Copy-Json @{ id = 'off'; do = 'dismount'; actor = 'rider' }) + @($p.steps[$last]) }),
    @('another save plan with a hostile', 'bearboar-bear-savetimed', 'no hostile in the whole plan', { $p.targets = Copy-Json @{ kept = @{ blueprint = 'e7aa96d15a45238438ae4cfb476f6bb9' } }; $p.steps = @($p.steps[0..9]) + @(Copy-Json @{ id = 'spawn'; do = 'spawn'; target = 'kept'; as = 't-kept'; actor = 'rider'; lane = 9 }) + @($p.steps[10]) }),
    @('an attack beside another plan''s kept hostile', 'peace-mark', 'breaks the peace', { $p.steps = @($p.steps[0..($p.steps.Count - 2)]) + @(Copy-Json @{ id = 'hit'; do = 'attack'; actor = 'rider'; target = 't-kept' }) + @($p.steps[-1]) }))) {
    Try-It "plan: $($c[0])" $c[2] { $p = ConvertFrom-Json (Read-KmcPlanText (Join-Path $root "$($c[1]).json")); . $c[3]; Assert-KmcCavalierPlanDocument $p }
}
Try-It 'plan: both listed under their hashes for their four runs' '' { foreach ($name in $script:KmcClosingPlans) { foreach ($i in 1..4) { if ([string](Get-KmcCavalierPlanSelection "cav08-plan-$name-0$i").name -cne $name) { throw 'another plan' } } } }
# The pair ends without an order: the process counted one Mount, and a Dismount order or a second Mount is refused. Another plan's save keeps its Dismount.
foreach ($c in @(@('one Mount and no Dismount', 'bearboar-bear-savepaused', 1, ''), @('one Mount and no Dismount', 'bearboar-bear-saveturns', 1, ''), @('a Dismount order besides', 'bearboar-bear-savepaused', 2, 'native control count'), @('a Dismount order besides', 'bearboar-bear-saveturns', 2, 'native control count'),
    @('nothing counted', 'bearboar-bear-saveturns', 0, 'native control count'), @('another save plan, with its Dismount', 'bearboar-bear-savetimed', 2, ''), @('another save plan, without', 'bearboar-bear-savetimed', 1, 'native control count'))) {
    Try-It "controls: $($c[0]) ($($c[1]))" $c[3] { $n = [int]$c[2]
        $game = Copy-Json @{ registeredRelationshipShellCount = $n; relationshipProcessBindingCount = $n; nativeCastRequestCount = $n; dispatchAcceptedCount = $n; dispatchRejectedCount = 0; cavalierIsolatedCold = @{ combatFixture = @{ plan = @{ steps = @(); finish = @{ controls = @{ shells = $n; bindings = $n; requests = $n; accepted = $n; rejected = 0 } } } } } }
        Assert-KmcPlanFinalControls $game ([pscustomobject]@{ cavalierPlan = [pscustomobject]@{ text = (Read-KmcPlanText (Join-Path $root "$($c[1]).json")) } }) }
}
"CLOSING SAVE READER PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
