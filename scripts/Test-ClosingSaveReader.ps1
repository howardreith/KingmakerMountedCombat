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
$bear = 'a207eff7953731b44acf1a3fa4354c2d'; $profileId = 'medium-humanoid-bear-v1'; $pair = '11111111-2222-3333-4444-555555555555'; $foe = '99999999-2222-3333-4444-555555555555'; $sha = 'c' * 64
$over = 'This Bear is Medium now. The mount must be at least one size category larger than its rider. It can carry this Medium rider once it is Large or larger.'
function New-Unit([string]$Id, [string]$Blueprint, [string]$Size, $Actions, [int]$Hp) { return @{ id = $Id; name = $Id; customName = $null; blueprint = $Blueprint; size = $Size; originalSize = 'Medium'; level = 1; hp = $Hp; reactions = 1; conscious = $true; dead = $false; inGame = $true; actions = $Actions } }
$wait = 'PairOwnership: dismount after a size change is pending'
function New-Row([string]$At, [int]$Frame, [string]$Bear, $Pair, [int]$Deferred, $Why, [bool]$Turns, $Wait = $null, [bool]$Scope = $false) { return @{ at = $At; f = $Frame; ticks = 4320000000; paused = -not $Turns; pair = $Pair; sizes = @('Medium', $Bear); deferred = $Deferred; waitsFor = $Why; wait = $Wait; scope = $Scope
    round = $(if ($Turns) { 2 } else { 0 }); turn = $(if ($Turns) { 'rider' } else { $null }); status = $(if ($Turns) { 'Acting' } else { $null }); rider = @(4.0, 0.0, 0.0); mount = @(4.0, 3.0, 0.0) } }
