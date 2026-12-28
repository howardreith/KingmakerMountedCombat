# A dwarf on the Horse saved in one process and loaded in another (runtime/BearBoarCold.ps1, plan dwarf-horse-save): the names that keep this route
# apart from the stock companions', the custody of its one Manual on disk, and the reader of the loading run, on made-up evidence. Offline; needs no game.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$script:passed = 0
function Good([string]$What, [scriptblock]$Body) { try { $null = & $Body } catch { throw "FAIL ${What}: $($_.Exception.Message)" }; $script:passed++; Write-Output "PASS $What" }
function Refused([string]$What, [string]$Reason, [scriptblock]$Body) {
    $said = $null; try { $null = & $Body } catch { $said = $_.Exception.Message }
    if ($null -eq $said -or $said -cnotlike "*$Reason*") { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS refused: $What"
}
function Copy-Json($Value) { return (ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $Value -Depth 40 -Compress)) }

# ---- names
Good 'the route and its own Manual' {
    foreach ($n in 1..4) { foreach ($letter in '','b','c','d') {
        if ((Get-KmcBearBoarProducer "cav08-dwarfhorse-cold-0$n$letter") -cne "cav08-plan-dwarf-horse-save-0$n") { throw "load $n$letter" }
        if ((Get-KmcPlanSaveLeaf "cav08-dwarfhorse-cold-0$n$letter") -cne 'Manual_2_KMC_DWARFHORSE.zks') { throw "leaf $n$letter" } }
        if (-not (Test-KmcBearBoarWriter "cav08-plan-dwarf-horse-save-0$n") -or (Get-KmcPlanSaveName "cav08-plan-dwarf-horse-save-0$n") -cne 'KMC_DWARFHORSE') { throw "writer $n" } }
    if ((Get-KmcPlanSaveLeaf 'cav08-plan-bearboar-dog-save-04') -cne 'Manual_2_KMC_BEARBOAR.zks' -or (Get-KmcPlanSaveLeaf 'cav08-bearboar-cold-bear-save-04b') -cne 'Manual_2_KMC_BEARBOAR.zks') { throw 'the stock companions lost their Manual' }
    if (-not (Test-KmcOrdinaryProfile 'cav08-dwarfhorse-cold-04b' 'bearboar-cold' $true $false)) { throw 'profile' }
}
Good 'no other name takes it' {
    foreach ($id in 'cav07-plan-dwarf-horse-save-01','cav08-plan-dwarf-horse-save-05','cav08-plan-dwarf-horse-savetimed-01','cav08-plan-dwarf-mammoth-save-01','cav08-plan-bearboar-horse-save-01','cav08-plan-dwarf-horse-01','CAV08-plan-dwarf-horse-save-01') { if (Test-KmcBearBoarWriter $id) { throw "writer $id" } }
    foreach ($id in 'cav07-dwarfhorse-cold-01','cav08-dwarfhorse-cold-05','cav08-dwarfhorse-cold-04e','cav08-dwarfhorse-cold-04bb','cav08-bearboar-cold-horse-save-01','cav08-dwarfmammoth-cold-01') { if (Get-KmcBearBoarProducer $id) { throw "load $id" } }
}
Refused 'the machine''s own mods' 'minimal Horse profile' { Test-KmcOrdinaryProfile 'cav08-dwarfhorse-cold-04' 'bearboar-cold' $false $false }
Good 'the game side keeps the same names' {
    $protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeProtocol.cs'))
    foreach ($same in '^cav08-(plan-dwarf-horse-save-0[1-4]|dwarfhorse-cold-0[1-4][b-d]?)$','DwarfHorseName = "KMC_DWARFHORSE"','DwarfHorseLeaf = "Manual_2_KMC_DWARFHORSE.zks"') { if (-not $protocol.Contains($same)) { throw $same } }
}

