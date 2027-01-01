# Bear and Boar save and reload: two launches.
#  1. A plan named bearboar-<animal>-save... (scenario cavalier-plan) ends in the one step save: the rider may be mounted, its
#     companion is kept, and the game writes one guarded Manual (KMC_BEARBOAR) beside the read-only foundation.
#  2. A run of bearboar-cold loads that Manual in a fresh process and its own root, and records the pair after the product's
#     restoration has settled, again after the declared game time, and on foot after an ordinary Dismount if it was still mounted.
# Here: the source of the cold run, the reader of the save step and the readers of the cold run. The run ids are in
# OrdinaryAttackFoundation.ps1 (Test-KmcBearBoarWriter, Get-KmcBearBoarProducer); the game side is
# RuntimeAutomationHost.BearBoarSave.cs and RuntimeAutomationHost.BearBoarCold.cs.
# Needs, when called: RuntimeHarness.Common.ps1 (Read-KmcJson, Get-KmcSha256, Assert-KmcChildPath, Assert-KmcNotReparsePoint,
# Assert-KmcNotHardLink, Assert-KmcExactProperties) and CavalierPlan.ps1, which loads this file.
# A dwarf on the Horse goes the same way under its own names: plan dwarf-horse-save, runs cav08-dwarfhorse-cold-*, Manual KMC_DWARFHORSE.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
. (Join-Path $PSScriptRoot 'ShortLegSeatChecks.ps1')
# Companion recovery goes the same way a third time: plans recovery-<horse|ridingdog>-<dead|well>save, runs cav08-recovery-cold-*, Manual KMC_RECOVERY.
. (Join-Path $PSScriptRoot 'CompanionRecoverySave.ps1')
. (Join-Path $PSScriptRoot 'ClosingSaveChecks.ps1')
. (Join-Path $PSScriptRoot 'PairsColdChecks.ps1')
$script:KmcHorseUnit = '4016c7db400ab721ff125aef9e65e202'

# The Horse of the dwarf's route, and the stock companions the product seats without a hand-made profile (Domain MountedRiderProfileCatalog.BarebackSeat): Bear, Boar, Dog, Wolf, Ekundayo's own Wolf, Elk, Smilodon, Leopard, Monitor Lizard.
$script:KmcStockCompanionUnits = @('a207eff7953731b44acf1a3fa4354c2d','3eb6ad60c8b9fe34fafa32e1f429ff5b','918939943bf32ba4a95470ea696c2ba5','eab864d9ca3415644a792792fd81bf87','ef4e6551044872b4cb99dff10f707971','8e43d402ca1a2ad44ac9d2c9fe99f32c','8a6986e17799d7d4b90f0c158b31c5b9','54cf380dee486ff42b803174d1b9da1b','57381165c3f4b4740a872e54f62c3a14',$script:KmcHorseUnit)

# ---- the save step

# The row of the plan's last step when that step is save, or nothing.
function Get-KmcBearBoarSaveRow($Plan, $PlanEvidence) {
    $steps = @($Plan.steps)
    if ($steps.Count -eq 0 -or [string]$steps[-1].do -cne 'save') { return $null }
    $rows = @(@($PlanEvidence.steps) | Where-Object { $_.id -ceq $steps[-1].id })
    if ($rows.Count -ne 1) { throw 'The save step has no single record.' }
    return $rows[0]
}

# A plan that ends in save keeps its rider's companion. While that pair is one the product supports, the rider still owns its
# mounted controls at the finish (Get-KmcPlanControlOwners): the one declared exception to "only Cavalier hires own controls".
function Get-KmcBearBoarKeptRider($Plan, $Holder) {
    $row = Get-KmcBearBoarSaveRow $Plan $Holder.combatFixture.plan
    if ($null -eq $row) { return $null }
    $after = Get-KmcPlanField (Get-KmcPlanField $row 'result') 'committed'
    # The pair of such a save lost its size: a stock companion the product seats keeps its rider's controls at any size.
    $before = Get-KmcPlanField (Get-KmcPlanField $row 'result') 'before'; if ([string]$Plan.name -cin $script:KmcClosingPlans -and $null -ne $before) { return [string]$before.rider.id }
    if ($null -eq $after -or [string]::IsNullOrEmpty([string]$after.profile)) { return $null }
    return [string]$after.rider.id
}

function Assert-KmcBearBoarPairRecord($State, [string]$What) {
    if ($null -eq $State -or $null -eq $State.rider -or $null -eq $State.mount) { throw "$What names no rider and mount." }
    foreach ($unit in $State.rider, $State.mount) {
        if ([string]::IsNullOrWhiteSpace([string]$unit.id) -or [string]$unit.blueprint -cnotmatch '^[0-9a-f]{32}$' -or
            $null -eq $script:BarebackSizes[[string]$unit.size] -or $unit.conscious -isnot [bool] -or $unit.dead -isnot [bool] -or $unit.inGame -isnot [bool]) { throw "$What holds a malformed unit." }
    }
    if ([string]$State.rider.id -ceq [string]$State.mount.id -or $State.mounted -isnot [bool] -or $State.activePair -isnot [bool]) { throw "$What is not one rider and one mount." }
    if ($State.mounted -and ([string]$State.pairRider -cne [string]$State.rider.id -or [string]$State.pairMount -cne [string]$State.mount.id -or
        [string]$State.pairId -cnotmatch '^[0-9a-f-]{36}$' -or [string]::IsNullOrEmpty([string]$State.profile))) { throw "$What is mounted without its exact pair and profile." }
}

# The generic reader's step 'save' (Assert-KmcCavalierPlanEvidence): a writer run and one save step, the last, belong together;
# the step recorded the pair in the frame of the request and after the commit, unchanged, and the Manual the game wrote.
function Assert-KmcBearBoarSaveStep($Request, $Fixture, $Run) {
    $steps = @($Run.plan.steps); $saves = @($steps | Where-Object { $_.do -ceq 'save' })
    $writer = Test-KmcBearBoarWriter ([string]$Request.runId)
    $cp = Get-KmcPlanField $Fixture 'checkpoint'
    if ($saves.Count -ne [int]$writer) { throw 'The save step and the run do not belong together.' }
    if (-not $writer) { if ($null -ne $cp) { throw 'A plan without a save step recorded a checkpoint.' }; return }
    if ([string]$steps[-1].do -cne 'save') { throw 'The save is not the plan''s last step.' }
    $r = (Get-KmcPlanRow $Run ([string]$saves[0].id)).result
    if (Test-KmcClosingWriter ([string]$Request.runId)) {
        Assert-KmcClosingSaveStep $r (Test-KmcClosingTurns ([string]$Request.runId)); $at = $r.before; $saved = Get-KmcPlanField $r 'saved'
        if ($null -eq $saved -or $null -eq $cp -or $cp.inCombat -ne $true) { throw 'The save of the fight recorded no Manual or checkpoint of its own.' }
        Assert-KmcBearBoarCommitted $Request $Run $at $cp $saved
        if ([string]$saved.foeId -cne [string]$Run.units.'t-kept'.id -or [string]$saved.foeId -cne [string]$Fixture.foe.id) { throw 'The save names another hostile than its fight had.' }
        return
    }
    $at = Get-KmcPlanField $r 'atSave'; $done = Get-KmcPlanField $r 'committed'; $saved = Get-KmcPlanField $r 'saved'
    if ($null -eq $at -or $null -eq $done -or $null -eq $saved -or $null -eq $cp) { throw 'The save step did not record its two states, its Manual and its checkpoint.' }
    Assert-KmcBearBoarPairRecord $at 'The state at the save'
    Assert-KmcBearBoarPairRecord $done 'The state after the commit'
    foreach ($field in 'mounted','pairId','pairRider','pairMount','profile','petOfRider','masterOfMount','inCombat') {
        if ([string]$at.$field -cne [string]$done.$field) { throw "Saving changed the pair's $field." }
    }
    foreach ($unit in 'rider','mount') { foreach ($field in 'id','name','blueprint','size','originalSize','level','hp','conscious','dead') {
        if ([string]$at.$unit.$field -cne [string]$done.$unit.$field) { throw "Saving changed the $unit's $field." } } }
    foreach ($unit in 'rider','mount') { foreach ($field in 'name','customName') { if ([string](Get-KmcPlanField $at.$unit $field) -cne [string](Get-KmcPlanField $done.$unit $field)) { throw "Saving changed the $unit's $field." } } }
    if ($at.paused -ne $false -or $at.inCombat -ne $false -or [string]$at.mode -cne 'Default') { throw 'The save was not asked in real time, unpaused and at peace.' }
    if ([string]$at.petOfRider -cne [string]$at.mount.id -or [string]$at.masterOfMount -cne [string]$at.rider.id) { throw 'The saved mount is not the rider''s kept companion.' }
    if ($cp.inCombat -ne $false) { throw 'The checkpoint was made in combat.' }
    Assert-KmcBearBoarCommitted $Request $Run $at $cp $saved
    if ([string]$saved.riderSize -cne [string]$at.rider.size -or [string]$saved.mountSize -cne [string]$at.mount.size -or [string]$saved.mounted -cne [string]$at.mounted) { throw 'What the step hands to the cold run is not the state at the save.' }
}

