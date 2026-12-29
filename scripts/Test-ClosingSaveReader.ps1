[CmdletBinding()]
param()
# The save of a fight in turns while the pair's size runs out, and its load (runtime/ClosingSaveChecks.ps1, plan bearboar-bear-savepaused), on made-up records: a sound
# one passes, and one with a single deliberate defect is refused for that defect. Offline; says nothing about the game.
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
$bear = 'a207eff7953731b44acf1a3fa4354c2d'; $profileId = 'medium-humanoid-bear-v1'; $pair = '11111111-2222-3333-4444-555555555555'; $foe = '99999999-2222-3333-4444-555555555555'; $sha = 'c' * 64
$over = 'This Bear is Medium now. The mount must be at least one size category larger than its rider. It can carry this Medium rider once it is Large or larger.'
function New-Unit([string]$Id, [string]$Blueprint, [string]$Size, $Actions, [int]$Hp) { return @{ id = $Id; name = $Id; customName = $null; blueprint = $Blueprint; size = $Size; originalSize = 'Medium'; level = 1; hp = $Hp; reactions = 1; conscious = $true; dead = $false; inGame = $true; actions = $Actions } }
function New-Row([string]$At, [int]$Frame, [string]$Bear, $Pair, [int]$Deferred, $Wait, [bool]$Scope) { return @{ at = $At; f = $Frame; ticks = 4320000000; paused = $true; pair = $Pair; sizes = @('Medium', $Bear); deferred = $Deferred; wait = $Wait; scope = $Scope; round = 2; turn = 'rider'; status = 'Acting'; rider = @(6.0, 0.0, 0.0); mount = @(6.0, 3.0, 0.0) } }
function New-Fight($Paired) {
    $actor = { param($Id, $S, $M, $Roll) @{ Native = @{ Id = $Id; Standard = $S; Move = $M; Swift = 0.0; Initiative = 0.0; Reaction = 0.0; ReactionsRemaining = 1 }; InCombat = $true; Prepared = $true; HitThisRound = $false; InitiativeRoll = $Roll; CachedInitiative = $Roll; ExecutedAttacks = 0 } }
    $move = @{ TimeMoved = 0.5; TimeForced = 0.0; TimeStepped = 0.0; MetresStepped = 0.0 }
    return @{ TurnBased = $true; Round = 2; NextActor = $null; HasSurpriseRound = $true; StartTicks = 1; TimeSinceStart = 9.0; Current = @{ ActorId = 'rider'; Status = 2; Movement = $move; ActingSurprise = $false }
        Roster = @(@('rider', 1), @($foe, 2), @('bear', 3) | ForEach-Object { @{ ActorId = $_[0]; Sequence = $_[1]; InitiativeProcessed = $true; Surprising = $false; Surprised = $false; ActingSurprise = $false; InitiativeOverride = $null } })
        Actors = @((& $actor 'rider' 6.0 0.0 14), (& $actor 'bear' 6.0 3.0 12), (& $actor $foe 0.0 0.0 5)); Paired = $Paired }
}
function New-State([bool]$Mounted, [bool]$Fighting = $true) {
    $size = $(if ($Mounted) { 'Large' } else { 'Medium' }); $paired = $(if ($Mounted) { @{ RiderId = 'rider'; MountId = 'bear'; SplitReleaseRound = 0; PendingSplitRound = 0; Activation = @{ x = 1 } } } else { @{ RiderId = 'rider'; MountId = 'bear'; SplitReleaseRound = 3; PendingSplitRound = 0; Activation = $null } })
    return @{ frame = 900; gameSeconds = 43200.5; paused = $true; inCombat = $Fighting; mode = 'Default'; rider = (New-Unit 'rider' ('a' * 32) 'Medium' @(6.0, 0.0, 0.0) 280); mount = (New-Unit 'bear' $bear $size @(6.0, 3.0, 0.0) 290); petOfRider = 'bear'; masterOfMount = 'rider'
        activePair = $Mounted; pairState = $(if ($Mounted) { 'Mounted' } else { $null }); mounted = $Mounted; pairId = $(if ($Mounted) { $pair } else { $null }); pairGeneration = $(if ($Mounted) { 1 } else { $null }); pairRider = $(if ($Mounted) { 'rider' } else { $null }); pairMount = $(if ($Mounted) { 'bear' } else { $null })
        profile = $(if ($Mounted) { $profileId } else { $null }); refusal = $(if (-not $Mounted) { $over } else { $null }); residue = @{ views = $true; poses = [int]$Mounted; carried = $Mounted; points = [int]$Mounted; owned = [int]$Mounted; held = $Mounted }
        row = (New-Row 'state' 900 $size $(if ($Mounted) { 'Mounted' } else { $null }) ([int](-not $Mounted)) $(if (-not $Mounted) { 'ReadyToSerialize' } else { $null }) $false); fight = (New-Fight $paired); deferred = [int](-not $Mounted) }
}
function New-Round { return @{ from = 2; turns = @(@{ round = 2; unit = 'rider'; pair = $null; ready = @(6.0, 0.0, 0.0) }, @{ round = 2; unit = $foe; pair = $null }, @{ round = 2; unit = 'bear'; pair = $null; ready = @(6.0, 3.0, 0.0) }, @{ round = 3; unit = 'rider'; pair = $null; ready = @(0.0, 0.0, 0.0) }) } }
function New-Save {
    $rows = @((New-Row 'asked' 905 'Large' 'Mounted' 0 $null $false), (New-Row 'effect' 905 'Large' 'Mounted' 0 $null $false), (New-Row 'ended' 905 'Medium' 'Mounted' 0 $null $false), (New-Row 'frame' 906 'Medium' $null 1 $null $false), (New-Row 'frame' 907 'Medium' $null 1 'ReadyToSerialize' $true), (New-Row 'after' 940 'Medium' $null 1 'ReadyToSerialize' $false))
    return @{ before = (New-State $true); committed = (New-State $false); rows = $rows; round = (New-Round); saved = @{ riderId = 'rider'; mountId = 'bear'; pairId = $pair; profile = $profileId; foeId = $foe; gameSeconds = 43200.5; manual = @{ sha256 = $sha } } }
}
function New-Load { return @{ bearBoarCold = @{ producer = 'cav08-plan-bearboar-bear-savepaused-01'; expect = 'on-foot'; waitSeconds = 0; riderId = 'rider'; mountId = 'bear'; profileId = $profileId; finished = $true; admitted = $true; riderFound = $true; mountFound = $true; dismountOrdered = $false; encounter = $true
    restoration = @{ semanticRestores = 3; presentationRestores = 0; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }; restorationAfter = @{ semanticRestores = 3; presentationRestores = 0; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }
    loaded = (New-State $false); later = (New-State $false); laterRow = @{ unit = 'rider'; mounted = $false }; round = (New-Round); final = @{ state = (New-State $false $false); row = @{ mounted = $false; mountControl = @{ enabled = $false } } }; mode = @{ turnBased = $true; modeRestored = $true; autoEndRestored = $true } } } }