# ---- one made-up pair
$rider = '11111111-1111-4111-8111-111111111111'; $horse = '22222222-2222-4222-8222-222222222222'; $pair = '33333333-3333-4333-8333-333333333333'; $pair2 = '44444444-4444-4444-8444-444444444444'
$unit = '4016c7db400ab721ff125aef9e65e202'; $profileId = 'medium-humanoid-horse-v1'; $sha = 'a' * 64
function V($x, $y, $z) { return @{ x = [double]$x; y = [double]$y; z = [double]$z } }
function New-Unit([string]$Id, [string]$Name, [string]$Blueprint, [string]$Size) { return @{ id = $Id; name = $Name; actions = @(0.0, 0.0, 0.0); reactionWait = 0.0; reactions = 1; blueprint = $Blueprint; size = $Size; originalSize = $Size; level = 1; hp = 12; conscious = $true; dead = $false; inGame = $true } }
function New-State([string]$Pair) {
    $on = -not [string]::IsNullOrEmpty($Pair)
    $left = @{ views = $true; poses = [int]$on; carried = $on; points = $(if ($on) { 2 } else { 0 }); owned = [int]$on; held = $on }
    $horseAt = V 10 5 20; $riderAt = $(if ($on) { V 10 6.425 20.468 } else { V 11.8 5 20 })
    $man = New-Unit $rider 'A dwarf' ('b' * 32) 'Medium'; $man.position = $riderAt; $beast = New-Unit $horse 'A horse' $unit 'Large'; $beast.position = $horseAt
    return @{ frame = 0; residue = $left; pairGeneration = $(if ($on) { 1 }); paused = $false; inCombat = $false; mode = 'Default'; gameSeconds = 100.0; rider = $man; mount = $beast; petOfRider = $horse; masterOfMount = $rider
        activePair = $on; pairState = $(if ($on) { 'Mounted' }); mounted = $on; pairId = $(if ($on) { $Pair } else { $null }); pairRider = $(if ($on) { $rider }); pairMount = $(if ($on) { $horse }); profile = $profileId; refusal = $null; flatDistance = $(if ($on) { 0.468 } else { 1.8 }) }
}
function New-Seat([bool]$Mounted) {
    $row = @{ unit = 'rider'; riderSize = 'Medium'; riderOriginalSize = 'Medium'; mounted = $Mounted; rig = @{ race = 'DwarfRace'; thigh = 0.25; shin = 0.25; worldScale = (V 1 1 1) }
        companion = @{ id = $horse; blueprint = $unit; species = 'Horse'; size = 'Large'; originalSize = 'Large'; level = 1; pairProfile = $profileId } }
    if (-not $Mounted) { $row.mountControl = @{ visible = $true; enabled = $true }; return $row }
    $row.poseHealthy = $true; $row.poseFailure = $null; $row.poseProfile = $profileId; $row.footClamps = 2; $row.presentation = 'x;seatCalibration=settled;y'; $row.riderEntityDistance = 0.468; $row.riderEntityFromMount = (V 0 1.425 0.468)
    $none = @{ deepest = 0.0; over5cm = 0 }
    $row.seat = @{ hips = (V 0 1.90 0.25); leftKnee = (V -0.36 1.80 0.31); rightKnee = (V 0.36 1.80 0.30); leftFoot = (V -0.47 1.58 0.26); rightFoot = (V 0.47 1.58 0.25); riderRoot = (V 0 1.425 0.468); riderWorldScale = (V 1 1 1); mountWorldScale = (V 1 1 1)
        surfacePoints = 3000; hipsAboveSurface = 0.13; declaredSeatTop = (V 0 1.765 0.25); declaredTopMinusSurface = -0.01; hipsInside = 0.0; thighInside = 0.0; kneeInside = 0.0; shinInside = 0.0; footInside = 0.0; leftKneeBendDegrees = 137.0; rightKneeBendDegrees = 137.0
        riderMesh = @{ vertices = 3600; mountTriangles = 5000; skinCheck = @{ spineBoneDepth = 0.28; underBellyDepth = 0.0 }; bakeCheck = @{ nearestToHead = 0.05; nearestToKnee = 0.03; nearestToFoot = 0.08 }
            bodyCheck = @{ skinned = $true; points = 2800; merged = 2800; farthestFromBaked = 0.0 }; byNearest = 0; pointsBelowKnee = @(310, 308); shin = $none; boot = $none } }
    return $row
}
function New-Look([string]$Pair, [string]$Name) { $start = @{ first = 200; later = 400; again = 1200 }[$Name]; $n = 0
    $shots = @(foreach ($view in 'side','other','front','rear','close-side','close-other','close-front','play') { $n++; @{ error = $null; file = "movement-visuals/sprint5-bareback-cold-$Name-rig-rider-$view.png"; sha256 = ('{0:x64}' -f ($start + $n)); frame = $start + $n } }); $row = New-Seat $true; $row.pair = @{ id = $Pair; generation = 1 }; $before = New-State $Pair; $before.frame = $start; $after = New-State $Pair; $after.frame = $start + 20
    return @{ state = $before; seat = @($row); shots = $shots; stateAfterRenders = $after } }
# The first watch from the frame after the restoration to the first order, the second from there to the end.
function New-Watch([int]$From) { return @{ from = $From; until = $From + 899; gap = 1; unrestored = 99; missed = 0; semanticRestores = 2; rider = @{ id = $rider; most = @(0.0, 0.0, 0.0, 0.0); reactions = 1; looks = 900 }; mount = @{ id = $horse; most = @(0.0, 0.0, 0.0, 0.0); reactions = 1; looks = 900 } } }
$settled = @{ semanticRestores = 2; presentationRestores = 1; nativeLoadFailures = 0; nativeLoadFailure = $null; loadInFlight = $false }
$request = Copy-Json @{ scenario = 'bearboar-cold'; runId = 'cav08-dwarfhorse-cold-04b'; cavalierCold = @{ producerRunId = 'cav08-plan-dwarf-horse-save-04'; mainId = 'm'; ownerId = 'o'; petId = 'p'; manual = @{ sha256 = $sha; area = ('c' * 32) } }
    bearBoarCold = @{ riderId = $rider; mountId = $horse; profileId = $profileId; waitSeconds = 0; expect = 'restored'; transfer = 'carry'; roof = $false } }
$again = New-Look $pair2 'again'; $again.mount = @{ pair = @{ id = $pair2; generation = 1; rider = $rider; mount = $horse } }; $again.dismount = @{ dismounted = $true }; $again.final = @{ state = (New-State ''); row = (New-Seat $false) }
$cold = Copy-Json @{ bearBoarCold = @{ producer = 'cav08-plan-dwarf-horse-save-04'; expect = 'restored'; waitSeconds = 0; riderId = $rider; mountId = $horse; profileId = $profileId; finished = $true; admitted = $true; restorationLater = $settled; spent = (New-Watch 100); ordered = (New-Watch 999); riderFound = $true; mountFound = $true; loadedGameSeconds = 100.0
        restoration = $settled; restorationAfter = $settled; waitedGameSeconds = 0.1; first = (New-Look $pair 'first'); later = (New-Look $pair 'later'); transferMode = 'carry'; dismountOrdered = $true; dismount = @{ dismounted = $true }
        transfer = @{ area = 'fd1b6fa9f788ca24e86bd922a10da080'; from = ('c' * 32); autoSave = 'None'; sameUnits = $true; suspensions = 1; resumes = 1; retainedRestores = 0; retiredPairs = 0; failedPairs = 0; loads = 1; writes = 0; forced = $null }
        final = @{ state = (New-State ''); row = (New-Seat $false) }; again = $again; controls = @{ shells = 3; bindings = 3; requests = 3; accepted = 3; rejected = 0; refused = 0 } } }