# The committed Manual of either kind of save step: the plan's own pair, one declared Manual of this campaign, one load and one write, and what the step hands on.
function Assert-KmcBearBoarCommitted($Request, $Run, $At, $Cp, $Saved) {
    if ([string]$at.rider.id -cne [string]$Run.units.rider.id -or [string]$at.mount.id -cne [string]$Run.units.riderMount.id) { throw 'The saved pair is not the plan''s rider and its companion.' }
    $m = $cp.manual
    $recovery = Test-KmcRecoverySave ([string]$Request.runId)
    if ($recovery) { Assert-KmcRecoverySaved $Request $r $Run }
    elseif ((Test-KmcDwarfHorseSave ([string]$Request.runId)) -ne ([string]$at.mount.blueprint -ceq $script:KmcHorseUnit)) { throw 'The saved mount is not the animal this run is named for.' }
    if ([string]$m.fileName -cne (Get-KmcPlanSaveLeaf ([string]$Request.runId)) -or [string]$m.internalName -cne (Get-KmcPlanSaveName ([string]$Request.runId)) -or [string]$m.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
        [long]$m.length -le 0 -or [string]$m.gameId -cne [string]$Request.cavalierCold.manual.gameId -or [string]$m.area -cne [string]$Request.cavalierCold.manual.area) { throw 'The committed Manual is not the declared Bear and Boar Manual of this campaign.' }
    if ($cp.callbacks -ne 1 -or $cp.loads -ne 1 -or $cp.writes -ne 1 -or [string]$cp.inputSha256 -cne [string]$Request.cavalierCold.manual.sha256) { throw 'The checkpoint is not one load and one write over the foundation.' }
    foreach ($field in 'fileName','internalName','gameId','gameName','area','sha256','length') { if ([string]$saved.manual.$field -cne [string]$m.$field) { throw "The step's Manual $field is not the committed one." } }
    if ([string]$saved.riderId -cne [string]$at.rider.id -or [string]$saved.mountId -cne [string]$at.mount.id -or [string]$saved.profile -cne $(if ($recovery) { $script:KmcRecoveryProfile } else { [string]$at.profile }) -or
        [string]$saved.pairId -cne [string]$at.pairId -or [double]$saved.gameSeconds -ne [double]$at.gameSeconds) { throw 'What the step hands to the cold run is not the state at the save.' }
}

# ---- the cold run's source

# The producer as it stands on disk, without the ledger: a passed save run of exactly this pin, its evidence accepted by the plan
# reader, its transaction settled, and its own root still holding exactly the foundation and the committed Manual. Called before
# admission, again under the lock, and by the final reader.
function Get-KmcBearBoarVerifiedManual([string]$LabRoot, [string]$ProducerRunId, [string]$Sha256) {
    if (-not (Test-KmcBearBoarWriter $ProducerRunId) -or $Sha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'The Bear and Boar producer run or pinned Manual hash is malformed.' }
    $evidenceParent = Join-Path $LabRoot 'runtime-evidence'
    $evidence = Assert-KmcChildPath (Join-Path $evidenceParent $ProducerRunId) $evidenceParent 'Bear and Boar producer evidence'
    $result = Read-KmcJson (Join-Path $evidence 'runtime-result.json')
    $request = Read-KmcJson (Join-Path $evidence 'runtime-request.json')
    $gamePath = Join-Path $evidence 'runtime-game-result.json'
    $game = Read-KmcJson $gamePath
    foreach ($row in $request, $result, $game) {
        if ([string]$row.runId -cne $ProducerRunId -or [string]$row.scenario -cne 'cavalier-plan' -or [string]$row.commit -cne [string]$request.commit -or
            [string]$row.dllSha256 -cne [string]$request.dllSha256 -or [string]$request.transactionToken -cnotmatch '^[0-9a-f]{64}$' -or [string]$row.transactionToken -cne [string]$request.transactionToken) { throw 'The Bear and Boar producer identity or candidate differs.' }
    }
    if ([IO.Path]::GetFullPath([string]$request.evidenceRoot) -cne [IO.Path]::GetFullPath($evidence) -or (Get-KmcSha256 $gamePath) -cne [string]$result.gameResultSha256 -or
        [string]$result.status -cne 'PASS' -or [string]$game.status -cne 'PASS' -or $result.saveProtectionPassed -ne $true -or $result.modsRestored -ne $true -or
        $game.saveRequestCount -ne 1 -or $game.loadRequestCount -ne 1 -or @($result.errors).Count) { throw 'The Bear and Boar producer is not a passed save run with its preserved game result and native counts.' }
    $combined = Read-KmcJson (Join-Path $LabRoot "runtime-state/run-transactions/$ProducerRunId.json")
    $settled = Read-KmcJson (Join-Path $evidence 'cavalier-profile-settled.json')
    if ([string]$combined.runId -cne $ProducerRunId -or [string]$combined.token -cne [string]$request.transactionToken -or [string]$combined.phase -cne 'restored' -or
        @($combined.restorationErrors).Count -or [string]$settled.runId -cne $ProducerRunId -or $settled.profileRestoredAndVerified -ne $true) { throw 'The Bear and Boar producer transaction did not settle.' }
    # A save of an earlier build is read again as a whole by this checkout's reader; only its list of all plans may be the older one.
    if (Test-KmcRecoverySave $ProducerRunId) { Assert-KmcRecoveryWriter $request $game } else { Assert-KmcCavalierPlanEvidence $request $game.cavalierIsolatedCold }
    $plan = ConvertFrom-Json -InputObject ([string]$request.cavalierPlan.text)
    $row = Get-KmcBearBoarSaveRow $plan $game.cavalierIsolatedCold.combatFixture.plan
    $cp = $game.cavalierIsolatedCold.combatFixture.checkpoint
    if ($null -eq $row -or $null -eq $cp -or [string]$cp.manual.sha256 -cne $Sha256) { throw 'The Bear and Boar producer did not commit the pinned Manual.' }
    $saved = $row.result.saved
    if ([string]::IsNullOrWhiteSpace([string]$saved.riderId) -or [string]::IsNullOrWhiteSpace([string]$saved.mountId) -or [string]::IsNullOrEmpty([string]$saved.profile)) {
        throw 'The Bear and Boar producer saved no supported pair: a cold run needs the rider, its mount and their profile.'
    }
    $staging = Join-Path $LabRoot 'runtime-staging'
    $root = Assert-KmcChildPath (Join-Path $staging ('persistence-' + $ProducerRunId)) $staging 'Bear and Boar producer root'
    $saves = Join-Path $root 'Saved Games'
    foreach ($dir in @($staging, $root, $saves)) { Assert-KmcNotReparsePoint $dir 'Bear and Boar producer directory' }
    $inventory = Read-KmcJson (Join-Path $evidence 'isolated-campaign-root.json')
    $disk = @(Get-ChildItem -LiteralPath $saves -Force)
    if ([string]$inventory.root -cne $root -or [string]$inventory.runId -cne $ProducerRunId -or @($inventory.unexpectedLeaves).Count -ne 0 -or
        @($inventory.savedGames).Count -ne 2 -or $disk.Count -ne 2) { throw 'The Bear and Boar producer root or leaf count differs.' }
    foreach ($descriptor in @($request.cavalierCold.manual, $cp.manual)) {
        $rows = @($inventory.savedGames | Where-Object name -ceq $descriptor.fileName)
        $files = @($disk | Where-Object Name -ceq $descriptor.fileName)
        if ($rows.Count -ne 1 -or $files.Count -ne 1 -or $rows[0].directory -ne $false -or $files[0].PSIsContainer -or
            $rows[0].length -ne $descriptor.length -or $files[0].Length -ne $descriptor.length -or [string]$rows[0].sha256 -cne [string]$descriptor.sha256) {
            throw 'The Bear and Boar producer leaf inventory differs from the native source or output.'
        }
        Assert-KmcNotReparsePoint $files[0].FullName 'Bear and Boar producer archive'
        Assert-KmcNotHardLink $files[0].FullName 'Bear and Boar producer archive'
        if ((Get-KmcSha256 $files[0].FullName) -cne [string]$descriptor.sha256) { throw 'The Bear and Boar producer archive bytes changed.' }
    }
    $manual = [ordered]@{ fileName = [string]$cp.manual.fileName; internalName = [string]$cp.manual.internalName; gameId = [string]$cp.manual.gameId
        gameName = [string]$cp.manual.gameName; area = [string]$cp.manual.area; length = $cp.manual.length; sha256 = $Sha256; lastWriteTimeUtcTicks = 0 }
    $source = [ordered]@{ producerRunId = $ProducerRunId; manual = $manual
        mainId = [string]$request.cavalierCold.mainId; ownerId = [string]$request.cavalierCold.ownerId; petId = [string]$request.cavalierCold.petId }
    if (Test-KmcClosingWriter $ProducerRunId) { $source['chargeTargetId'] = [string]$saved.foeId }
    return [pscustomobject]@{ path = (Join-Path $saves $manual.fileName); sha256 = $Sha256; length = $manual.length
        dllSha256 = [string]$result.dllSha256; commit = [string]$result.commit; request = $source; planName = [string]$plan.name
        pair = [ordered]@{ riderId = [string]$saved.riderId; mountId = [string]$saved.mountId; profileId = [string]$saved.profile } }
}