function New-Fight($Paired, [bool]$Turns) {
    $actor = { param($Id, $S, $M, $Roll) @{ Native = @{ Id = $Id; Standard = $S; Move = $M; Swift = 0.0; Initiative = 0.0; Reaction = 0.0; ReactionsRemaining = 1 }; InCombat = $true; Prepared = $true; HitThisRound = $false; InitiativeRoll = $Roll; CachedInitiative = $Roll; ExecutedAttacks = 0 } }
    $move = @{ TimeMoved = 0.5; TimeForced = 0.0; TimeStepped = 0.0; MetresStepped = 0.0 }
    return @{ TurnBased = $Turns; Round = 2; NextActor = $null; HasSurpriseRound = $true; StartTicks = 1; TimeSinceStart = 9.0; Current = $(if ($Turns) { @{ ActorId = 'rider'; Status = 2; Movement = $move; ActingSurprise = $false } } else { $null })
        Roster = @(@('rider', 1), @($foe, 2), @('bear', 3) | ForEach-Object { @{ ActorId = $_[0]; Sequence = $_[1]; InitiativeProcessed = $true; Surprising = $false; Surprised = $false; ActingSurprise = $false; InitiativeOverride = $null } })
        Actors = @((& $actor 'rider' 4.0 0.0 14), (& $actor 'bear' 4.0 3.0 12), (& $actor $foe 1.0 0.0 5)); Paired = $Paired }
}
function New-Owner([string]$State) { return @{ id = $pair; generation = 1; state = $State; rider = 'rider'; mount = 'bear' } }
# On foot in turns the ended pair stays registered to the end of its round; in real time, and at peace, nothing does.
function New-State([bool]$Mounted, [bool]$Turns, [bool]$Fighting = $true, [bool]$Fresh = $false) {
    $size = $(if ($Mounted) { 'Large' } else { 'Medium' }); $split = -not $Mounted -and $Turns -and $Fighting
    $paired = $(if ($Turns) { @{ RiderId = 'rider'; MountId = 'bear'; SplitReleaseRound = $(if ($Mounted) { -1 } else { 2 }); PendingSplitRound = 0; Activation = @{ Split = -not $Mounted } } } else { $null })
    $owners = @(if ($Mounted) { New-Owner 'Active' } elseif ($split) { New-Owner 'Detached' })
    return @{ frame = 900; gameSeconds = 43200.5; paused = $Fighting -and -not $Turns; inCombat = $Fighting; mode = $(if ($Turns) { 'Default' } else { 'Pause' }); rider = (New-Unit 'rider' ('a' * 32) 'Medium' @(4.0, 0.0, 0.0) 280); mount = (New-Unit 'bear' $bear $size @(4.0, 3.0, 0.0) 290); petOfRider = 'bear'; masterOfMount = 'rider'
        activePair = $Mounted; pairState = $(if ($Mounted) { 'Mounted' } else { $null }); mounted = $Mounted; pairId = $(if ($Mounted) { $pair } else { $null }); pairGeneration = $(if ($Mounted) { 1 } else { $null }); pairRider = $(if ($Mounted) { 'rider' } else { $null }); pairMount = $(if ($Mounted) { 'bear' } else { $null })
        profile = $(if ($Mounted) { $profileId } else { $null }); refusal = $(if (-not $Mounted) { $over } else { $null }); residue = @{ views = $true; poses = [int]$Mounted; carried = $Mounted; points = [int]$Mounted; owned = $owners.Count; held = $(if ($Fresh) { $null } else { $Mounted }) }; owners = $owners
        row = (New-Row 'state' 900 $size $(if ($Mounted) { 'Mounted' } else { $null }) ([int](-not $Mounted)) $null $Turns $(if (-not $Mounted) { 'ReadyToSerialize' } else { $null })); fight = (New-Fight $paired $Turns); deferred = [int](-not $Mounted) }
}
# The rider, the enemy, and in the next round first the rider: his Bear, slower than he, has no turn of its own before his.
function New-Round { return @{ from = 2; owners = @(); turns = @(@{ round = 2; unit = 'rider'; pair = $null; ready = @(4.0, 0.0, 0.0) }, @{ round = 2; unit = $foe; pair = $null }, @{ round = 3; unit = 'rider'; pair = $null; ready = @(0.0, 0.0, 0.0) }) } }
function New-Clock([long]$Past = 0) { return @(0..69 | ForEach-Object { $s = $_ / 10 + $Past / 1e7; @{ at = 'clock'; f = 950 + $_; ticks = 4320000000 + $Past + $_ * 1000000; pair = $null; rider = @([Math]::Max(0.0, 4.0 - $s), 0.0, 0.0); mount = @([Math]::Max(0.0, 4.0 - $s), [Math]::Max(0.0, 3.0 - $s), 0.0) } }) }
function New-Save([bool]$Turns) {
    $rows = @((New-Row 'rest' 905 'Large' 'Mounted' 0 $null $Turns), (New-Row 'ended' 905 'Medium' 'Mounted' 0 $null $Turns), (New-Row 'asked' 905 'Medium' 'Mounted' 1 $wait $Turns), (New-Row 'frame' 906 'Medium' $null 1 $wait $Turns), (New-Row 'frame' 907 'Medium' $null 1 $null $Turns 'ReadyToSerialize' $true), (New-Row 'after' 940 'Medium' $null 1 $null $Turns 'ReadyToSerialize'))
    $save = @{ turns = $Turns; before = (New-State $true $Turns); committed = (New-State $false $Turns); rows = $rows; dismounts = @(@{ f = 906; paused = -not $Turns; trigger = 'CompanionInvalidated'; rider = 'rider'; mount = 'bear'; deferred = 1; scope = $false }); saved = @{ riderId = 'rider'; mountId = 'bear'; pairId = $pair; profile = $profileId; foeId = $foe; gameSeconds = 43200.5; manual = @{ sha256 = $sha } } }
    if ($Turns) { $save.round = New-Round } else { $save.clock = New-Clock }
    return $save
}
# In real time the load is looked at a fifth of a second of game time after the save.
function New-Load([bool]$Turns) {
    $states = @(foreach ($i in 0, 1) { New-State $false $Turns $true $true })
    if (-not $Turns) { foreach ($i in 0, 1) { $s = $states[$i]; $s.paused = $false; $s.mode = 'Default'; $gone = 0.2 + 0.6 * $i; $s.row.ticks += [long]($gone * 1e7); $s.row.rider = @((4.0 - $gone), 0.0, 0.0); $s.row.mount = @((4.0 - $gone), (3.0 - $gone), 0.0)
        $s.fight.Actors[0].Native.Standard = 4.0 - $gone; $s.fight.Actors[1].Native.Standard = 4.0 - $gone; $s.fight.Actors[1].Native.Move = 3.0 - $gone; $s.fight.Actors[2].Native.Standard = 1.0 - $gone } }
    $b = @{ producer = "cav08-plan-bearboar-bear-save$(if ($Turns) { 'turns' } else { 'paused' })-01"; expect = 'on-foot'; waitSeconds = 0; riderId = 'rider'; mountId = 'bear'; profileId = $profileId; finished = $true; admitted = $true; riderFound = $true; mountFound = $true; dismountOrdered = $false; encounter = $true
        restoration = @{ semanticRestores = 3; presentationRestores = 0; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }; restorationAfter = @{ semanticRestores = 3; presentationRestores = 0; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }
        loaded = $states[0]; later = $states[1]; laterRow = @{ unit = 'rider'; mounted = $false }; final = @{ state = (New-State $false $Turns $false $true); row = @{ mounted = $false; mountControl = @{ enabled = $false } } }; mode = @{ turnBased = $Turns; modeRestored = $true; autoEndRestored = $true } }
    if ($Turns) { $b.round = New-Round } else { $b.clock = New-Clock 9000000 }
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
    @('the attack given back in the saved fight only', 'paused', 'what everybody owes', { $s.committed.fight.Actors[0].Native.Standard = 0.0 }),
    @('somebody prepared once more', 'turns', "the fight's actors", { $s.committed.fight.Actors[2].Prepared = $false }),
    @('another round in the saved fight', 'turns', "the fight's round", { $s.committed.fight.Round = 3 }),
    @('the walk of the turn given back', 'turns', "the fight's turn", { $s.committed.fight.Current.Movement.TimeMoved = 0.0 }),
    @('the rider hurt by the dismount', 'both', "the rider's hp", { $s.committed.rider.hp = 274 }),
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
    @('a round that stops short', 'turns', 'does not go from', { $s.round.turns = @($s.round.turns[0..1]) }),
    @('a round shifted by one', 'turns', 'does not go from', { $s.round.from = 3; foreach ($t in $s.round.turns) { $t.round++ } }),
    @('the Bear''s own turn in the next round, before the rider', 'turns', '', { $s.round.turns = @($s.round.turns[0..1]) + @(Copy-Json @{ round = 3; unit = 'bear'; pair = $null; ready = @(0.0, 0.0, 0.0) }) + @($s.round.turns[2]) }),
    @('the ended pair kept past its round', 'turns', 'still registers 1 pair(s)', { $s.round.owners = @($s.committed.owners[0]) }),
    @('an action given back in the fight afterwards', 'paused', 'it was given back', { foreach ($i in 10..69) { $s.clock[$i].rider = @(0.0, 0.0, 0.0) } }),
    @('a new attack afterwards', 'paused', '', { foreach ($i in 45..69) { $s.clock[$i].rider = @((6.0 - ($i - 45) / 10), 0.0, 0.0) } }),
    @('a pair again afterwards', 'paused', 'has a pair again', { $s.clock[30].pair = 'Mounted' }),
    @('the fight afterwards cut short', 'paused', 'ends too early', { $s.clock = @($s.clock[0..30]) }),
    @('a hole in the frames', 'both', 'does not follow frame', { $s.rows[4].f = 911 }))) {
    foreach ($turns in $(if ($c[1] -ceq 'both') { $false, $true } else { ,($c[1] -ceq 'turns') })) { Try-It "save, $(if ($turns) { 'in turns' } else { 'paused' }): $($c[0])" $c[2] { $s = Copy-Json (New-Save $turns); . $c[3]; Assert-KmcClosingSaveStep $s $turns } }
}
foreach ($c in @(
    @('a sound load', 'both', '', { }),
    @('a stale pair', 'both', 'still holds a pair', { $b.loaded.activePair = $true; $b.loaded.pairState = 'Mounted' }),
    @('a pose left on the rider', 'both', 'left something of the mounting', { $b.later.residue.poses = 1 }),
    @('the rider seated after the load', 'both', 'still seated', { $b.laterRow.mounted = $true }),
    @('a pair shown by the load', 'both', 'showed 1 pair(s)', { foreach ($n in 'restoration','restorationAfter') { $b.$n.presentationRestores = 1 } }),
    @('units given back twice', 'both', 'a second time', { $b.restorationAfter.semanticRestores = 6 }),
    @('the attack given back by the load', 'turns', "loaded fight's actors", { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].Native.Standard = 0.0 }; $b.round.turns[0].ready = @(0.0, 0.0, 0.0) }),
    @('the attack given back by the load', 'paused', 'rider owes 0', { $b.loaded.fight.Actors[0].Native.Standard = 0.0 }),
    @('the attack given back soon after the load', 'paused', 'it was given back', { $b.later.row.rider = @(0.0, 0.0, 0.0) }),
    @('the move lost by the load', 'turns', "loaded fight's actors", { foreach ($n in 'loaded','later') { $b.$n.fight.Actors[0].Native.Move = 3.0 }; $b.round.turns[0].ready = @(4.0, 3.0, 0.0) }),
    @('the move lost by the load', 'paused', 'rider owes 3', { $b.loaded.fight.Actors[0].Native.Move = 3.0 }),
    @('the Bear prepared again after the load', 'turns', "the fight's actors", { $b.later.fight.Actors[1].Native.Move = 0.0 }),
    @('the turn started afresh', 'turns', "loaded fight's turn", { foreach ($n in 'loaded','later') { $b.$n.fight.Current.Movement.TimeMoved = 0.0 } }),
    @('the turn of somebody else', 'turns', "not in the rider's turn", { foreach ($n in 'loaded','later') { $b.$n.fight.Current.ActorId = $foe } }),
    @('another order of turns', 'turns', "loaded fight's order", { $b.loaded.fight.Roster[1].Sequence = 4 }),
    @('another initiative', 'paused', 'another initiative', { $b.loaded.fight.Actors[1].InitiativeRoll = 13 }),
    @('the enemy left out', 'paused', 'Others fight', { $b.loaded.fight.Actors[2].InCombat = $false }),
    @('the Bear let go by the load', 'turns', 'hold the Bear back', { $b.later.fight.Paired.SplitReleaseRound = 0 }),
    @('another split of the former pair', 'turns', "loaded fight's paired", { $b.loaded.fight.Paired.PendingSplitRound = 2 }),
    @('the ended pair forgotten by the load', 'turns', 'registers 0 pairs', { $b.loaded.owners = @(); $b.loaded.residue.owned = 0 }),
    @('it came back under another name', 'turns', 'another pair than the ended one', { $b.loaded.owners[0].id = $foe }),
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
    @('both rounds give the Bear a further turn', 'turns', 'turn of its own in the round of the split', { foreach ($r in $s, $b) { $r.round.turns = @($r.round.turns[0..1]) + @(Copy-Json @{ round = 2; unit = 'bear'; pair = $null; ready = @(4.0, 3.0, 0.0) }) + @($r.round.turns[2]) } }),
    @('both rounds skip the enemy', 'turns', '0 turn(s)', { foreach ($r in $s, $b) { $r.round.turns = @($r.round.turns[0], $r.round.turns[2]) } }),
    @('both rounds give the enemy two turns', 'turns', '2 turn(s)', { foreach ($r in $s, $b) { $r.round.turns = @($r.round.turns[0..1]) + @(Copy-Json $r.round.turns[1]) + @($r.round.turns[2]) } }),
    @('both first turns begin afresh', 'turns', 'as his turn goes on', { foreach ($r in $s, $b) { $r.round.turns[0].ready = @(0.0, 0.0, 0.0) } }),
    @('both rounds a round too late', 'turns', 'does not go from', { foreach ($r in $s, $b) { $r.round.from = 3; foreach ($t in $r.round.turns) { $t.round++ } } }),
    @('the Bear''s next turn only after the load', 'turns', 'The loaded round', { $b.round.turns = @($b.round.turns[0..1]) + @(Copy-Json @{ round = 3; unit = 'bear'; pair = $null; ready = @(0.0, 0.0, 0.0) }) + @($b.round.turns[2]) }))) {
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