$saved = @{ riderId = $rider; mountId = $horse; profile = $profileId; pairId = $pair; gameSeconds = 100.0; riderSize = 'Medium'; mountSize = 'Large'; mounted = $true; manual = @{ sha256 = $sha } }
$fixture = Copy-Json @{ plan = @{ steps = @(@{ id = 'rest'; do = 'observe'; result = @{ seat = @(New-Seat $true) } }, @{ id = 'save'; do = 'save'; result = @{ saved = $saved; atSave = (New-State $pair) } }) } }
$cold.bearBoarCold.final.state.frame = 1100; $cold.bearBoarCold.again.final.state.frame = 1300
# The whole verdict of the loading run, on copies with one thing changed.
function Read-Load([scriptblock]$Change = { }) {
    $q = Copy-Json $request; $c = Copy-Json $cold; $f = Copy-Json $fixture; $b = $c.bearBoarCold; & $Change
    Assert-KmcBearBoarColdRequest $q; [void](Assert-KmcBearBoarColdEvidence $q $c -PassThru); Assert-KmcBearBoarCold $q $c $f 6>$null
    $game = [pscustomobject]@{ cavalierIsolatedCold = $c; registeredRelationshipShellCount = 3; relationshipProcessBindingCount = 3; nativeCastRequestCount = 3; dispatchAcceptedCount = 3; dispatchRejectedCount = 0 }
    Assert-KmcBearBoarColdFinalControls $game
}
Good 'a dwarf carried to another area, off and on again' { Read-Load }
Refused 'the save of another run' 'Wrong Bear and Boar producer' { Read-Load { $q.cavalierCold.producerRunId = 'cav08-plan-dwarf-horse-save-03' } }
Refused 'the save of a stock companion' 'Wrong Bear and Boar producer' { Read-Load { $q.cavalierCold.producerRunId = 'cav08-plan-bearboar-bear-save-04' } }
Refused 'another Manual than the one saved' 'was not told the pair and Manual' { Read-Load { $q.cavalierCold.manual.sha256 = 'd' * 64 } }
Refused 'another animal under the same id' 'loaded mount''s blueprint' { Read-Load { $b.first.state.mount.blueprint = 'a207eff7953731b44acf1a3fa4354c2d' } }
Refused 'another animal saved' 'not the animal this run is named for' { Read-Load { foreach ($s in $f.plan.steps[1].result.atSave, $b.first.state, $b.first.stateAfterRenders, $b.later.state, $b.later.stateAfterRenders, $b.final.state, $b.again.state, $b.again.stateAfterRenders, $b.again.final.state) { $s.mount.blueprint = 'a207eff7953731b44acf1a3fa4354c2d' }; $f.plan.steps[0].result.seat[0].companion.blueprint = 'a207eff7953731b44acf1a3fa4354c2d' } }
Refused 'another animal at the end' 'final record''s mount' { Read-Load { $b.final.state.mount.blueprint = 'a207eff7953731b44acf1a3fa4354c2d' } }
Refused 'a renamed Horse' 'loaded mount''s name' { Read-Load { $b.first.state.mount.name = 'Another' } }
Refused 'a load that spent an action' 'less of its actions' { Read-Load { $b.first.state.rider.actions = @(6.0, 0.0, 0.0) } }
Refused 'a write on the way' '1 write(s)' { Read-Load { $b.transfer.writes = 1 } }
Refused 'a pair lost on arrival' '1 failed pair(s)' { Read-Load { $b.transfer.failedPairs = 1 } }
Refused 'a human in the dwarf''s place' 'HumanRace' { Read-Load { $b.later.seat[0].rig.race = 'HumanRace' } }
Refused 'a seat that has not settled' 'seat has not settled' { Read-Load { $b.first.seat[0].presentation = 'x;seatCalibration=pending;y' } }
Refused 'a cost of the load that ran off before the first record' 'less of its actions' { Read-Load { $b.spent.rider.most = @(0.0, 6.0, 0.0, 0.0) } }
Refused 'the Horse''s standard action gone later on' 'loaded mount has less of its actions' { Read-Load { $b.later.state.mount.actions = @(6.0, 0.0, 0.0) } }
Refused 'a reaction gone' 'lost a reaction' { Read-Load { $b.spent.mount.reactions = 0 } }
Refused 'nobody watching what was spent' 'has holes' { Read-Load { $b.spent.mount.looks = 3 } }
Refused 'a reaction already gone at the first look' 'lost a reaction (spent): 0 of 1' { Read-Load { foreach ($s in $b.spent.rider, $b.ordered.rider) { $s.reactions = 0 } } }
Refused 'a reaction''s own wait' 'less of its actions' { Read-Load { $b.spent.rider.most = @(0.0, 0.0, 0.0, 6.0) } }
Refused 'the Horse''s standard action gone after getting on again' 'loaded mount has less of its actions left than the saved one (ordered' { Read-Load { $b.ordered.mount.most = @(6.0, 0.0, 0.0, 0.0) } }
Refused 'a move action for an order the game never charges' 'less of its actions' { Read-Load { $b.ordered.rider.most = @(0.0, 3.0, 0.0, 0.0) } }
Refused 'two move actions apart, each run off again' 'less of its actions' { Read-Load { $b.spent.rider.most = @(0.0, 3.0, 0.0, 0.0); $b.ordered.rider.most = @(0.0, 3.0, 0.0, 0.0) } }
Refused 'a cost that only the second mounting shows' 'saved one (again)' { Read-Load { $b.again.state.rider.actions = @(0.0, 3.0, 0.0) } }
Refused 'a cost that only its pictures show' 'saved one (again, drawn)' { Read-Load { $b.again.stateAfterRenders.mount.actions = @(6.0, 0.0, 0.0) } }
Refused 'a cost that only the first end on foot shows' 'saved one (final)' { Read-Load { $b.final.state.rider.actions = @(0.0, 0.0, 6.0) } }
Refused 'a reaction''s wait that only the last record shows' 'saved one (last)' { Read-Load { $b.again.final.state.mount.reactionWait = 6.0 } }
Refused 'a reaction gone in the last record' 'lost a reaction (last)' { Read-Load { $b.again.final.state.rider.reactions = 0 } }
Refused 'a record that knows more than its watch' 'its watch did not see' { Read-Load { $f.plan.steps[1].result.atSave.rider.actions = @(3.0, 0.0, 0.0); $b.later.state.rider.actions = @(3.0, 0.0, 0.0) } }
Refused 'a record without its reactions'' wait' 'does not say what its rider had left' { Read-Load { $b.later.state.rider.PSObject.Properties.Remove('reactionWait') } }
Refused 'a watch that began late' 'did not begin with the restoration' { Read-Load { $b.spent.unrestored = 97 } }
Refused 'a watch that found one of them only later' 'did not begin with the restoration' { Read-Load { $b.spent.missed = 1 } }
Refused 'a restoration nobody saw begin' 'did not begin with the restoration' { Read-Load { $b.spent.unrestored = -1 } }
Refused 'two frames between two looks' 'has holes' { Read-Load { $b.ordered.gap = 2 } }
Refused 'fewer looks than frames' 'has holes' { Read-Load { $b.spent.mount.looks = 899 } }
Refused 'nobody watching at the first order' 'has holes' { Read-Load { $b.ordered.from = 1001; foreach ($u in $b.ordered.rider, $b.ordered.mount) { $u.looks = 898 } } }
Refused 'a watch that stopped before the end' 'made outside its watch' { Read-Load { $b.ordered.until = 1250; foreach ($u in $b.ordered.rider, $b.ordered.mount) { $u.looks = 252 } } }
Refused 'the last record nine frames after the drawn seat' 'only 9 frames after' { Read-Load { $b.again.final.state.frame = 1229 } }
Refused 'the record on foot in the very frame of the drawn seat' 'only 0 frames after' { Read-Load { $b.final.state.frame = 420 } }
Good 'the last record ten frames after the drawn seat' { Read-Load { $b.again.final.state.frame = 1230 } }
Refused 'nine milliseconds of a move action' 'less of its actions' { Read-Load { $b.ordered.rider.most = @(0.0, 0.009, 0.0, 0.0) } }
Refused 'nine milliseconds in one record' 'less of its actions left than the saved one (again)' { Read-Load { $b.again.state.rider.actions = @(0.0, 0.009, 0.0) } }
Refused 'an end on foot before its own mounting' 'last record was made before the again, drawn one' { Read-Load { $b.again.final.state.frame = 1000 } }
Refused 'a watch that does not say when it looked' 'does not say when it looked' { Read-Load { $b.spent.PSObject.Properties.Remove('missed') } }
Refused 'a save that does not say what was left' 'does not say what its rider had left' { Read-Load { $f.plan.steps[1].result.atSave.rider.PSObject.Properties.Remove('reactionWait') } }
Refused 'nothing restored at all' 'restored 0 unit(s)' { Read-Load { foreach ($r in $b.restoration, $b.restorationLater, $b.restorationAfter) { $r.semanticRestores = 0; $r.presentationRestores = 0 } } }
Refused 'shown a second time on arrival' 'showed 2 pair(s)' { Read-Load { foreach ($r in $b.restorationLater, $b.restorationAfter) { $r.presentationRestores = 2 } } }
Refused 'a pair that still owes its cleanup' 'left something of the mounting behind' { Read-Load { $b.again.final.state.residue.owned = 1 } }
Refused 'something the ended pair still holds' 'left something of the mounting behind' { Read-Load { $b.final.state.residue.held = $true } }
Refused 'another animal after the pictures' 'later record is mounted without its exact pair' { Read-Load { $b.later.stateAfterRenders.mount.id = '55555555-5555-4555-8555-555555555555' } }
Refused 'no longer the companion after the pictures' 'no longer the rider''s companion in the again record' { Read-Load { $b.again.stateAfterRenders.petOfRider = $null } }
Refused 'another animal beside the rider on foot' 'last record shows another animal' { Read-Load { $b.again.final.row.companion.id = '55555555-5555-4555-8555-555555555555' } }
Refused 'the first seat''s pictures shown again' 'picture of another look' { Read-Load { $b.again.shots = $b.first.shots } }
Refused 'one picture eight times' 'shows a picture twice' { Read-Load { $b.again.shots = @(1..8 | ForEach-Object { $b.again.shots[0] }) } }
Refused 'one picture under two names' 'shows a picture twice' { Read-Load { $b.again.shots[3].sha256 = $b.first.shots[3].sha256 } }
Refused 'four pictures of eight' 'holds 4 usable renders, not 8' { Read-Load { $b.later.shots = @($b.later.shots[0..3]) } }
Refused 'a picture from no known place' 'no picture from its place ''rear''' { Read-Load { $b.later.shots[3].file = 'movement-visuals/sprint5-bareback-cold-later-rig-rider-9.png' } }
Refused 'a picture taken before its look' 'was not taken during its look' { Read-Load { $b.again.shots[2].frame = 1000 } }
Refused 'a picture that does not say when' 'was not taken during its look' { Read-Load { $b.again.shots[2].PSObject.Properties.Remove('frame') } }
Refused 'another profile while it was drawn' 'changed while it was drawn (profile)' { Read-Load { $b.later.stateAfterRenders.profile = 'another' } }
Refused 'another size while it was drawn' 'changed while it was drawn (the mount''s size)' { Read-Load { $b.later.stateAfterRenders.mount.size = 'Huge' } }
Refused 'another animal in the last observation' 'last observation''s animal has another blueprint' { Read-Load { $b.again.final.row.companion.blueprint = 'a207eff7953731b44acf1a3fa4354c2d' } }
Refused 'an animal of another own size at the end' 'final observation''s animal has another originalSize' { Read-Load { $b.final.row.companion.originalSize = 'Medium' } }
Refused 'an animal of another level at the second mounting' 'again observation''s animal has another level' { Read-Load { $b.again.seat[0].companion.level = 2 } }
Refused 'an order the game refused' 'native control count refused' { Read-Load { $b.controls.refused = 1 } }
Refused 'a load without its area change' 'to another area' { Read-Load { $q.bearBoarCold.transfer = 'none'; $b.transferMode = 'none'; $b.transfer = $null } }
Refused 'a load never admitted' 'did not reach its end' { Read-Load { $b.admitted = $false } }
Refused 'a renamed Horse at the second mounting' 'again record''s mount has another name' { Read-Load { $b.again.state.mount.name = 'Another' } }
Refused 'another animal at the second mounting' 'again record''s mount has another blueprint' { Read-Load { $b.again.state.mount.blueprint = 'a207eff7953731b44acf1a3fa4354c2d' } }
Refused 'another animal on foot at the very end' 'last record is not of the saved rider and mount' { Read-Load { $b.again.final.state.mount.id = '55555555-5555-4555-8555-555555555555' } }
Refused 'no longer the companion at the second mounting' 'no longer the rider''s companion in the again record' { Read-Load { $b.again.state.petOfRider = $null } }
Refused 'the first seat shown again' 'beside pair' { Read-Load { $b.again.seat = $b.first.seat } }
Refused 'a second pair its order did not make' 'not the pair its order made' { Read-Load { $b.again.mount.pair.id = $pair } }
Refused 'the pair changed while it was drawn' 'beside pair' { Read-Load { $b.again.stateAfterRenders.pairId = $pair } }
Refused 'no pictures of the second mounting' 'again record holds 0 usable renders' { Read-Load { $b.again.shots = @() } }
Refused 'restored once more by getting off' 'restored 3 unit(s)' { Read-Load { $b.restorationAfter.semanticRestores = 3 } }
Refused 'a pair left behind on foot' 'rider on foot' { Read-Load { $b.again.final.state.activePair = $true; $b.again.final.state.pairState = 'Unmounted' } }
Refused 'a pose left behind' 'left something of the mounting behind' { Read-Load { $b.final.state.residue.poses = 1 } }
Refused 'a carrying point left behind' 'left something of the mounting behind' { Read-Load { $b.again.final.state.residue.points = 1 } }
Refused 'hips 8 mm off on two axes' 'away from the first seat' { Read-Load { $b.later.seat[0].seat.hips.y += 0.008; $b.later.seat[0].seat.hips.z += 0.008 } }
# The fault of the released versions: the second mounting put the rider's place for the rules at 23 cm along the Horse instead of 47, with the hips unmoved.
Refused 'the rule position moved from 47 to 23 cm by the second mounting' 'rule position is at 0.23 m along z' { Read-Load { $s = $b.again.seat[0]; $s.seat.riderRoot.z = 0.23; $s.riderEntityFromMount.z = 0.23 } }
Refused 'the unit elsewhere than its body' 'rule position is at 0.23 m along z' { Read-Load { $b.again.seat[0].riderEntityFromMount.z = 0.23 } }
Refused 'both drawn at 47 cm while the units stand 23 apart' 'rule position is 0.23 m from' { Read-Load { $b.again.seat[0].riderEntityDistance = 0.23 } }
foreach ($name in 'first','later','again') { foreach ($when in 'state','stateAfterRenders') {
    Refused "the units 23 cm apart in $name, $when" "The $name record has the rider's unit 0.23 m from" { Read-Load { $b.$name.$when.flatDistance = 0.23 } }
    Refused "the rider's unit moved to 23 cm in $name, $when" "The $name record has the rider's unit 0.23 m from" { Read-Load { $b.$name.$when.rider.position.z = 20.23 } }
} }
Refused 'the rider''s unit lower after the pictures' 'above the mount' { Read-Load { $b.later.stateAfterRenders.rider.position.y = 6.3 } }
Refused 'no word of where the units stand after the pictures' 'where its two units stand' { Read-Load { $b.later.stateAfterRenders.PSObject.Properties.Remove('flatDistance') } }
Refused 'the unit 18 mm from the first seat, each within its own centimetre' 'from the first seat' { Read-Load { $b.first.seat[0].riderEntityFromMount.z = 0.459; $b.later.seat[0].riderEntityFromMount.z = 0.477; $b.again.seat[0].riderEntityFromMount.z = 0.477 } }
Refused 'the same between the area change and the second mounting' 'against the later' { Read-Load { $b.later.seat[0].riderEntityFromMount.z = 0.459; $b.again.seat[0].riderEntityFromMount.z = 0.477 } }
Refused 'the body elsewhere than its unit' 'rule position is at 0.23 m along z' { Read-Load { $b.again.seat[0].seat.riderRoot.z = 0.23 } }
Refused 'the rule position moved by the load' 'rule position is at 0.4 m along z' { Read-Load { $b.first.seat[0].seat.riderRoot.z = 0.4; $b.first.seat[0].riderEntityFromMount.z = 0.4 } }
Refused 'the rule position moved by the area change' 'rule position is at 1.5 m along y' { Read-Load { $b.later.seat[0].riderEntityFromMount.y = 1.5 } }
Refused 'no word of the rule position' 'where the game places the rider' { Read-Load { $b.again.seat[0].PSObject.Properties.Remove('riderEntityFromMount') } }
Good 'a rule position within a centimetre' { Read-Load { $b.again.seat[0].seat.riderRoot.z = 0.472; $b.again.seat[0].riderEntityFromMount.z = 0.472 } }
Refused 'a rule position beyond its limit' 'rule position is 0.72' { Read-Load { $b.again.seat[0].riderEntityDistance = 0.72 } }
Good 'a back tilted by 35 degrees' { Read-Load { $s = $b.later.seat[0].seat; $s | Add-Member backTiltDegrees 35.0; $s.declaredTopMinusSurface = -0.10 } }
Refused 'the same gap on a level back' 'declared seat point' { Read-Load { $s = $b.later.seat[0].seat; $s | Add-Member backTiltDegrees 0.0; $s.declaredTopMinusSurface = -0.10 } }
Refused 'a seat 8 cm over a tilted back' 'declared seat point' { Read-Load { $s = $b.later.seat[0].seat; $s | Add-Member backTiltDegrees 35.0; $s.declaredTopMinusSurface = 0.08 } }
Refused 'hips 2 cm off the saved seat' 'away from the first seat' { Read-Load { $b.later.seat[0].seat.hips.y += 0.02 } }
Refused 'a boot 9 cm in the Horse' 'drawn boot' { Read-Load { $b.later.seat[0].seat.riderMesh.boot.deepest = 0.09 } }
Refused 'a Mount control that is off at the end' 'could not mount again' { Read-Load { $b.final.row.mountControl.enabled = $false } }
Refused 'a Mount control that is gone at the end' 'Mount control is gone' { Read-Load { $b.final.row.mountControl.visible = $false } }
Refused 'no profile beside the rider at the end' 'could not mount again' { Read-Load { $b.final.row.companion.pairProfile = $null } }
Refused 'a Mount control that is off at the very end' 'On foot at the end the rider could not mount again' { Read-Load { $b.again.final.row.mountControl.enabled = $false } }
Refused 'a Mount control that is gone at the very end' 'On foot at the end the rider could not mount again' { Read-Load { $b.again.final.row.mountControl.visible = $false } }
Refused 'somebody else''s row at the very end' 'On foot at the end the seat row is not the rider''s' { Read-Load { $b.again.final.row.unit = 'main' } }
Refused 'a pair no longer supported at the very end' 'On foot at the end the product no longer supports the pair' { Read-Load { $b.again.final.state.profile = $null } }
Refused 'a dressed animal bare at the very end' 'On foot at the end the companion does not wear its settled saddle' { Read-Load { foreach ($r in $b.first.seat[0], $b.final.row) { $r.companion | Add-Member saddle ([pscustomobject]@{ worn = $true; settled = $true }) } } }
# The names a save recorded, in every one of the eight states: named here on the saved pair and all of them, then lost in one.
$named = { foreach ($s in $f.plan.steps[1].result.atSave, $b.first.state, $b.first.stateAfterRenders, $b.later.state, $b.later.stateAfterRenders, $b.final.state, $b.again.state, $b.again.stateAfterRenders, $b.again.final.state) { $s.rider | Add-Member customName $null; $s.mount | Add-Member customName 'Biscuit' } }
Good 'a named Horse that kept its name throughout' { Read-Load $named }
foreach ($lost in @(@('first', { $b.first.state }), @('first, drawn', { $b.first.stateAfterRenders }), @('later', { $b.later.state }), @('later, drawn', { $b.later.stateAfterRenders }), @('final', { $b.final.state }), @('again', { $b.again.state }), @('again, drawn', { $b.again.stateAfterRenders }), @('last', { $b.again.final.state }))) {
    Refused "a given name lost in the $($lost[0]) record" "In the $($lost[0]) record the mount has the customName" { Read-Load { . $named; (& $lost[1]).mount.customName = $null } }
}
Refused 'no second mounting' 'did not get on again' { Read-Load { $b.again = $null } }
Refused 'a second mounting 3 cm further back' 'The again record against the save run' { Read-Load { $b.again.seat[0].seat.hips.z -= 0.03 } }
Refused 'left mounted at the end' 'The second mounting did not end with the rider on foot' { Read-Load { $s = $b.again.final.state; $s.mounted = $true; $s.activePair = $true; $s.pairId = $pair2; $s.pairRider = $rider; $s.pairMount = $horse } }
Refused 'an extra order' 'native control count requests' { Read-Load { $b.controls.requests = 4 } }