# The source as it was admitted and as it is read again under the lock: also the pair and the build, which are not in the request's own part.
function Assert-KmcBearBoarSameSource($Admitted, $Current) {
    foreach ($field in 'request','pair','commit','dllSha256','sha256','length','planName') {
        if ((ConvertTo-Json $Admitted.$field -Depth 6 -Compress) -cne (ConvertTo-Json $Current.$field -Depth 6 -Compress)) { throw "The save run's $field changed before locked staging." }
    }
}

# Get-KmcCavalierColdSource hands a Bear and Boar cold run here: its one producer, that producer's single completed launch in the
# current ledger (written only after its final reader passed), and the verified Manual.
function Get-KmcBearBoarColdSource([string]$LabRoot, $BudgetRecord, [string]$ProducerRunId, [string]$ExpectedSha256, [string]$ConsumerRunId) {
    $declared = Get-KmcBearBoarProducer $ConsumerRunId; if (-not $declared) { $declared = Get-KmcRecoveryInput $ConsumerRunId }
    if (-not $declared -or $ProducerRunId -cne $declared) { throw 'The Bear and Boar checkpoint does not belong to this cold attempt.' }
    $verified = Get-KmcBearBoarVerifiedManual $LabRoot $ProducerRunId $ExpectedSha256
    if (Test-KmcRecoverySave $ProducerRunId) { $BudgetRecord = Get-KmcRecoveryLedger $LabRoot $ProducerRunId }
    $selection = 'cavalier-plan/' + $verified.planName + '/launch/' + $ProducerRunId
    $field = { param($Entry, $Name) $p = $Entry.PSObject.Properties[$Name]; if ($null -eq $p) { '' } else { [string]$p.Value } }
    $entries = @(@($BudgetRecord.entries) | Where-Object { $null -ne $_ -and (& $field $_ 'kind') -ceq 'native' -and (& $field $_ 'selection') -ceq $selection })
    if ($entries.Count -ne 1 -or (& $field $entries[0] 'status') -cne 'completed') {
        throw ('The Bear and Boar producer launcher did not complete successfully in this ledger (entries ' + $entries.Count + ', status ' + $(if ($entries.Count -eq 1) { & $field $entries[0] 'status' } else { '-' }) + ').')
    }
    return $verified
}

# ---- the cold run's request