$request = Copy-Json @{ scenario = 'bearboar-cold'; runId = 'cav08-bearboar-cold-bear-savepaused-01'; cavalierCold = @{ producerRunId = 'cav08-plan-bearboar-bear-savepaused-01'; mainId = 'main'; ownerId = 'owner'; petId = 'horse'; chargeTargetId = $foe; manual = @{ sha256 = $sha } }
    bearBoarCold = @{ riderId = 'rider'; mountId = 'bear'; profileId = $profileId; waitSeconds = 0; expect = 'on-foot'; transfer = 'none'; roof = $false } }

foreach ($c in @(
    @('a sound save', '', { }),
    @('the pause ends during the wait', 'is not paused', { $s.rows[3].paused = $false }),
    @('the clock runs during the wait', 'clock ran', { $s.rows[4].ticks += 160000 }),
    @('the rider is never dismounted', 'being written with the rider still mounted', { foreach ($i in 3..5) { $s.rows[$i].pair = 'Mounted' } }),
    @('written while still mounted', 'being written with the rider still mounted', { $s.rows[3].pair = 'Mounted'; $s.rows[3].scope = $true }),
    @('the effect ended after the save began', 'Not exercised', { $s.rows[2].scope = $true }),
    @('the effect did not end', 'Not exercised', { $s.rows[2].sizes = @('Medium', 'Large') }),
    @('no wait at all', 'waited 0 time(s)', { $s.committed.deferred = 0 }),
    @('a wait that ran out', "ended with 'TimedOut'", { $s.committed.row.wait = 'TimedOut' }),
    @('the turn passes on during the wait', 'the turn of', { $s.rows[4].turn = $foe }),
    @('the attack given back', 'what the rider owes', { $s.rows[4].rider = @(0.0, 0.0, 0.0) }),
    @('the dismount charged to the rider', 'what the rider owes', { $s.rows[3].rider = @(6.0, 3.0, 0.0) }),
    @('the attack given back in the saved fight only', "the fight's actors", { $s.committed.fight.Actors[0].Native.Standard = 0.0 }),
    @('somebody prepared once more', "the fight's actors", { $s.committed.fight.Actors[2].Prepared = $false }),
    @('another round in the saved fight', "the fight's round", { $s.committed.fight.Round = 3 }),
    @('the walk of the turn given back', "the fight's turn", { $s.committed.fight.Current.Movement.TimeMoved = 0.0 }),
    @('the rider hurt by the dismount', "the rider's hp", { $s.committed.rider.hp = 274 }),
    @('something left of the mounting', 'left something of the mounting', { $s.committed.residue.points = 1 }),
    @('a pair left behind', 'still holds a pair', { $s.committed.activePair = $true; $s.committed.pairState = 'Cleaning' }),
    @('asked before the attack', 'nothing a load could give back', { $s.before.row.rider = @(0.0, 0.0, 0.0) }),
    @('a second pair in the round', 'has a pair again', { $s.round.turns[2].pair = 'Mounted' }),
    @('a round that stops short', 'does not go from', { $s.round.turns = @($s.round.turns[0..2]) }),
    @('a hole in the frames', 'does not follow frame', { $s.rows[4].f = 911 }))) {
    Try-It "save: $($c[0])" $c[1] { $s = Copy-Json (New-Save); . $c[2]; Assert-KmcClosingSaveStep $s }
}
foreach ($c in @(
    @('a sound load', '', { }),
    @('a stale pair', 'still holds a pair', { $b.loaded.activePair = $true; $b.loaded.pairState = 'Mounted' }),
    @('a pose left on the rider', 'left something of the mounting', { $b.later.residue.poses = 1 }),
    @('the rider seated after the load', 'still seated', { $b.laterRow.mounted = $true }),
    @('a pair shown by the load', 'showed 1 pair(s)', { foreach ($n in 'restoration','restorationAfter') { $b.$n.presentationRestores = 1 } }),
    @('units given back twice', 'a second time', { $b.restorationAfter.semanticRestores = 6 }),
    @('the attack given back by the load', "loaded fight's actors", { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].Native.Standard = 0.0 } }),
    @('the move lost by the load', "loaded fight's actors", { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].Native.Move = 3.0 } }),
    @('the Bear prepared again after the load', "the fight's actors", { $b.later.fight.Actors[1].Native.Move = 0.0 }),
    @('the turn started afresh', "loaded fight's turn", { foreach ($n in 'loaded','later') { $b.$n.fight.Current.Movement.TimeMoved = 0.0 } }),
    @('the turn of somebody else', "not in the rider's turn", { foreach ($n in 'loaded','later') { $b.$n.fight.Current.ActorId = $foe } }),
    @('another order of turns', "loaded fight's order", { $b.loaded.fight.Roster[1].Sequence = 4 }),
    @('another split of the former pair', "loaded fight's paired", { $b.loaded.fight.Paired.SplitReleaseRound = 0 }),
    @('the Bear gets a further turn after the load', 'The loaded round', { $b.round.turns = @($b.round.turns[0..2]) + @(Copy-Json $b.round.turns[2]) + @($b.round.turns[3]) }),
    @('the Bear''s turn begins with fresh actions', 'The loaded round', { $b.round.turns[2].ready = @(0.0, 0.0, 0.0) }),
    @('a hurt rider', "rider's hp", { $b.loaded.rider.hp = 279 }),
    @('another fight', 'not the one with the saved hostile', { $b.encounter = $false }),
    @('a look the run does not take', "no 'first'", { $b | Add-Member first @{ x = 1 } }),
    @('a Dismount ordered', 'was ordered', { $b.dismountOrdered = $true }),
    @('the preference not returned', 'lent and given back', { $b.mode.autoEndRestored = $false }),
    @('another producer''s hostile', 'the hostile and the Manual', { $s.saved.foeId = $pair }),
    @('another Manual', 'the hostile and the Manual', { $s.saved.manual.sha256 = 'd' * 64 }),
    @('loaded minutes later', 'loaded at game second', { $b.loaded.gameSeconds += 60 }))) {
    Try-It "load: $($c[0])" $c[1] { $s = Copy-Json (New-Save); $l = Copy-Json (New-Load); $b = $l.bearBoarCold; . $c[2]; [void](Assert-KmcBearBoarColdEvidence $request $l -PassThru)
        Assert-KmcBearBoarCold $request $l (Copy-Json @{ plan = @{ steps = @(@{ do = 'save'; result = $s }) } }) }
}
foreach ($c in @(
    @('as the launcher writes it', '', { }),
    @('no hostile named', 'does not name its hostile', { $q.cavalierCold.PSObject.Properties.Remove('chargeTargetId') }),
    @('a wait', 'at once', { $q.bearBoarCold.waitSeconds = 5 }),
    @('a restored pair expected', 'at once', { $q.bearBoarCold.expect = 'restored' }),
    @('a hostile named by another load', 'Only the load of a saved fight', { $q.runId = 'cav08-bearboar-cold-bear-savetimed-01'; $q.cavalierCold.producerRunId = 'cav08-plan-bearboar-bear-savetimed-01' }))) {
    Try-It "request: $($c[0])" $c[1] { $q = Copy-Json $request; . $c[2]; Assert-KmcBearBoarColdRequest $q }
}
$root = Join-Path $PSScriptRoot 'runtime/cavalier-plans'
foreach ($c in @(
    @('as written', 'bearboar-bear-savepaused', '', { }),
    @('in real time', 'bearboar-bear-savepaused', 'spawn', { $p.steps[0].turnBased = $false }),
    @('a second hostile', 'bearboar-bear-savepaused', 'spawn', { $p.steps = @($p.steps[0..14]) + @(Copy-Json @{ id = 'more'; do = 'spawn'; target = 'kept'; as = 't-more'; actor = 'rider'; lane = 9 }) + @($p.steps[15..20]) }),
    @('on foot', 'bearboar-bear-savepaused', 'needs its fight in turns and its mounted pair', { $p.steps = @($p.steps[0..19]) + @(Copy-Json @{ id = 'off'; do = 'dismount'; actor = 'rider' }) + @($p.steps[20]) }),
    @('another save plan with a hostile', 'bearboar-bear-savetimed', 'no hostile in the whole plan', { $p.targets = Copy-Json @{ kept = @{ blueprint = 'e7aa96d15a45238438ae4cfb476f6bb9' } }; $p.steps = @($p.steps[0..9]) + @(Copy-Json @{ id = 'spawn'; do = 'spawn'; target = 'kept'; as = 't-kept'; actor = 'rider'; lane = 9 }) + @($p.steps[10]) }),
    @('an attack beside another plan''s kept hostile', 'peace-mark', 'breaks the peace', { $p.steps = @($p.steps[0..($p.steps.Count - 2)]) + @(Copy-Json @{ id = 'hit'; do = 'attack'; actor = 'rider'; target = 't-kept' }) + @($p.steps[-1]) }))) {
    Try-It "plan: $($c[0])" $c[2] { $p = ConvertFrom-Json (Read-KmcPlanText (Join-Path $root "$($c[1]).json")); . $c[3]; Assert-KmcCavalierPlanDocument $p }
}
Try-It 'plan: listed under its hash for its four runs' '' { foreach ($i in 1..4) { if ([string](Get-KmcCavalierPlanSelection "cav08-plan-bearboar-bear-savepaused-0$i").name -cne 'bearboar-bear-savepaused') { throw 'another plan' } } }
"CLOSING SAVE READER PASS=$($script:pass) FAIL=$($script:fail) (offline)"
if ($script:fail) { exit 1 }