# ---- a stock companion that lost its size: refused to the end, not only when it is first looked at
function New-Refused([scriptblock]$Change = { }) {
    $s = New-State ''; $s.profile = $null; $s.refusal = 'The size of the rider is not below the size of the mount.'; $r = New-Seat $false; $r.companion.pairProfile = $null; $r.mountControl = @{ visible = $true; enabled = $false }
    $s = Copy-Json $s; $r = Copy-Json $r; & $Change; Assert-KmcRefusedForSize $s $r $horse 'final'
}
Good 'refused for its size at the end' { New-Refused }
Refused 'a Mount control that came back' 'Mount control is ready' { New-Refused { $r.mountControl.enabled = $true } }
Refused 'a seat that came back' 'Mount control is ready' { New-Refused { $r.companion.pairProfile = $profileId } }
Refused 'another animal beside the rider' 'another animal' { New-Refused { $r.companion.id = $rider } }
Refused 'refused for something else' 'another reason than its size' { New-Refused { $s.refusal = 'dead' } }

# The whole outcome of a pair whose growth ran out on the way: on foot and refused when it is first looked at, and still so after its pictures.
function Read-Ended([scriptblock]$Change = { }) {
    $q = Copy-Json $request; $c = Copy-Json $cold; $b = $c.bearBoarCold; $q.bearBoarCold.expect = $b.expect = 'on-foot'; $q.bearBoarCold.transfer = $b.transferMode = 'expire'
    $b.transfer.resumes = 0; $b.transfer.retiredPairs = 1; $b.transfer.forced = Copy-Json @{ sizeBefore = 'Large'; sizeAfter = 'Medium' }; $b.dismountOrdered = $false; $b.again = $null; $b.PSObject.Properties.Remove('dismount')
    foreach ($s in $b.later.state, $b.later.stateAfterRenders, $b.final.state) { $was = $s.frame; $n = Copy-Json (New-State ''); foreach ($p in $n.PSObject.Properties) { $s.($p.Name) = $p.Value }; $s.frame = $was; $s.profile = $null; $s.refusal = 'Wrong size.'; $s.mount.size = 'Medium' }
    foreach ($look in 'later','final') { $r = New-Seat $false; $r.companion.pairProfile = $null; $r.companion.size = 'Medium'; $r.mountControl = @{ visible = $true; enabled = $false }; $r = Copy-Json $r; if ($look -ceq 'later') { $b.later.seat = @($r) } else { $b.final.row = $r } }
    $b.later.shots = @($b.later.shots | Where-Object { $_.file -cnotlike '*-close-*' })
    & $Change; [void](Assert-KmcBearBoarColdEvidence $q $c -PassThru)
}
Good 'a pair whose growth ran out on the way' { Read-Ended }
Refused 'a pair back in the saddle while its pictures were taken' 'changed while it was drawn (mounted)' { Read-Ended { $s = $b.later.stateAfterRenders; $s.mounted = $true; $s.activePair = $true; $s.pairId = $pair; $s.pairRider = $rider; $s.pairMount = $horse; $s.profile = $profileId } }
Refused 'a size that came back while its pictures were taken' 'changed while it was drawn (the mount''s size)' { Read-Ended { $b.later.stateAfterRenders.mount.size = 'Large' } }
Refused 'something left behind after its pictures' 'The wait, drawn, left something' { Read-Ended { $b.later.stateAfterRenders.residue.points = 1 } }
Refused 'eight pictures of a rider on foot' 'usable renders, not 5' { Read-Ended { $b.later.shots = @($b.first.shots) } }