function Assert-KmcBearBoarColdRequest($Request) {
    $cold = $Request.cavalierCold; $pick = $Request.bearBoarCold
    $producer = Get-KmcBearBoarProducer ([string]$Request.runId)
    if (-not $producer -or [string]$cold.producerRunId -cne $producer) { throw 'Wrong Bear and Boar producer.' }
    if ($null -eq $pick) { throw 'The Bear and Boar cold run lacks its selection.' }
    Assert-KmcExactProperties $pick @('riderId','mountId','profileId','waitSeconds','expect','transfer','roof') 'Bear and Boar cold selection'
    $ids = @([string]$cold.mainId, [string]$cold.ownerId, [string]$cold.petId, [string]$pick.riderId, [string]$pick.mountId)
    if (@($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -ne 0 -or @($ids | Sort-Object -Unique).Count -ne 5 -or
        [string]$pick.profileId -cnotmatch '^[A-Za-z0-9._-]{1,80}$' -or -not (Test-KmcPlanInteger $pick.waitSeconds) -or $pick.waitSeconds -lt 0 -or $pick.waitSeconds -gt 120 -or
        [string]$pick.expect -cnotin @('restored','on-foot') -or [string]$pick.transfer -cnotin @('none','carry','expire','lapse') -or ([string]$pick.transfer -ceq 'lapse') -ne (Test-KmcPairsCold ([string]$Request.runId)) -or ([string]$pick.transfer -ceq 'lapse' -and [string]$pick.expect -cne 'on-foot') -or
        ([string]$pick.transfer -ceq 'carry' -and [string]$pick.expect -cne 'restored') -or ([string]$pick.transfer -ceq 'expire' -and ([string]$pick.expect -cne 'on-foot' -or $pick.waitSeconds -ne 0))) { throw 'The Bear and Boar cold selection is not five distinct identities, a profile, a wait of 0 to 120 seconds and a known outcome.' }
    if (Test-KmcClosingCold ([string]$Request.runId)) { Assert-KmcClosingColdRequest $cold $pick } elseif ($null -ne (Get-KmcPlanField $cold 'chargeTargetId')) { throw 'Only the load of a saved fight names its hostile.' }
    # The restart followed by an area change is what the dwarf's route is for.
    if ((Test-KmcDwarfHorseSave ([string]$Request.runId)) -and ([string]$pick.transfer -cne 'carry' -or [string]$pick.expect -cne 'restored')) { throw 'The dwarf''s load on the Horse carries its restored pair to another area.' }
    if ((Test-KmcRecoverySave ([string]$Request.runId)) -and ([string]$pick.expect -cne 'on-foot' -or [string]$pick.transfer -cne 'none' -or $pick.waitSeconds -ne 0 -or [string]$pick.profileId -cne $script:KmcRecoveryProfile)) { throw 'The load of a recovery save begins on foot and declares nothing else.' }
    if ($pick.roof -isnot [bool] -or $pick.roof -ne (Test-KmcRoofRun ([string]$Request.runId)) -or ($pick.roof -and [string]$pick.transfer -cne 'carry')) { throw 'Only the loading run of the roof''s own save plan, carried to another area, gets off under a roof.' }
}

# ---- the cold run's readers

# Under a roof (a slab the run puts over the pair) the rider is set down on the floor beside the mount, drawn there as well, and an ordinary walk keeps to it.
# A run that declares no roof has none, and says so by recording none.
function Assert-KmcColdRoof($Pick, $B) {
    if ($Pick.roof -ne $true) {
        if ($null -ne (Get-KmcPlanField $B 'roof') -or $null -ne (Get-KmcPlanField $B 'ground')) { throw 'A roof was put over a pair whose run declares none.' }
        # Nor does the record of the place show one: a corrected place, which only a roof causes, or one high over the ground beside the mount where the game knows no
        # walking surface (it does on a platform). A pair whose growth ran out was given no order to get off and has no such record.
        $off = Get-KmcPlanField $B 'dismount'; $place = $(if ($null -ne $off) { Get-KmcPlanField $off 'place' })
        $high = $null -ne $place -and $null -ne $place.floor -and [double]$place.found[1] - [double]$place.floor -gt 1.5 -and
            @(Get-KmcPlanField $place 'surfaces' | Where-Object { $null -ne $_ -and [Math]::Abs([double]$_ - [double]$place.found[1]) -lt [Math]::Abs([double]$_ - [double]$place.floor) }).Count -eq 0
        if ($null -ne $place -and ($place.corrected -isnot [bool] -or $place.corrected -or $high)) { throw "The rider got off under a roof, at $($place.found[1]) m over a floor at $($place.floor) m; this run declares none." }
        return
    }
    $roof = Get-KmcPlanField $B 'roof'; $place = Get-KmcPlanField $B.dismount 'place'
    if ($null -eq $roof -or $roof.forced -ne $true) { throw 'The run did not put a roof over the pair.' }
    if ($null -eq $place -or [string]$place.unit -cne [string]$B.dismount.rider) { throw 'The run does not record where its own rider was set down.' }
    if ([Math]::Abs([double]$place.found[1] - [double]$roof.top) -gt 0.05) { throw "Not exercised: the game itself proposed $($place.found[1]) m and not the roof at $($roof.top) m." }
    if ($place.corrected -ne $true) { throw 'The game proposed the roof and it was kept.' }
    $rows = @(Get-KmcPlanField $B 'ground'); if ((@($rows | ForEach-Object { [string]$_.when }) -join ',') -cne 'set down,walked') { throw 'The run does not say where the rider was set down and walked.' }
    foreach ($row in $rows) { foreach ($what in 'rider','drawn') {
        if (-not ([double]$row.$what[1] -lt [double]$roof.bottom - 1)) { throw "The rider ($what, $($row.when)) is not under the roof." }
        $off = [double]$row.$what[1] - [double]$row.surface; if (-not ([Math]::Abs($off) -le 1.5)) { throw "The rider ($what, $($row.when)) is $([Math]::Round($off, 2)) m from the floor beside its mount." }
    } }
    $off = [double]$rows[0].rider[1] - [double]$place.floor; if (-not ([Math]::Abs($off) -le 0.3)) { throw "The rider was set down $([Math]::Round($off, 2)) m from the ground that leads there from the mount." }
    $left = [Math]::Sqrt([Math]::Pow([double]$rows[1].rider[0] - [double]$rows[1].goal[0], 2) + [Math]::Pow([double]$rows[1].rider[2] - [double]$rows[1].goal[2], 2))
    if ([string]$rows[1].result -cne 'Success' -or -not ($left -le 0.6)) { throw "The rider's walk ended with $($rows[1].result), $([Math]::Round($left, 2)) m from its goal." }
    $way = [Math]::Sqrt([Math]::Pow([double]$rows[1].rider[0] - [double]$rows[0].rider[0], 2) + [Math]::Pow([double]$rows[1].rider[2] - [double]$rows[0].rider[2], 2)); if ($way -lt 1) { throw "The rider walked $([Math]::Round($way, 2)) m only." }
}

# The mounted-control owners at the finish (Test-RuntimeGameResult): the foundation owner, and the saved rider beside its
# companion, whether its pair is supported or, after a growth that ran out, refused for its size.
function Get-KmcBearBoarColdControlOwners($Holder) {
    $ids = @([string]$Holder.owner.id)
    # Of two saved pairs, the other one's rider, on foot beside its supported companion at the end.
    $other = Get-KmcPlanField $Holder.bearBoarCold 'other'; if ($null -ne $other) { $ids += [string]$other.off.state.rider.id }
    $last = $Holder.bearBoarCold.final.state
    # A stock companion the product seats keeps its rider's controls at any size: one too small leaves Mount visible, disabled and explained.
    if ($null -ne $last -and [string]$last.petOfRider -ceq [string]$last.mount.id -and
        [string]$last.mount.blueprint -cin @($script:KmcStockCompanionUnits + $(if ([string]$Holder.bearBoarCold.profileId -ceq $script:KmcRecoveryProfile) { $script:KmcRecoveryUnits.Values }))) { $ids += [string]$last.rider.id }
    if (@($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -or @($ids | Select-Object -Unique).Count -ne $ids.Count) { throw 'The Bear and Boar cold run''s control owners are not distinct native identities.' }
    $ids
}

# The process counters of the native mounted controls: a pair restored by the load costs nothing, and the one ordered Dismount is
# one shell, one binding, one request, accepted. A pair that lost its size was dismounted by no order.
function Assert-KmcBearBoarColdFinalControls($Game) {
    $cold = $Game.cavalierIsolatedCold.bearBoarCold; $last = $cold.controls
    # A recovery load rides twice, once after each rest.
    $rides = [string]$cold.profileId -ceq $script:KmcRecoveryProfile
    if (-not $rides -and $cold.dismountOrdered -isnot [bool]) { throw 'The Bear and Boar cold run did not record whether it ordered a Dismount.' }
    # A pair still mounted gets off, on again and off: three orders. A pair that came off by itself was given none.
    # Of two saved pairs the first came off by itself and the other was given its one Dismount.
    $orders = $(if ($rides) { 4 } elseif ($null -ne (Get-KmcPlanField $cold 'other')) { 1 } else { 3 * [int]$cold.dismountOrdered })
    foreach ($pair in @(@('shells',$orders,'registeredRelationshipShellCount'), @('bindings',$orders,'relationshipProcessBindingCount'), @('requests',$orders,'nativeCastRequestCount'),
            @('accepted',$orders,'dispatchAcceptedCount'), @('rejected',0,'dispatchRejectedCount'), @('refused',0,'nativeRefusalCount'))) {
        Assert-KmcPlanEqual $last.($pair[0]) $pair[1] "native control count $($pair[0])"
        if ($pair[0] -cne 'refused' -or $null -ne (Get-KmcPlanField $Game $pair[2])) { Assert-KmcPlanEqual $Game.($pair[2]) $last.($pair[0]) "final $($pair[2])" }
    }
}

# One record of the cold run (first, later): the pair's state and the plans' seat observation with its renders.
function Get-KmcBearBoarColdSeat($Record, [string]$What) {
    $rows = @($Record.seat)
    if ($rows.Count -ne 1 -or [string]$rows[0].unit -cne 'rider') { throw "$What holds no single seat row of the rider." }
    return $rows[0]
}

# The healthy seat of a restored pair: the measured back's for the stock companions, the dwarf's on the Horse for its own route.
function Assert-KmcSavedSeat($Row, [string]$What, [string]$SeatProfile) {
    if ([string]$Row.companion.blueprint -cne $script:KmcHorseUnit) {
        # A rider saved larger or smaller than by nature comes back drawn that way: 0.66 a size.
        Assert-BarebackSeated $Row $What $SeatProfile ([Math]::Pow(0.66, [int]$script:BarebackSizes[[string]$Row.riderOriginalSize] - [int]$script:BarebackSizes[[string]$Row.riderSize])); return
    }
    $Species = 'Horse'; $PetUnit = $script:KmcHorseUnit; $Profile = $SeatProfile   # read by ShortLegSeatChecks.ps1
    if ([string]$Row.rig.race -cnotlike '*Dwarf*' -or [string]$Row.riderSize -cne 'Medium' -or [string]$Row.companion.size -cne 'Large') { throw "$What seats a $($Row.riderSize) $($Row.rig.race) on a $($Row.companion.size) Horse." }
    Assert-DwarfSeated $Row $What
    foreach ($axis in 'x','y','z') { if ([Math]::Abs([Math]::Abs([double]$Row.seat.riderWorldScale.$axis) - 1) -gt 0.002) { throw "$What changed the rider's size: $($Row.seat.riderWorldScale.$axis)." } }
    # Between the two units themselves, not by what is drawn.
    if (-not ([Math]::Abs([double]$Row.riderEntityDistance - $script:KmcHorseRulesPlace.z) -le 0.01)) { throw "$What rule position is $($Row.riderEntityDistance) m from the mount's, not $($script:KmcHorseRulesPlace.z)." }
    # The place the game fights from is the declared one, the same after every mounting (docs/HORSE-RULES-POINT.md): the unit's own, and the body's that hangs there.
    $entity = Get-KmcPlanField $Row 'riderEntityFromMount'; if ($null -eq $entity) { throw "$What does not say where the game places the rider." }
    foreach ($place in $entity, $Row.seat.riderRoot) { foreach ($axis in 'x','y','z') {
        $want = $script:KmcHorseRulesPlace[$axis]; $at = Get-KmcPlanField $place $axis
        if ($null -eq $at -or $at -is [string] -or $at -is [bool] -or -not ([Math]::Abs([double]$at - $want) -le 0.01)) { throw "$What rule position is at $at m along $axis, not at the declared $want m." }
    } }
}
$script:KmcHorseRulesPlace = @{ x = 0.0; y = 1.425; z = 0.468 }
# One state of a pair on the Horse, before or after its pictures: the two units stand as far apart as declared.
function Assert-KmcSavedPlace($State, [string]$What) {
    if ($State.mounted -ne $true -or [string]$State.mount.blueprint -cne $script:KmcHorseUnit) { return }
    $flat = Get-KmcPlanField $State 'flatDistance'; $rider = Get-KmcPlanField $State.rider 'position'; $mount = Get-KmcPlanField $State.mount 'position'
    if ($null -eq $flat -or $null -eq $rider -or $null -eq $mount) { throw "$What does not say where its two units stand." }
    $along = [Math]::Sqrt([Math]::Pow([double]$rider.x - [double]$mount.x, 2) + [Math]::Pow([double]$rider.z - [double]$mount.z, 2))
    foreach ($at in [double]$flat, $along) { if (-not ([Math]::Abs($at - $script:KmcHorseRulesPlace.z) -le 0.01)) { throw "$What has the rider's unit $([Math]::Round($at, 4)) m from the mount's, not $($script:KmcHorseRulesPlace.z)." } }
    if (-not ([Math]::Abs([double]$rider.y - [double]$mount.y - $script:KmcHorseRulesPlace.y) -le 0.01)) { throw "$What has the rider's unit $([Math]::Round([double]$rider.y - [double]$mount.y, 4)) m above the mount's, not $($script:KmcHorseRulesPlace.y)." }
}
# The same place on the animal: the dwarf's hips over the Horse's measured back, within 1 cm as one distance. And the
# same place for the rules, within 1 cm: until the Horse's place was made one place, eight stored runs had it anywhere from 0.22 to 0.50 m along the
# animal, after a second mounting too, while the hips stayed within a millimetre. This check passed them then.
function Assert-KmcSavedSameSeat($First, $Second) {
    if ([string]$First.companion.blueprint -cne $script:KmcHorseUnit) { Assert-BarebackSameSeat $First $Second; return }
    $apart = 0.0
    foreach ($axis in 'x','y','z') {
        $hips = ([double]$Second.seat.hips.$axis - [double]$Second.seat.declaredSeatTop.$axis) - ([double]$First.seat.hips.$axis - [double]$First.seat.declaredSeatTop.$axis)
        $apart += $hips * $hips
    }
    $apart = [Math]::Sqrt($apart)
    if (-not ($apart -le 0.01)) { throw "The hips sit $([Math]::Round($apart, 4)) away from the first seat's, measured from the back." }
    $rule = Get-KmcRulesPlaceApart $First $Second
    Write-Host "Horse seat: hips $([Math]::Round($apart, 4)) apart, rule position $([Math]::Round($rule, 4)) apart"
}
# How far apart two looks have the rider's place for the rules, at most 1 cm: the unit's own, and the body's that hangs there.
function Get-KmcRulesPlaceApart($First, $Second) {
    $rule = 0.0
    foreach ($two in @($Second.seat.riderRoot, $First.seat.riderRoot), @($Second.riderEntityFromMount, $First.riderEntityFromMount)) {
        $rule = [Math]::Max($rule, [Math]::Sqrt((@(foreach ($axis in 'x','y','z') { [Math]::Pow([double]$two[0].$axis - [double]$two[1].$axis, 2) }) | Measure-Object -Sum).Sum))
    }
    if (-not ($rule -le 0.01)) { throw "The rider's place for the rules is $([Math]::Round($rule, 4)) m from the first seat's." }
    return $rule
}

# On foot for good: no pair is left in any state, and nothing a mounting puts on the two views.
function Assert-KmcOnFoot($State, $Row, [string]$What) {
    if ($State.mounted -ne $false -or $State.activePair -ne $false -or $null -ne $State.pairId) { throw "$What did not end with the rider on foot." }
    if ($null -eq $Row -or $Row.mounted -ne $false) { throw "$What seat row is still mounted." }
    $left = Get-KmcPlanField $State 'residue'
    if ($null -eq $left -or $left.views -ne $true -or $left.poses -ne 0 -or $left.carried -ne $false -or $left.points -ne 0 -or $left.owned -ne 0 -or $left.held -ne $false) { throw "$What left something of the mounting behind: $(ConvertTo-Json $left -Compress)" }
}
# A rider on foot beside his supported companion: his own row, the same animal, a Mount control that is ready, and the settled saddle of an animal that
# was dressed when it was loaded. No wait is measured for these saddles, so the full seat rule is not read here. A Horse and a Mammoth wear their
# own tack, and their rows say nothing of a saddle.
function Assert-KmcReadyAgain($State, $Row, $Pick, [bool]$Dressed, [string]$What) {
    if ([string]$Row.unit -cne 'rider') { throw "$What the seat row is not the rider's." }
    if ([string]$Row.companion.id -cne [string]$Pick.mountId) { throw "$What the last record shows another animal beside the rider." }
    if ([string]$State.profile -cne [string]$Pick.profileId) { throw "$What the product no longer supports the pair ('$($State.profile)', $($State.refusal))." }
    if ($Row.mountControl.visible -ne $true -or $Row.mountControl.enabled -ne $true -or [string]$Row.companion.pairProfile -cne [string]$Pick.profileId) { throw "$What the rider could not mount again." }
    $worn = Get-KmcPlanField $Row.companion 'saddle'
    if (($Dressed -or $null -ne $worn) -and ($null -eq $worn -or $worn.worn -ne $true -or $worn.settled -ne $true)) { throw "$What the companion does not wear its settled saddle." }
}
# A pair that lost its size stays refused, with the size as the reason, a Mount control that is off, and the same animal beside its rider.
function Assert-KmcRefusedForSize($State, $Row, [string]$MountId, [string]$Name) {
    if (-not [string]::IsNullOrEmpty([string]$State.profile)) { throw "The $Name pair is on foot although the product still supports it ($($State.profile))." }
    if ([string]::IsNullOrWhiteSpace([string]$State.refusal)) { throw "The product gives no reason for refusing the $Name pair." }
    if ([string]$State.refusal -cnotlike '*size*') { throw "The $Name pair is refused for another reason than its size: $($State.refusal)" }
    if ($Row.mountControl.enabled -ne $false -or $null -ne $Row.companion.pairProfile) { throw "The $Name pair is refused for its size, yet its Mount control is ready." }
    if ([string]$Row.companion.id -cne $MountId -or [string]$State.mount.id -cne $MountId) { throw "The $Name record shows another animal beside its rider." }
}
# A mounted record is of one pair: the state, the seat observed and the state after the renders name the same pair and generation.
function Assert-KmcSeatOfPair($Record, [string]$What) {
    $seen = Get-KmcPlanField (Get-KmcBearBoarColdSeat $Record $What) 'pair'
    if ($null -eq $seen -or [string]::IsNullOrEmpty([string]$Record.state.pairId)) { throw "$What does not name its pair." }
    foreach ($state in $Record.state, $Record.stateAfterRenders) {
        if ($state.mounted -ne $true -or [string]$seen.id -cne [string]$state.pairId -or [string]$seen.generation -cne [string]$state.pairGeneration) { throw "$What shows the seat of pair $($seen.id) ($($seen.generation)) beside pair $($state.pairId) ($($state.pairGeneration))." }
    }
}

# The verdict on the cold run's own evidence. Two outcomes, chosen by the run:
#  restored: after the load and after the wait the two saved units are a live mounted pair under the saved profile, the seat is the
#            family's healthy bareback seat, and the ordered Dismount put the rider on foot.
#  on-foot:  after the wait the pair is not mounted and nothing ordered that: the rider is alive, conscious and on the ground, the
#            mount is there and still its companion, the product no longer supports the pair and says why, and no load failed.
function Assert-KmcBearBoarColdEvidence($Request, $Cold, [switch]$PassThru) {
    if (Test-KmcRecoverySave ([string]$Request.runId)) { $names = Assert-KmcRecoveryColdEvidence $Request $Cold; if ($PassThru) { return ,$names }; return }
    if (Test-KmcClosingCold ([string]$Request.runId)) { return Assert-KmcClosingColdEvidence $Request $Cold -PassThru:$PassThru }
    $b = Get-KmcPlanField $Cold 'bearBoarCold'; $pick = $Request.bearBoarCold
    if ($null -eq $b) { throw 'Bear and Boar cold evidence is missing.' }
    $failures = New-Object 'System.Collections.Generic.List[string]'; $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) { try { $null = & $Body; $passed.Add($Name) } catch { $failures.Add($Name + ': ' + $_.Exception.Message) } }
    $expect = [string]$pick.expect; $two = Test-KmcPairsCold ([string]$Request.runId)
    foreach ($only in 'lapse','other','slots') { if (-not $two -and $null -ne (Get-KmcPlanField $b $only)) { throw "A load of one pair recorded what only two pairs have ($only)." } }
    Step 'identity' {
        if ($Request.scenario -cne 'bearboar-cold' -or [string]$b.producer -cne [string]$Request.cavalierCold.producerRunId -or [string]$b.expect -cne $expect -or
            [int]$b.waitSeconds -ne [int]$pick.waitSeconds -or [string]$b.riderId -cne [string]$pick.riderId -or [string]$b.mountId -cne [string]$pick.mountId -or
            [string]$b.profileId -cne [string]$pick.profileId) { throw 'The run does not echo its request.' }
        if ($b.finished -ne $true -or $b.admitted -ne $true -or $b.riderFound -ne $true -or $b.mountFound -ne $true) { throw 'The load did not find the saved rider and mount, or the run did not reach its end.' }
    }
    Step 'load' {
        foreach ($name in 'restoration','restorationAfter') {
            $r = Get-KmcPlanField $b $name
            if ($null -eq $r -or [int]$r.nativeLoadFailures -ne 0 -or -not [string]::IsNullOrEmpty([string]$r.nativeLoadFailure) -or $r.loadInFlight -ne $false) { throw "The product recorded a failed or unfinished load ($name)." }
        }
        # The save holds one pair and nobody else: its two units are given back once each and it is shown once. Of two saved pairs all four are given back and the one that still fits is shown. An arrival has counts of its own, and
        # getting off or on again restores nothing.
        foreach ($name in 'restoration','restorationLater','restorationAfter') {
            $r = Get-KmcPlanField $b $name
            if ($null -eq $r -or $r.semanticRestores -ne $(if ($two) { 4 } else { 2 }) -or $r.presentationRestores -ne 1) { throw "The product restored $($r.semanticRestores) unit(s) and showed $($r.presentationRestores) pair(s), not $(if ($two) { 4 } else { 2 }) and 1 ($name)." }
        }
        if ([double]$b.waitedGameSeconds -lt [double]$pick.waitSeconds) { throw "Only $($b.waitedGameSeconds) of $($pick.waitSeconds) game seconds passed." }
    }
    Step 'units' {
        $again = Get-KmcPlanField $b 'again'
        foreach ($name in @('first','later','final') + @(if ($null -ne $again) { 'again','last' })) {
            $record = $(if ($name -ceq 'last') { $again.final } else { Get-KmcPlanField $b $name }); $state = $record.state
            # The pair's state, the seat observed beside it and the state after the pictures are of one moment: they cannot tell two sizes or two animals.
            $seen = $(if ($name -cin @('final','last')) { $record.row } else { Get-KmcBearBoarColdSeat $record "The $name record" })
            if ([string]$state.rider.size -cne [string]$seen.riderSize -or [string]$state.mount.size -cne [string]$seen.companion.size) { throw "The $name record shows a $($state.rider.size) rider and $($state.mount.size) mount beside a seat of $($seen.riderSize) on $($seen.companion.size)." }
            if ([string]$seen.companion.id -cne [string]$pick.mountId) { throw "The $name record shows another animal beside its rider." }
            $states = @($state)
            if ($name -cnotin @('final','last')) {
                # Nothing changes while a look is drawn: seat, profile, reason, sizes and pair are those of its beginning.
                $drawn = $record.stateAfterRenders; $states += $drawn
                foreach ($same in 'mounted','activePair','pairState','pairId','pairGeneration','pairRider','pairMount','profile','refusal') { if ([string](Get-KmcPlanField $drawn $same) -cne [string](Get-KmcPlanField $state $same)) { throw "The $name record changed while it was drawn ($same)." } }
                foreach ($unit in 'rider','mount') { if ([string]$drawn.$unit.size -cne [string]$state.$unit.size) { throw "The $name record changed while it was drawn (the $unit's size)." } }
            }
            foreach ($state in $states) {
            Assert-KmcBearBoarPairRecord $state "The $name record"
            Assert-KmcSavedPlace $state "The $name record"
            if ([string]$state.rider.id -cne [string]$pick.riderId -or [string]$state.mount.id -cne [string]$pick.mountId) { throw "The $name record is not of the saved rider and mount." }
            if ($state.rider.conscious -ne $true -or $state.rider.dead -ne $false -or $state.rider.inGame -ne $true) { throw "The rider is not alive and present in the $name record." }
            if ($state.mount.dead -ne $false -or $state.mount.inGame -ne $true) { throw "The mount is not present in the $name record." }
            if ([string]$state.petOfRider -cne [string]$pick.mountId -or [string]$state.masterOfMount -cne [string]$pick.riderId) { throw "The mount is no longer the rider's companion in the $name record." }
            if ($state.inCombat -ne $false) { throw "The $name record is in combat." }
            }
        }
    }
    # The one area change, or none. A carried pair resumes once on arrival; one whose growth was forced to run out on the way is
    # retired by the arrival's own size check: no resume, no failed pair, nothing written.
    Step 'transfer' {
        $mode = [string]$pick.transfer; $t = Get-KmcPlanField $b 'transfer'
        if ([string](Get-KmcPlanField $b 'transferMode') -cne $mode) { throw 'The run does not echo its area change.' }
        if ($mode -cin 'none','lapse') { if ($null -ne $t) { throw 'An undeclared area change was recorded.' } }
        else {
            if ($null -eq $t -or [string](Get-KmcPlanField $t 'area') -cne 'fd1b6fa9f788ca24e86bd922a10da080' -or [string]$t.from -cne [string]$Request.cavalierCold.manual.area -or [string]$t.autoSave -cne 'None') { throw 'The declared area change did not arrive.' }
            if ($t.sameUnits -ne $true) { throw 'The rider or the mount is not the same unit after the area change.' }
            if ($t.suspensions -ne 1 -or $t.failedPairs -ne 0 -or $t.loads -ne 1 -or $t.writes -ne 0) { throw "The area change shows $($t.suspensions) suspension(s), $($t.failedPairs) failed pair(s), $($t.loads) load(s) and $($t.writes) write(s)." }
            $forced = Get-KmcPlanField $t 'forced'
            if ($mode -ceq 'carry') { if (([int]$t.resumes + [int]$t.retainedRestores) -ne 1 -or $t.retiredPairs -ne 0 -or $null -ne $forced) { throw "The carried pair resumed $($t.resumes) time(s) on arrival and $($t.retainedRestores) after it, $($t.retiredPairs) retired." } }
            elseif ($t.resumes -ne 0 -or $t.retiredPairs -ne 1 -or $null -eq $forced -or [string]$forced.sizeBefore -ceq [string]$forced.sizeAfter) { throw "The pair whose growth ran out on the way resumed $($t.resumes) time(s), $($t.retiredPairs) retired." }
        }
    }
    # Each look has pictures of its own, named for it.
    Step 'renders' {
        $seenShots = @{}
        foreach ($name in @('first','later') + @(if ($null -ne (Get-KmcPlanField $b 'again')) { 'again' })) {
            $shots = @((Get-KmcPlanField $b $name).shots)
            # One picture from each place of this look: five of a rider on foot, eight of a mounted one.
            $views = @('side','other','front','rear') + @(if ((Get-KmcBearBoarColdSeat (Get-KmcPlanField $b $name) "The $name record").mounted -eq $true) { 'close-side','close-other','close-front' }) + @('play')
            if ($shots.Count -ne $views.Count -or @($shots | Where-Object { $_.error -or [string]$_.file -cnotmatch '^movement-visuals/sprint5-bareback-[A-Za-z0-9-]+\.png$' -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' }).Count) { throw "The $name record holds $($shots.Count) usable renders, not $($views.Count)." }
            foreach ($shot in $shots) {
                if ([string]$shot.file -cnotlike "movement-visuals/sprint5-bareback-cold-$name-rig-rider-*") { throw "The $name record shows a picture of another look ($($shot.file))." }
                # Another name does not make another picture: neither the file nor its bytes come twice, and each was taken during its own look.
                foreach ($key in [string]$shot.file, [string]$shot.sha256) { if ($seenShots.ContainsKey($key)) { throw "The $name record shows a picture twice ($($shot.file))." }; $seenShots[$key] = $true }
                $taken = Get-KmcPlanField $shot 'frame'
                if ($null -eq $taken -or $taken -lt (Get-KmcPlanField $b $name).state.frame -or $taken -gt (Get-KmcPlanField $b $name).stateAfterRenders.frame) { throw "The $name record's picture $($shot.file) was not taken during its look." }
            }
            foreach ($view in $views) { if (@($shots | Where-Object { [string]$_.file -ceq "movement-visuals/sprint5-bareback-cold-$name-rig-rider-$view.png" }).Count -ne 1) { throw "The $name record has no picture from its place '$view'." } }
        }
    }
    Step ('outcome ' + $expect) {
        $first = $b.first.state; $later = $b.later.state; $last = $b.final.state
        Assert-KmcOnFoot $last $b.final.row 'The run'
        if ([string]$b.final.row.unit -cne 'rider') { throw 'The last seat row is not the rider''s.' }
        if ([string]$b.final.row.companion.id -cne [string]$pick.mountId) { throw 'The last seat row is beside another animal.' }
        if ($b.final.row.mountControl.visible -ne $true) { throw 'At the end the Mount control is gone.' }
        # Both outcomes begin with the saved pair restored and mounted: a pair the load itself lost is never an ended growth.
        $seated = if ($expect -ceq 'restored') { 'first','later' } elseif ($two) { @() } else { 'first' }
        foreach ($name in @($seated)) {
            $record = Get-KmcPlanField $b $name; $state = $record.state; $what = "The $name record"
            if ($state.mounted -ne $true -or [string]$state.pairRider -cne [string]$pick.riderId -or [string]$state.pairMount -cne [string]$pick.mountId) { throw "$what is not the saved pair, mounted." }
            if ([string]$state.profile -cne [string]$pick.profileId) { throw "$what is under the profile '$($state.profile)', not the saved '$($pick.profileId)'." }
            if ($record.stateAfterRenders.mounted -ne $true) { throw "$what lost its seat while it was rendered." }
            Assert-KmcSeatOfPair $record $what
            Assert-KmcSavedSeat (Get-KmcBearBoarColdSeat $record $what) $what ([string]$pick.profileId)
        }
        if ($expect -ceq 'restored') {
            if ([string]$first.pairId -cne [string]$later.pairId) { throw 'The pair changed its identity during the wait.' }
            if ($b.dismountOrdered -ne $true -or $b.dismount.dismounted -ne $true) { throw 'The mounted pair was not dismounted by the ordinary order.' }
            # Off and on again by the ordinary controls: the same two units, one new pair, the same profile and a healthy seat, then everybody on foot.
            $again = Get-KmcPlanField $b 'again'; if ($null -eq $again) { throw 'The pair did not get on again.' }
            foreach ($state in $again.state, $again.stateAfterRenders) {
                Assert-KmcBearBoarPairRecord $state 'The second mounting'
                if ($state.mounted -ne $true -or [string]$state.rider.id -cne [string]$pick.riderId -or [string]$state.mount.id -cne [string]$pick.mountId -or [string]$state.profile -cne [string]$pick.profileId) { throw 'The second mounting is not of the saved pair under its profile.' }
            }
            if ([string]$again.state.pairId -ceq [string]$first.pairId) { throw 'The second mounting reused the ended pair.' }
            $order = Get-KmcPlanField $again.mount 'pair'
            if ($null -eq $order -or [string]$order.id -cne [string]$again.state.pairId -or [string]$order.generation -cne [string]$again.state.pairGeneration -or [string]$order.rider -cne [string]$pick.riderId -or [string]$order.mount -cne [string]$pick.mountId) { throw 'The second mounting is not the pair its order made.' }
            Assert-KmcSeatOfPair $again 'The second mounting'
            Assert-KmcSavedSeat (Get-KmcBearBoarColdSeat $again 'The second mounting') 'The second mounting' ([string]$pick.profileId)
            if ($again.dismount.dismounted -ne $true) { throw 'The second mounting was not ended by the ordinary order.' }
            Assert-KmcOnFoot $again.final.state $again.final.row 'The second mounting'
            # Both ends on foot, after the first mounting and after the second: supported, ready to mount again, dressed.
            $dressed = $null -ne (Get-KmcPlanField (Get-KmcBearBoarColdSeat $b.first 'The first record').companion 'saddle')
            Assert-KmcReadyAgain $last $b.final.row $pick $dressed 'On foot after the first mounting'
            Assert-KmcReadyAgain $again.final.state $again.final.row $pick $dressed 'On foot at the end'
        }
        else {
            $foot = Get-KmcBearBoarColdSeat $b.later 'The later record'
            if (-not $two) { Assert-KmcOnFoot $later $foot 'The wait' }
            if ($b.dismountOrdered -ne $false -or $null -ne (Get-KmcPlanField $b 'again')) { throw 'A Dismount was ordered: the pair did not come off by itself.' }
            Assert-KmcRefusedForSize $later $foot ([string]$pick.mountId) 'later'
            if (-not $two) { Assert-KmcOnFoot $b.later.stateAfterRenders $foot 'The wait, drawn,' }; Assert-KmcRefusedForSize $b.later.stateAfterRenders $foot ([string]$pick.mountId) 'later, drawn,'
            Assert-KmcRefusedForSize $last $b.final.row ([string]$pick.mountId) 'final'
        }
    }
    if ($two) { Step 'two pairs' { Assert-KmcPairsColdEvidence $Request $b } }
    # Under a roof only in the run that declares one; an ordinary area change stays without.
    Step 'roof' { Assert-KmcColdRoof $pick $b }
    if ($failures.Count -ne 0) { throw ('Bear and Boar cold evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,$passed.ToArray() }
}

# The pictures on disk are the ones the run took: each file is there with the bytes the game recorded, and stands once in the game's own list of its artifacts.
function Assert-KmcBearBoarColdPictures($Cold, [string]$EvidenceRoot) {
    if ([string]$Cold.bearBoarCold.profileId -ceq $script:KmcRecoveryProfile) { return }   # a recovery load takes none
    # The load of a saved fight draws nothing: its reader refuses a record with a look.
    if (Test-KmcClosingWriter ([string]$Cold.bearBoarCold.producer)) { return }
    $b = $Cold.bearBoarCold; $list = Join-Path $EvidenceRoot 'runtime-artifacts.json'
    if (-not (Test-Path -LiteralPath $list -PathType Leaf)) { throw 'The run left no list of its artifacts.' }
    $listed = @((Read-KmcJson $list).artifacts)
    $looks = @(foreach ($name in @('first','later') + @(if ($null -ne (Get-KmcPlanField $b 'again')) { 'again' })) { ,@($name, $b.$name) }); $other = Get-KmcPlanField $b 'other'
    if ($null -ne $other) { foreach ($name in 'first','later') { $looks += ,@("other pair's $name", $other.$name) } }
    foreach ($look in $looks) { $name = $look[0]; foreach ($shot in @($look[1].shots)) {
        $entry = @($listed | Where-Object { [string]$_.relativePath -ceq [string]$shot.file })
        if ($entry.Count -ne 1 -or [string]$entry[0].kind -cne 'screenshot' -or [string]$entry[0].sha256 -cne [string]$shot.sha256) { throw "The $name record's picture $($shot.file) is not in the run's list of artifacts." }
        $path = Join-Path $EvidenceRoot ([string]$shot.file)
        if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or (Get-KmcSha256 $path) -cne [string]$shot.sha256) { throw "The $name record's picture $($shot.file) is not the one on disk." }
    } }
}

function Assert-KmcSameAnimal($Row, $At, [string]$Name) {
    foreach ($field in 'id','blueprint','originalSize','level') { if ([string](Get-KmcPlanField $Row.companion $field) -cne [string]$At.mount.$field) { throw "The $Name observation's animal has another $field than the saved one." } }
    if ([string]$Row.riderOriginalSize -cne [string]$At.rider.originalSize) { throw "The $Name observation's rider has another own size than the saved one." }
}

# A name the player gave its companion comes back with it and stays. Saves of before the names were recorded say nothing of them.
function Assert-KmcBearBoarNames($At, $Cold) {
    if ($null -eq $At.mount.PSObject.Properties['customName']) { return }
    # Every state the run recorded, the ones after the pictures and after the second mounting too.
    $states = [ordered]@{ first = $Cold.first.state; 'first, drawn' = Get-KmcPlanField $Cold.first 'stateAfterRenders'; later = $Cold.later.state; 'later, drawn' = Get-KmcPlanField $Cold.later 'stateAfterRenders'; final = $Cold.final.state }
    $again = Get-KmcPlanField $Cold 'again'
    if ($null -ne $again) { $states['again'] = $again.state; $states['again, drawn'] = $again.stateAfterRenders; $states['last'] = $again.final.state }
    foreach ($name in $states.Keys) { if ($null -eq $states[$name]) { continue }; foreach ($unit in 'rider','mount') { foreach ($field in 'name','customName') {
        $now = [string](Get-KmcPlanField $states[$name].$unit $field)
        if ($now -cne [string]$At.$unit.$field) { throw "In the $name record the $unit has the $field '$now', saved was '$($At.$unit.$field)'." }
    } } }
}

# The final reader: the cold run against the record of the save step itself (the producer's combat fixture).
function Assert-KmcBearBoarCold($Request, $Cold, $ProducerFixture) {
    if (Test-KmcRecoverySave ([string]$Request.runId)) { Assert-KmcRecoveryCold $Request $Cold $ProducerFixture; return }
    if (Test-KmcClosingCold ([string]$Request.runId)) { Assert-KmcClosingCold $Request $Cold $ProducerFixture; return }
    $b = $Cold.bearBoarCold; $pick = $Request.bearBoarCold
    $steps = @($ProducerFixture.plan.steps)
    if ($steps.Count -eq 0 -or [string]$steps[-1].do -cne 'save') { throw 'The producer''s last step is not its save.' }
    $saved = $steps[-1].result.saved; $at = $steps[-1].result.atSave
    if ([string]$saved.riderId -cne [string]$pick.riderId -or [string]$saved.mountId -cne [string]$pick.mountId -or [string]$saved.profile -cne [string]$pick.profileId -or
        [string]$saved.manual.sha256 -cne [string]$Request.cavalierCold.manual.sha256) { throw 'The cold run was not told the pair and Manual its save run recorded.' }
    $first = $b.first.state
    # Each record and the watch it belongs to: before the first order, and from there on.
    $records = @(@('first', 'spent', $first), @('first, drawn', 'spent', $b.first.stateAfterRenders), @('later', 'spent', $b.later.state), @('later, drawn', 'spent', $b.later.stateAfterRenders), @('final', 'ordered', $b.final.state))
    if ($null -ne (Get-KmcPlanField $b 'again')) { $records += @(@('again', 'ordered', $b.again.state), @('again, drawn', 'ordered', $b.again.stateAfterRenders), @('last', 'ordered', $b.again.final.state)) }
    # The two watches miss no frame: the first begins in the frame after the last one without anything given back, the second where the first ends, and it
    # lasts to the last record.
    foreach ($watch in 'spent','ordered') { $all = Get-KmcPlanField $b $watch; foreach ($name in 'from','until','gap','unrestored','missed') { if ($null -eq (Get-KmcPlanField $all $name)) { throw "The watch does not say when it looked ($watch, $name)." } } }
    if ($b.spent.unrestored -lt 0 -or $b.spent.from - $b.spent.unrestored -ne 1 -or $b.spent.missed -ne 0) { throw "The watch did not begin with the restoration: nothing restored until frame $($b.spent.unrestored), watched from $($b.spent.from), $($b.spent.missed) missed." }
    if ($b.ordered.from -lt $b.spent.until -or $b.ordered.from - $b.spent.until -gt 1 -or $b.spent.gap -gt 1 -or $b.ordered.gap -gt 1) { throw "The watch has holes: to $($b.spent.until), from $($b.ordered.from), $($b.spent.gap) and $($b.ordered.gap) frames between two looks." }
    foreach ($watch in 'spent','ordered') { foreach ($unit in 'rider','mount') { if ($b.$watch.$unit.looks -ne $b.$watch.until - $b.$watch.from + 1) { throw "The watch has holes: $($b.$watch.$unit.looks) looks at the $unit from $($b.$watch.from) to $($b.$watch.until) ($watch)." } } }
    # One after the other, as they were made; the pictures' bounds rest on it.
    for ($i = 1; $i -lt $records.Count; $i++) { if ($records[$i][2].frame -lt $records[$i - 1][2].frame) { throw "The $($records[$i][0]) record was made before the $($records[$i - 1][0]) one." } }
    # The two on foot come after the ten frames the run waits for once the pair is off again.
    for ($i = 1; $i -lt $records.Count; $i++) { if ($records[$i][0] -cin 'final','last' -and $records[$i][2].frame -lt $records[$i - 1][2].frame + 10) { throw "The $($records[$i][0]) record was made only $($records[$i][2].frame - $records[$i - 1][2].frame) frames after the one before it." } }
    foreach ($entry in $records) { if ($null -eq (Get-KmcPlanField $entry[2] 'frame') -or $entry[2].frame -lt $b.($entry[1]).from -or $entry[2].frame -gt $b.($entry[1]).until) { throw "The $($entry[0]) record was made outside its watch." } }
    # Of two saved pairs the watch begins with the first unit given back and all four are back before the first order.
    $two = Test-KmcPairsCold ([string]$Request.runId); $restored = @{ spent = 2; ordered = 2 }; if ($two) { $restored = @{ spent = $b.spent.semanticRestores; ordered = 4 }; if ($restored.spent -lt 1 -or $restored.spent -gt 4) { throw 'The watch did not begin with the restoration of the saved units.' } }
    foreach ($unit in 'rider','mount') {
        # Nothing is spent that was not spent when it was saved: neither by the load, watched from the frame after the product gave both back their state,
        # nor after it. Out of combat the game charges nobody for getting on or off (UnitActionController leaves such a unit alone), so nothing is allowed for it.
        if ($null -eq (Get-KmcPlanField $at.$unit 'reactionWait')) { throw "The save run does not say what its $unit had left." }
        $had = @($at.$unit.actions) + @($at.$unit.reactionWait)
        foreach ($watch in 'spent','ordered') {
            $all = Get-KmcPlanField $b $watch; $seen = Get-KmcPlanField $all $unit
            if ($null -eq $seen -or [string]$seen.id -cne [string]$at.$unit.id -or $all.semanticRestores -ne $restored[$watch] -or @($seen.most).Count -ne 4 -or $seen.looks -lt $(if ($watch -ceq 'spent') { 60 } else { 10 })) { throw "What the loaded $unit spent was not watched ($watch)." }
            for ($i = 0; $i -lt 4; $i++) {
                if ([double]@($seen.most)[$i] -gt [double]$had[$i] + 0.0005) { throw "The loaded $unit has less of its actions left than the saved one ($watch, $(@($seen.most) -join '/'))." }
            }
            if ($seen.reactions -lt $at.$unit.reactions) { throw "The loaded $unit lost a reaction ($watch): $($seen.reactions) of $($at.$unit.reactions)." }
        }
        # Every record of the two says no more than its watch saw, and the watch was looking in that very frame.
        foreach ($entry in $records) {
            $name = $entry[0]; $state = $entry[2]; $all = $b.($entry[1]); $seen = $all.$unit; $now = @($state.$unit.actions) + @(Get-KmcPlanField $state.$unit 'reactionWait')
            if ($now.Count -ne 4 -or $null -eq $now[3]) { throw "The $name record does not say what its $unit had left." }
            for ($i = 0; $i -lt 4; $i++) { if ([double]$now[$i] -gt [double]$had[$i] + 0.0005) { throw "The loaded $unit has less of its actions left than the saved one ($name)." }
                if ([double]$now[$i] -gt [double]@($seen.most)[$i] + 0.0005) { throw "The $name record's $unit had spent what its watch did not see." } }
            if ($state.$unit.reactions -lt $at.$unit.reactions) { throw "The loaded $unit lost a reaction ($name)." }
            if ($state.$unit.reactions -lt $seen.reactions) { throw "The $name record's $unit had lost a reaction its watch did not see." }
        }
        foreach ($field in 'id','name','blueprint','originalSize','level') {
        if ([string]$first.$unit.$field -cne [string]$at.$unit.$field) { throw "The loaded $unit's $field is not the saved one." } } }
    Assert-KmcBearBoarNames $at $b
    # A companion the Cavalier chose himself comes back from the same one feature, at the same rank and growth, and stays so in every record.
    if ([string]$Request.cavalierCold.producerRunId -clike '*-savechosen-0?') { foreach ($entry in $records) {
        $now = Get-KmcPlanField $entry[2] 'granted'; $was = Get-KmcPlanField $at 'granted'
        foreach ($field in 'feature','blueprint','id','rank','upgraded','upgradeAt') { if ($null -eq $was -or $null -eq $now -or $null -eq $was.$field -or [string]$now.$field -cne [string]$was.$field) { throw "In the $($entry[0]) record the chosen companion has another $field than the saved one." } }
    } }
    # The same two units to the end, not only at the load: what they are by nature never changes, whatever the wait or the area change did.
    $later = [ordered]@{ 'first, rendered' = $b.first.stateAfterRenders; later = $b.later.state; 'later, rendered' = $b.later.stateAfterRenders; final = $b.final.state }
    if ($null -ne (Get-KmcPlanField $b 'again')) { $later['again'] = $b.again.state; $later['again, rendered'] = $b.again.stateAfterRenders; $later['last'] = $b.again.final.state }
    foreach ($name in $later.Keys) { $state = $later[$name]; foreach ($unit in 'rider','mount') { foreach ($field in 'id','name','blueprint','originalSize','level') {
        if ([string]$state.$unit.$field -cne [string]$at.$unit.$field) { throw "The $name record's $unit has another $field than the saved one." } } } }
    # The seat the save run last observed, and each seat after the load: the same animal under the same size rule, and mounted the rider in the same place.
    $rows = @(foreach ($step in $steps) { $row = @(Get-KmcPlanField $step.result 'seat')[0]; if ($null -ne $row -and [string]$row.unit -ceq 'rider' -and $row.mounted -eq $true) { $row } })
    if ($rows.Count -eq 0) { throw 'The save run observed no mounted seat to compare the loaded one with.' }
    $kept = $rows[-1]
    if ([string]$kept.companion.id -cne [string]$at.mount.id -or [string]$kept.companion.blueprint -cne [string]$at.mount.blueprint -or [string]$kept.companion.size -cne [string]$at.mount.size) { throw 'The last seat the save run observed is not that of the saved mount at its saved size.' }
    if ((Test-KmcDwarfHorseSave ([string]$Request.runId)) -ne ([string]$at.mount.blueprint -ceq $script:KmcHorseUnit)) { throw 'The saved mount is not the animal this run is named for.' }
    # The observations beside those records show that same animal and rider: what they are by nature, not only a name.
    foreach ($entry in @('first', (Get-KmcBearBoarColdSeat $b.first 'first')), @('later', (Get-KmcBearBoarColdSeat $b.later 'later')), @('final', $b.final.row)) { $shown = $entry[1]; Assert-KmcSameAnimal $shown $at $entry[0] }
    if ($null -ne (Get-KmcPlanField $b 'again')) { Assert-KmcSameAnimal (Get-KmcBearBoarColdSeat $b.again 'again') $at 'again'; Assert-KmcSameAnimal $b.again.final.row $at 'last' }
    foreach ($name in @('first','later') + @(if ($null -ne (Get-KmcPlanField $b 'again')) { 'again' })) {
        $row = Get-KmcBearBoarColdSeat $b.$name "The $name record"
        if ([string]$row.companion.id -cne [string]$at.mount.id) { throw "The $name record's seat is on another animal." }
        if ([string]$at.mount.blueprint -ceq $script:KmcHorseUnit) { if ([string]$row.companion.blueprint -cne $script:KmcHorseUnit -or [string]$row.companion.species -cne 'Horse') { throw "The $name record's seat is not on the Horse." } }
        else { [void](Test-BarebackRule $row "The $name record" ([string]$kept.companion.species) ([string]$at.mount.blueprint) ([string]$at.rider.originalSize)) }
        if ($row.mounted -eq $true) { try { Assert-KmcSavedSameSeat $kept $row } catch { throw "The $name record against the save run: $($_.Exception.Message)" } }
        # On the Horse one place means one: the loaded seats are compared with each other too, or two that lie to either side of the saved one would pass.
        if ($row.mounted -eq $true -and [string]$row.companion.blueprint -ceq $script:KmcHorseUnit) {
            foreach ($before in @{ first = @(); later = @('first'); again = @('first','later') }[$name]) {
                $other = Get-KmcBearBoarColdSeat $b.$before "The $before record"
                if ($other.mounted -eq $true) { try { Assert-KmcSavedSameSeat $other $row } catch { throw "The $name record against the $before`: $($_.Exception.Message)" } }
            }
        }
    }
    # The game clock does not run between the write and the load.
    if ([double]$b.loadedGameSeconds -lt [double]$saved.gameSeconds - 1 -or [double]$b.loadedGameSeconds -gt [double]$saved.gameSeconds + 30) { throw "The load arrived at game second $($b.loadedGameSeconds), the save was asked at $($saved.gameSeconds)." }
    # Whatever the wait then does, the load itself gives back the saved pair: mounted, under its own identity, at its saved sizes.
    if ($at.mounted -ne $true) { throw 'The save run was not mounted: nothing to restore.' }
    if ($two) { Assert-KmcPairsCold $b $steps[-1].result $steps; if ([string]$first.rider.size -cne [string]$at.rider.size -or [string]$first.mount.size -ceq [string]$at.mount.size) { throw 'The first pair does not differ from the saved one by its mount''s size.' }; return }
    if ([string]$first.pairId -cne [string]$saved.pairId) { throw "The loaded pair is $($first.pairId), the saved one was $($saved.pairId)." }
    foreach ($unit in 'rider','mount') { if ([string]$first.$unit.size -cne [string]$at.$unit.size) { throw "The loaded $unit is $($first.$unit.size), the saved one was $($at.$unit.size)." } }
    # Printed for the record: whether the pair kept its identity across the two processes.
    Write-Host ('Bear and Boar cold: expect=' + $pick.expect + ' saved pair ' + $saved.pairId + ' (' + $saved.riderSize + ' on ' + $saved.mountSize + ', mounted=' + $saved.mounted + '); first mounted=' + $first.mounted +
        ' pair ' + $first.pairId + ' (' + $first.rider.size + ' on ' + $first.mount.size + '); later mounted=' + $b.later.state.mounted + ' (' + $b.later.state.rider.size + ' on ' + $b.later.state.mount.size + ') refusal=' + $b.later.state.refusal)
}