# ---- the pictures on disk
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-dwarfhorse-shots-' + [Guid]::NewGuid().ToString('N'))
try {
    [void][IO.Directory]::CreateDirectory((Join-Path $folder 'movement-visuals')); $shown = Copy-Json $cold
    foreach ($look in 'first','later','again') { foreach ($shot in $shown.bearBoarCold.$look.shots) { $p = Join-Path $folder $shot.file; [IO.File]::WriteAllText($p, $shot.file); $shot.sha256 = Get-KmcSha256 $p } }
    $listing = @{ artifacts = @(foreach ($look in 'first','later','again') { foreach ($shot in $shown.bearBoarCold.$look.shots) { @{ relativePath = $shot.file; kind = 'screenshot'; sha256 = $shot.sha256 } } }) }
    $list = Join-Path $folder 'runtime-artifacts.json'; $written = ConvertTo-Json $listing -Depth 5; [IO.File]::WriteAllText($list, $written)
    Good 'the pictures the run took' { Assert-KmcBearBoarColdPictures $shown $folder }
    Refused 'a picture the run never listed' 'list of artifacts' { [IO.File]::WriteAllText($list, (ConvertTo-Json @{ artifacts = @($listing.artifacts | Select-Object -Skip 1) } -Depth 5)); Assert-KmcBearBoarColdPictures $shown $folder }
    Refused 'no list at all' 'no list of its artifacts' { Remove-Item -LiteralPath $list; Assert-KmcBearBoarColdPictures $shown $folder }
    [IO.File]::WriteAllText($list, $written)
    Refused 'a picture changed since' 'is not the one on disk' { [IO.File]::WriteAllText((Join-Path $folder $shown.bearBoarCold.again.shots[2].file), 'x'); Assert-KmcBearBoarColdPictures $shown $folder }
    Refused 'a picture that is gone' 'is not the one on disk' { Remove-Item -LiteralPath (Join-Path $folder $shown.bearBoarCold.first.shots[0].file); Assert-KmcBearBoarColdPictures $shown $folder }
}
finally { if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force } }

# ---- the Manual on disk: its own run, root, bytes and nothing beside it
$lab = Join-Path ([IO.Path]::GetTempPath()) ('kmc-dwarfhorse-' + [Guid]::NewGuid().ToString('N')); $id = 'cav08-plan-dwarf-horse-save-04'; $commit = 'e' * 40; $dll = 'f' * 64; $token = '7' * 64
function Assert-KmcCavalierPlanEvidence { }   # the producer's own verdict is the plan suite's subject; here only the custody after it
function Write-Lab([scriptblock]$Change = { }) {
    if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force }
    $evidence = Join-Path $lab "runtime-evidence/$id"; $root = [IO.Path]::GetFullPath((Join-Path $lab "runtime-staging/persistence-$id")); $saves = Join-Path $root 'Saved Games'
    foreach ($d in $evidence, $saves, (Join-Path $lab 'runtime-state/run-transactions')) { [void][IO.Directory]::CreateDirectory($d) }
    [IO.File]::WriteAllText((Join-Path $saves 'Manual_1_KMC_CAV.zks'), 'foundation'); [IO.File]::WriteAllText((Join-Path $saves 'Manual_2_KMC_DWARFHORSE.zks'), 'a dwarf on a horse')
    $describe = { param($Name, $Leaf) $p = Join-Path $saves $Leaf; @{ fileName = $Leaf; internalName = $Name; gameId = 'g'; gameName = 'n'; area = ('c' * 32); length = (Get-Item -LiteralPath $p).Length; sha256 = (Get-KmcSha256 $p) } }
    $input1 = & $describe 'KMC_CAV' 'Manual_1_KMC_CAV.zks'; $output = & $describe 'KMC_DWARFHORSE' 'Manual_2_KMC_DWARFHORSE.zks'; $script:hash = $output.sha256
    $keep = $saved.Clone(); $keep.manual = $output
    $steps = @(@{ id = 'save'; do = 'save'; result = @{ saved = $keep } })
    $x = @{ request = @{ runId = $id; scenario = 'cavalier-plan'; commit = $commit; dllSha256 = $dll; evidenceRoot = $evidence; transactionToken = $token; cavalierCold = @{ mainId = 'm'; ownerId = 'o'; petId = 'p'; manual = $input1 }; cavalierPlan = @{ text = (ConvertTo-Json @{ name = 'dwarf-horse-save'; steps = @(@{ id = 'save'; do = 'save' }) } -Depth 5) } }
        game = @{ runId = $id; transactionToken = $token; scenario = 'cavalier-plan'; commit = $commit; dllSha256 = $dll; status = 'PASS'; saveRequestCount = 1; loadRequestCount = 1; cavalierIsolatedCold = @{ combatFixture = @{ checkpoint = @{ manual = $output }; plan = @{ steps = $steps } } } }
        combined = @{ runId = $id; token = $token; phase = 'restored'; restorationErrors = @() }; settled = @{ runId = $id; profileRestoredAndVerified = $true }
        inventory = @{ root = $root; runId = $id; unexpectedLeaves = @(); savedGames = @(foreach ($m in $input1, $output) { @{ name = $m.fileName; directory = $false; length = $m.length; sha256 = $m.sha256 } }) } }
    $x.result = @{ runId = $id; transactionToken = $token; scenario = 'cavalier-plan'; commit = $commit; dllSha256 = $dll; status = 'PASS'; saveProtectionPassed = $true; modsRestored = $true; errors = @() }
    & $Change
    $gamePath = Join-Path $evidence 'runtime-game-result.json'
    Write-KmcJsonAtomic $gamePath (Copy-Json $x.game)
    Write-KmcJsonAtomic (Join-Path $evidence 'runtime-request.json') (Copy-Json $x.request); Write-KmcJsonAtomic (Join-Path $evidence 'cavalier-profile-settled.json') (Copy-Json $x.settled); Write-KmcJsonAtomic (Join-Path $evidence 'isolated-campaign-root.json') (Copy-Json $x.inventory)
    Write-KmcJsonAtomic (Join-Path $evidence 'runtime-result.json') (Copy-Json ($x.result + @{ gameResultSha256 = (Get-KmcSha256 $gamePath) }))
    Write-KmcJsonAtomic (Join-Path $lab "runtime-state/run-transactions/$id.json") (Copy-Json $x.combined)
}
$ledger = Copy-Json @{ entries = @(@{ kind = 'native'; selection = "cavalier-plan/dwarf-horse-save/launch/$id"; status = 'completed' }) }
try {
    Good 'the saved Manual, from its own root' { Write-Lab; $v = Get-KmcBearBoarColdSource $lab $ledger $id $script:hash 'cav08-dwarfhorse-cold-04b'; if ($v.commit -cne $commit -or $v.dllSha256 -cne $dll -or $v.pair.mountId -cne $horse) { throw 'pair or build' } }
    Refused 'a load of another number' 'does not belong to this cold attempt' { Get-KmcBearBoarColdSource $lab $ledger $id $script:hash 'cav08-dwarfhorse-cold-03' }
    Refused 'a stock companion''s load of the Horse''s save' 'does not belong to this cold attempt' { Get-KmcBearBoarColdSource $lab $ledger $id $script:hash 'cav08-bearboar-cold-bear-save-04' }
    Refused 'a stale hash' 'did not commit the pinned Manual' { Get-KmcBearBoarVerifiedManual $lab $id ('d' * 64) }
    Refused 'a producer the ledger never saw finish' 'did not complete successfully' { $l = Copy-Json $ledger; $l.entries[0].status = 'failed'; Get-KmcBearBoarColdSource $lab $l $id $script:hash 'cav08-dwarfhorse-cold-04' }
    Refused 'changed bytes of the same length' 'bytes changed' { Write-Lab; [IO.File]::WriteAllText((Join-Path $lab "runtime-staging/persistence-$id/Saved Games/Manual_2_KMC_DWARFHORSE.zks"), 'a dwarf on a mouse'); Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Refused 'a third save beside it' 'leaf count differs' { Write-Lab; [IO.File]::WriteAllText((Join-Path $lab "runtime-staging/persistence-$id/Saved Games/Quick_1.zks"), 'x'); Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Refused 'a root outside the lab' 'root or leaf count differs' { Write-Lab { $x.inventory.root = 'C:\elsewhere\persistence-' + $id }; Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Refused 'a run not put back' 'did not settle' { Write-Lab { $x.combined.phase = 'staged' }; Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Refused 'another commit with the same DLL' 'identity or candidate differs' { Write-Lab { $x.result.commit = '1' * 40 }; Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Refused 'another transaction''s result' 'identity or candidate differs' { Write-Lab { $x.result.transactionToken = '8' * 64 }; Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Refused 'another transaction''s game' 'identity or candidate differs' { Write-Lab { $x.game.transactionToken = '8' * 64 }; Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
    Good 'the same source read twice' { Write-Lab; $v = Get-KmcBearBoarVerifiedManual $lab $id $script:hash; Assert-KmcBearBoarSameSource $v (Get-KmcBearBoarVerifiedManual $lab $id $script:hash) }
    Refused 'another pair under the lock' 'pair changed before locked staging' { $v = Get-KmcBearBoarVerifiedManual $lab $id $script:hash; $w = Get-KmcBearBoarVerifiedManual $lab $id $script:hash; $w.pair.mountId = 'another'; Assert-KmcBearBoarSameSource $v $w }
    Refused 'a game of another build' 'identity or candidate differs' { Write-Lab { $x.game.dllSha256 = '0' * 64 }; Get-KmcBearBoarVerifiedManual $lab $id $script:hash }
}
finally { if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force } }
Write-Output "Dwarf on the Horse, save and load: $script:passed passed"
