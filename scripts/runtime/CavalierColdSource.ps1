. (Join-Path $PSScriptRoot 'CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'OrdinaryAttackFoundation.ps1')
# Dot-sourced by the launcher and the final reader; it sets no strict mode of its own.

# The Cavalier isolated-create evidence contract, shared by the final reader (Test-RuntimeResult.ps1) and the cold reload's producer
# admission (Get-KmcCavalierColdSource below), so a producer is admitted only by the same checks that pass a create run.
# Needs RuntimeHarness.Common.ps1 (Read-KmcJson, Get-KmcSha256).
function Assert-KmcCavalierCreateEvidence($Request, $Result, [string]$LabRoot) {
    $createEvidence = [IO.Path]::GetFullPath([string]$Request.evidenceRoot)
    $createGameResult = Join-Path $createEvidence 'runtime-game-result.json'
    if (-not (Test-Path -LiteralPath $createGameResult -PathType Leaf) -or (Get-KmcSha256 $createGameResult) -cne [string]$Result.gameResultSha256) {
        throw 'Cavalier isolated-create PASS lacks its preserved game result matching gameResultSha256.'
    }
    $createRootPath = Join-Path $createEvidence 'isolated-campaign-root.json'
    if (-not (Test-Path -LiteralPath $createRootPath -PathType Leaf)) { throw 'Cavalier isolated-create PASS lacks its isolated root inventory.' }
    $createRoot = Read-KmcJson $createRootPath
    $expectedCreateRoot = [IO.Path]::GetFullPath((Join-Path (Join-Path $LabRoot 'runtime-staging') ('persistence-' + [string]$Request.runId)))
    if ([string]$createRoot.runId -cne [string]$Request.runId -or [IO.Path]::GetFullPath([string]$createRoot.root) -cne $expectedCreateRoot) {
        throw 'Cavalier isolated-create root inventory belongs to another run or root.'
    }
    $createGame = Read-KmcJson $createGameResult
    $leaves = @($createRoot.savedGames)
    $names = @($leaves | ForEach-Object { [string]$_.name } | Sort-Object)
    $manualLeaf = @($leaves | Where-Object { [string]$_.name -ceq 'Manual_1_KMC_CAV.zks' })
    if (@($createRoot.unexpectedLeaves).Count -ne 0 -or ($names -join '|') -cne 'Auto_1.zks|Manual_1_KMC_CAV.zks' -or $manualLeaf.Count -ne 1 -or
        [string]$manualLeaf[0].sha256 -cnotmatch '^[0-9a-f]{64}$' -or [string]$manualLeaf[0].sha256 -cne [string]$createGame.cavalierIsolatedCreate.manual.sha256) {
        throw 'Cavalier isolated-create PASS does not show exactly its two declared leaves with the recorded Manual bytes.'
    }
    if (@($leaves | Where-Object { [bool]$_.directory }).Count -ne 0 -or [long]$manualLeaf[0].length -ne [long]$createGame.cavalierIsolatedCreate.manual.length -or
        [int]$createGame.saveRequestCount -ne 2 -or [int]$createGame.loadRequestCount -ne 0) {
        throw 'Cavalier isolated-create PASS does not show the recorded Manual length, two save requests and no load.'
    }
    return [pscustomobject]@{ Game = $createGame; Root = $createRoot; Manual = $manualLeaf[0]; Auto = @($leaves | Where-Object { [string]$_.name -ceq 'Auto_1.zks' })[0] }
}

# The isolated cold reload reads exactly one producer: a cavalier-isolated-create run whose launcher completed successfully (its
# workflow ledger entry, written only after the final reader passed; the PASS string in runtime-result.json is written before that
# reader), whose evidence passes the create contract above, and whose own root still holds exactly those two leaves with the
# recorded bytes, the Manual pinned by the caller. Called before admission and again under the lock before the ordinary copy.
# Needs RuntimeHarness.Common.ps1 (Read-KmcJson, Get-KmcSha256, Assert-KmcChildPath, Assert-KmcNotReparsePoint, Assert-KmcNotHardLink).
# Charge by default; -Party checks a declared party save run the same way (Sprint 03).
function Assert-KmcOwnProtection($Combined, $Mods, [string]$Scenario, [bool]$Minimal) {
    $mode = if ($Minimal) { 'base-game-only-kmc' } else { 'live-clone-plus-kmc-overlay' }
    if ($Mods.stagingMode -cne $mode -or $Combined.mode -cne 'no-save-v1' -or $Combined.startupSmokeScenario -cne $Scenario) {
        throw 'Wrong OWN transaction mode or scenario.'
    }
    foreach ($ok in $Combined.baselineImmutable,$Combined.workingRestored,$Combined.saveWriteAllowlistPassed) {
        if ($ok -isnot [bool] -or !$ok) { throw 'Incomplete OWN save protection.' }
    }
    if ($Combined.restorationErrors -isnot [array] -or $Combined.restorationErrors.Count -or
        $Combined.modsDigestBefore -cnotmatch '^[0-9a-f]{64}$' -or $Combined.saveInventoryDigestBefore -cnotmatch '^[0-9a-f]{64}$' -or
        $Mods.beforeDigest -cne $Combined.modsDigestBefore -or $Mods.restoredDigest -cne $Mods.beforeDigest -or
        $Combined.restoredModsDigest -cne $Mods.restoredDigest -or $Combined.restoredSaveInventoryDigest -cne $Combined.saveInventoryDigestBefore) {
        throw 'OWN restoration digests differ.'
    }
}

function Assert-KmcStrikeProducerIdentity($Expected,$Request,$Game,$Final,$Mods,$Combined,$Settlement,[switch]$Party,[switch]$Own,[switch]$Comparison) {
    $label=if ($Own) {'Own'} elseif ($Party) {'Party'} else {'Charge'}
    $writers=if ($Own) {@($Request.runId | Where-Object {Test-KmcOwnWriter $_})} elseif ($Party) {@('cav03-party-save-01','cav03-party-save-02')} else {Get-KmcStrikeAttempts Save}
    $scenario=if ($Own) {'cavalier-plan'} elseif ($Party) {'cavalier-party-save'} else {'cavalier-strike-save'}
    if ($Comparison) {
        if ($Own -or $Party) {throw 'Mixed producer modes.'}
        $label='Mammoth'; $scenario='cavalier-mammoth-save'; $writers=@('cav08-mammoth-save-01','cav08-mammoth-save-02','cav08-mammoth-save-03','cav08-mammoth-save-04')
    }
    $run=$Request.runId
    $token=$Request.transactionToken
    if ($token -cnotmatch '^[0-9a-f]{64}$' -or $run -cnotin $writers -or
        $Expected.packageSha256 -cnotmatch '^[0-9a-f]{64}$' -or $Expected.dllSha256 -cnotmatch '^[0-9a-f]{64}$' -or
        $Expected.commit -cnotmatch '^[0-9a-f]{40}$' -or $Expected.dllMvid -cnotmatch '^[0-9a-f-]{36}$') {throw "$label producer package identity."}
    foreach ($row in $Request,$Game,$Final) {
        if ($row.runId -cne $run -or $row.scenario -cne $scenario -or $row.transactionToken -cne $token -or
            $row.commit -cne $Expected.commit -or $row.dllSha256 -cne $Expected.dllSha256 -or $row.dllMvid -cne $Expected.dllMvid) {
            throw "$label source candidate or transaction changed."
        }
    }
    if ($Own) { Assert-KmcOwnProtection $Combined $Mods $scenario (Test-KmcOwnMinimal $run) }
    if ($Comparison) { Assert-KmcOwnProtection $Combined $Mods $scenario $false }
    foreach ($row in $Mods,$Combined) {
        if ($row.runId -cne $run -or $row.token -cne $token -or $row.phase -cne 'restored') {throw "$label producer transaction did not settle."}
    }
    if ($Mods.packageSha256 -cne $Expected.packageSha256 -or $Final.status -cne 'PASS' -or $Game.status -cne 'PASS' -or
        $Settlement.runId -cne $run -or $Combined.restoredModsDigest -cne $Combined.modsDigestBefore -or
        $Combined.restoredSaveInventoryDigest -cne $Combined.saveInventoryDigestBefore -or @($Combined.restorationErrors).Count) {throw "$label producer settlement differs."}
    foreach ($ok in $Settlement.profileRestoredAndVerified,$Final.modsRestored,$Final.saveProtectionPassed,$Combined.modsRestored,$Combined.saveProtectionPassed) {
        if ($ok -isnot [bool] -or !$ok) {throw "Unverified $label producer restoration."}
    }
}

function Assert-KmcStrikeProducerPackage($LabRoot,$Consumer,$Writer,$PackagePath,$Manifest,[switch]$Comparison) {
    $party=$Consumer -cin @(Get-KmcPartyColdAttempts)
    $own=$Consumer -cin @(Get-KmcOwnColdAttempts)
    if ($Comparison) {
        if ((Get-KmcPublicPlannedScenario $Consumer) -cne 'cavalier-mammoth-cold' -or
            $Writer -cne $Consumer.Replace('mammoth-cold','mammoth-save')) { throw 'Wrong Mammoth comparison producer.' }
    }
    elseif ($own) {if (!(Test-KmcOwnPair $Consumer $Writer)) {throw 'The own checkpoint does not belong to this cold attempt.'}}
    elseif (!$party) {Assert-KmcChargeLineage $Consumer $Writer}
    elseif (!(Test-KmcPartyPair $Consumer $Writer)) {throw 'The party checkpoint does not belong to this cold attempt.'}
    $base=Join-Path $LabRoot "runtime-evidence/$Writer"
    $mods=Read-KmcJson (Join-Path $LabRoot "runtime-state/transactions/$Writer.json")
    $combined=Read-KmcJson (Join-Path $LabRoot "runtime-state/run-transactions/$Writer.json")
    $settled=Read-KmcJson (Join-Path $base 'cavalier-profile-settled.json')
    $req=Read-KmcJson (Join-Path $base 'runtime-request.json')
    $raw=Read-KmcJson (Join-Path $base 'runtime-game-result.json')
    $final=Read-KmcJson (Join-Path $base 'runtime-result.json')
    Assert-KmcStrikeProducerIdentity $Manifest $req $raw $final $mods $combined $settled -Party:$party -Own:$own -Comparison:$Comparison
    if ($Comparison) { [void](Get-KmcComparisonInventory $base $req $raw) }
    $frozen=Join-Path $LabRoot "runtime-staging/$Writer/package.zip"
    Assert-KmcNotReparsePoint $frozen 'checkpoint producer ZIP'
    if ($mods.frozenPackage -cne $frozen -or (Get-KmcSha256 $frozen) -cne $Manifest.packageSha256 -or
        (Get-KmcSha256 $PackagePath) -cne $Manifest.packageSha256) {throw "Mismatched $(if ($own) {'Own'} elseif ($party) {'Party'} else {'Charge'}) producer package bytes."}
}

function Assert-KmcChargeLineage([string]$Consumer,[string]$Producer) {
    if (!(Test-KmcStrikePair $Consumer $Producer)) {
        throw 'The charge checkpoint does not belong to this cold attempt.'
    }
}

# The read-only foundation was produced, and its launch completed, under the Sprint 02 ledger; each later sprint has its own
# ledger (Cavalier Sprint 03, 17 December 2026). Explicit and case-sensitive: only this producer, only its declared ledger, and
# only when the current ledger holds no entry for it. The single-completed-launch rule is unchanged.
function Get-KmcCavalierProducerLedger([string]$LabRoot, [string]$ProducerRunId) {
    $declared = [ordered]@{ 'cav02-foundation-horse-01' = 'cavalier-sprint02-20261214'; 'cav08-minimal-horse-02' = 'cavalier-sprint08-20261220' }
    if (@($declared.Keys) -cnotcontains $ProducerRunId) { return $null }
    $budgetId = [string]$declared[$ProducerRunId]
    $path = Join-Path (Join-Path (Join-Path $LabRoot 'runtime-state') 'workflow-budgets') ($budgetId + '.json')
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return $null }
    $record = Get-Content -Raw -LiteralPath $path | ConvertFrom-Json
    # The lab's own ledger is the authority here (not a redirected test budget root).
    if ([string]$record.budgetId -cne $budgetId -or [int]$record.schemaVersion -ne 1) { throw 'The declared producer ledger names another budget or schema.' }
    return $record
}

# Both before admission and under lock, replay the base-only inventory and verify actual restoration.
# A Manual from an ordinary clone, including an otherwise valid OWN writer, cannot seed this comparison.
function Assert-KmcMinimalIsolation($LabRoot,$Evidence,$Request,$Game,$Final) {
    $id = [string]$Request.runId
    $token = [string]$Request.transactionToken
    $modsPath = [IO.Path]::GetFullPath((Join-Path $LabRoot "runtime-state/transactions/$id.json"))
    $mods = Read-KmcJson $modsPath
    $both = Read-KmcJson (Join-Path $LabRoot "runtime-state/run-transactions/$id.json")
    $settled = Read-KmcJson (Join-Path $Evidence 'cavalier-profile-settled.json')
    $admit = Read-KmcJson (Join-Path $Evidence 'base-game-isolation-admission.json')
    $result = Read-KmcJson (Join-Path $Evidence 'base-game-isolation-result.json')
    $job = Read-KmcJson (Join-Path $Evidence 'orchestration.json')
    $scenario = if ($id -ceq 'cav08-minimal-horse-02') { 'cavalier-isolated-create' }
        elseif ((Test-KmcOwnMinimal $id) -and (Test-KmcOwnWriter $id)) { 'cavalier-plan' }
        elseif ((Test-KmcOwnMinimal $id) -and $id -cin (Get-KmcOwnColdAttempts)) { 'cavalier-own-cold' }
        else { throw 'Unknown minimal identity.' }
    if ($Request.scenario -cne $scenario -or $token -cnotmatch '^[0-9a-f]{64}$' -or
        $admit.transactionToken -cne $token -or $job.status -cne 'PASS' -or $job.scenario -cne $Request.scenario -or
        $settled.runId -cne $id -or $job.runId -cne $id -or $job.kingmakerProcessId -le 0 -or @($Final.errors).Count) { throw 'Minimal producer identity or orchestration.' }
    foreach ($row in $Game,$Final) {
        if ($row.status -cne 'PASS' -or $row.transactionToken -cne $token -or $row.runId -cne $id -or $row.scenario -cne $Request.scenario -or
            $row.dllMvid -cne $Request.dllMvid -or $row.dllSha256 -cne $Request.dllSha256 -or $row.commit -cne $Request.commit) { throw 'Minimal producer binary or transaction.' }
    }
    foreach ($row in $admit,$result,$mods) {
        if ($row.runId -cne $id -or $row.stagingMode -cne 'base-game-only-kmc' -or $row.PSObject.Properties['retainedDependencies']) { throw 'Minimal producer mode or retained dependencies.' }
    }
    foreach ($row in $mods,$both) {
        if ($row.token -cne $token -or $row.runId -cne $id -or $row.phase -cne 'restored') { throw 'Minimal producer not restored.' }
    }
    foreach ($ok in $result.stageVerified,$result.dependenciesUnchanged,$result.processExited,$result.modsRestored,$result.saveProtectionPassed,
        $result.gameReportedPass,$result.nativeInventoryObserved,$result.nativeCompatibilityQualified,$settled.profileRestoredAndVerified,
        $both.modsRestored,$both.saveProtectionPassed,$Final.modsRestored,$Final.saveProtectionPassed) {
        if ($ok -isnot [bool] -or !$ok) { throw 'Unverified minimal producer isolation or restoration.' }
    }
    Assert-KmcOwnProtection $both $mods $scenario $true
    if (
        $admit.transactionStatePath -cne $modsPath -or $result.transactionStatePath -cne $modsPath -or $result.transactionStateSha256 -cne (Get-KmcSha256 $modsPath) -or
        $result.dependencyDigest -cnotmatch '^[0-9a-f]{64}$' -or $admit.dependencies.mode -cne 'base-game-only-kmc' -or
        $admit.dependencies.dependencyDigest -cne $result.dependencyDigest -or $mods.baseGameDependencies.dependencyDigest -cne $result.dependencyDigest) { throw 'Minimal producer digests differ.' }
    $manifest = Read-KmcJson (Join-Path $Evidence 'runtime-artifacts.json')
    if ($manifest.runId -cne $id -or $manifest.scenario -cne $scenario -or $manifest.schemaVersion -ne 1 -or
        $Game.processId -isnot [int] -or $job.kingmakerProcessId -isnot [int] -or $Game.processId -ne $job.kingmakerProcessId) {
        throw 'Minimal producer artifact manifest or process differs.'
    }
    $inventory = Read-KmcChunk7ManifestArtifact $Request $manifest 'runtime-loader-inventory.json' 'runtime-loader-inventory'
    if ($result.runtimeLoaderInventorySha256 -cne (Get-KmcSha256 (Join-Path $Evidence 'runtime-loader-inventory.json')) -or
        $inventory.observations.processId -ne $job.kingmakerProcessId) { throw 'Minimal producer inventory differs.' }
    Assert-KmcBaseGameNativeInventory $Request $inventory $admit.dependencies -LoaderProfileId $admit.runtimeLoaderProfile.id
}

function Get-KmcCavalierColdSource([string]$LabRoot, $BudgetRecord, [string]$ProducerRunId, [string]$ExpectedSha256, [switch]$SpentCheckpoint,[switch]$ChargeCheckpoint,[string]$ConsumerRunId,[switch]$PartyCheckpoint,[switch]$OwnCheckpoint) {
    # Bear and Boar cold run: the Manual of its one plan run that ended in save (scripts/runtime/BearBoarCold.ps1).
    # So does a recovery plan that begins from another's save.
    if ((Get-KmcBearBoarProducer $ConsumerRunId) -or (Get-KmcRecoveryInput $ConsumerRunId)) {
        if ($SpentCheckpoint -or $ChargeCheckpoint -or $PartyCheckpoint -or $OwnCheckpoint) { throw 'A Bear and Boar cold run reads only its own save run.' }
        return Get-KmcBearBoarColdSource $LabRoot $BudgetRecord $ProducerRunId $ExpectedSha256 $ConsumerRunId
    }
    $ordinary = Test-KmcOrdinaryRun $ConsumerRunId
    if ($ordinary -or ($ProducerRunId -ceq 'cav08-minimal-horse-02' -and !(Test-KmcCleanWriter $ConsumerRunId))) {
        if (!$ordinary -or $SpentCheckpoint -or $ChargeCheckpoint -or $PartyCheckpoint -or $OwnCheckpoint -or
            !(Test-KmcAttackFoundation $ConsumerRunId $ProducerRunId $ExpectedSha256)) { throw 'Unbound minimal Horse source.' }
        $BudgetRecord = Get-KmcCavalierProducerLedger $LabRoot $ProducerRunId
        if (!$BudgetRecord) { throw 'Missing minimal Horse ledger.' }
    }
    if ($ChargeCheckpoint) {Assert-KmcChargeLineage $ConsumerRunId $ProducerRunId}
    if ($PartyCheckpoint -and ($SpentCheckpoint -or $ChargeCheckpoint -or !(Test-KmcPartyPair $ConsumerRunId $ProducerRunId))) {throw 'The party checkpoint does not belong to this cold attempt.'}
    if ($OwnCheckpoint -and ($SpentCheckpoint -or $ChargeCheckpoint -or $PartyCheckpoint -or !(Test-KmcOwnPair $ConsumerRunId $ProducerRunId))) {throw 'The own checkpoint does not belong to this cold attempt.'}
    if ($ChargeCheckpoint -and ($SpentCheckpoint -or $ProducerRunId -cnotin (Get-KmcStrikeAttempts Save))) {throw 'Expected the dedicated charge producer.'}
    if ($SpentCheckpoint -and $ProducerRunId -cnotin @('cav02-challenge-spent-01','cav02-challenge-spent-02')) {
        throw 'The spent reload requires one of its two declared checkpoint producers.'
    }
    $scenario = if ($ChargeCheckpoint) {'cavalier-strike-save'} elseif ($PartyCheckpoint) {'cavalier-party-save'} elseif ($OwnCheckpoint) {'cavalier-plan'} elseif ($SpentCheckpoint) { 'cavalier-challenge-spent' } else { 'cavalier-isolated-create' }
    if ($ProducerRunId -cnotmatch '^[A-Za-z0-9._-]{1,120}$' -or $ProducerRunId -cmatch '^\.+$' -or $ExpectedSha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'The cold producer run id or pinned Manual hash is malformed.' }
    $evidenceParent = Join-Path $LabRoot 'runtime-evidence'
    $evidence = Assert-KmcChildPath (Join-Path $evidenceParent $ProducerRunId) $evidenceParent 'cold producer evidence'
    $producerResult = Read-KmcJson (Join-Path $evidence 'runtime-result.json')
    $producerRequest = Read-KmcJson (Join-Path $evidence 'runtime-request.json')
    $producerGamePath = Join-Path $evidence 'runtime-game-result.json'
    $producerGame = Read-KmcJson $producerGamePath
    if ([string]$producerResult.runId -cne $ProducerRunId -or [string]$producerResult.scenario -cne $scenario -or [string]$producerResult.status -cne 'PASS' -or
        [string]$producerRequest.runId -cne $ProducerRunId -or [string]$producerRequest.scenario -cne $scenario -or
        [IO.Path]::GetFullPath([string]$producerRequest.evidenceRoot) -cne [IO.Path]::GetFullPath($evidence) -or
        (Get-KmcSha256 $producerGamePath) -cne [string]$producerResult.gameResultSha256 -or [string]$producerGame.status -cne 'PASS') {
        throw 'The cold producer is not a passed Cavalier isolated-create run with its preserved game result.'
    }
    # The launcher's actual final verdict: exactly one launch entry for this producer, completed (only after its final reader passed).
    # Invoke-KingmakerRuntimeScenario uses the plan name as the second part of the batch key.
    # Test-KmcOwnPair above binds the consumer to the exact declared own-save writer.
    $producerKey = if ($OwnCheckpoint -and (Test-KmcQuietMark $ProducerRunId)) { 'cavalier-plan/peace-mark' } elseif ($OwnCheckpoint -and (Test-KmcMarkWriter $ProducerRunId)) { 'cavalier-plan/mark-save' } elseif ($OwnCheckpoint -and (Test-KmcLionWriter $ProducerRunId)) { 'cavalier-plan/lion-keep' } elseif ($OwnCheckpoint) { 'cavalier-plan/own-save' } else { $scenario + '/-' }
    $selection = $producerKey + '/launch/' + $ProducerRunId
    $field = { param($Entry, $Name) $p = $Entry.PSObject.Properties[$Name]; if ($null -eq $p) { '' } else { [string]$p.Value } }
    $entries = @(@($BudgetRecord.entries) | Where-Object { $null -ne $_ -and (& $field $_ 'kind') -ceq 'native' -and (& $field $_ 'selection') -ceq $selection })
    if ($entries.Count -eq 0) {
        $producerLedger = Get-KmcCavalierProducerLedger $LabRoot $ProducerRunId
        if ($null -ne $producerLedger) { $entries = @(@($producerLedger.entries) | Where-Object { $null -ne $_ -and (& $field $_ 'kind') -ceq 'native' -and (& $field $_ 'selection') -ceq $selection }) }
    }
    if ($entries.Count -ne 1 -or (& $field $entries[0] 'status') -cne 'completed') {
        throw ('The cold producer launcher did not complete successfully (ledger entries ' + $entries.Count + ', status ' + $(if ($entries.Count -eq 1) { & $field $entries[0] 'status' } else { '-' }) + ').')
    }
    if ($ordinary) {
        $launches = @($BudgetRecord.entries | Where-Object { $null -ne $_ -and (& $field $_ 'selection').EndsWith('/launch/' + $ProducerRunId, [StringComparison]::OrdinalIgnoreCase) })
        if ($launches.Count -ne 1 -or (& $field $entries[0] 'batchKey') -cne 'cavalier-isolated-create/-' -or
            $entries[0].launch -isnot [bool] -or !$entries[0].launch) { throw 'Ambiguous minimal Horse launch.' }
        Assert-KmcOrdinaryIsolation $LabRoot $evidence $producerRequest $producerGame $producerResult
    }
    if ($OwnCheckpoint) {
        $launches = @($BudgetRecord.entries | Where-Object { $null -ne $_ -and (& $field $_ 'selection').EndsWith('/launch/' + $ProducerRunId, [StringComparison]::OrdinalIgnoreCase) })
        if ($launches.Count -ne 1 -or (& $field $entries[0] 'batchKey') -cne $producerKey -or
            $entries[0].launch -isnot [bool] -or !$entries[0].launch) {
            throw 'The OWN writer needs one unambiguous own-save launch.'
        }
    }
    if (!$ordinary -and ($ProducerRunId -ceq 'cav08-minimal-horse-02' -or (Test-KmcOwnMinimal $ConsumerRunId))) {
        $launches = @($BudgetRecord.entries | Where-Object { $null -ne $_ -and (& $field $_ 'selection').EndsWith('/launch/' + $ProducerRunId, [StringComparison]::OrdinalIgnoreCase) })
        if ($BudgetRecord.budgetId -cne 'cavalier-sprint08-20261220' -or $launches.Count -ne 1 -or
            (& $field $entries[0] 'batchKey') -cne $producerKey -or $entries[0].launch -isnot [bool] -or !$entries[0].launch -or
            ($OwnCheckpoint -and !(Test-KmcOwnPair $ConsumerRunId $ProducerRunId)) -or
            (!$OwnCheckpoint -and (!(Test-KmcCleanWriter $ConsumerRunId) -or $ProducerRunId -cne 'cav08-minimal-horse-02'))) {
            throw 'Minimal producer needs its own unambiguous launch and declared consumer.'
        }
        Assert-KmcMinimalIsolation $LabRoot $evidence $producerRequest $producerGame $producerResult
    }
    if ($ChargeCheckpoint -or $PartyCheckpoint -or $OwnCheckpoint) {
        return Get-KmcVerifiedSpentManual $LabRoot $evidence $ProducerRunId $ExpectedSha256 $producerRequest $producerResult $producerGame -ChargeCheckpoint:$ChargeCheckpoint -PartyCheckpoint:$PartyCheckpoint -OwnCheckpoint:$OwnCheckpoint
    }
    if ($SpentCheckpoint) {
        return Get-KmcVerifiedSpentManual $LabRoot $evidence $ProducerRunId $ExpectedSha256 $producerRequest $producerResult $producerGame
    }
    $verified = Assert-KmcCavalierCreateEvidence $producerRequest $producerResult $LabRoot
    $created = $producerGame.cavalierIsolatedCreate
    if ([string]$created.manual.fileName -cne 'Manual_1_KMC_CAV.zks' -or [string]$created.manual.sha256 -cne $ExpectedSha256) { throw 'The cold producer recorded another Manual than the pinned one.' }
    $staging = Join-Path $LabRoot 'runtime-staging'
    $producerRoot = Assert-KmcChildPath (Join-Path $staging ('persistence-' + $ProducerRunId)) $staging 'cold producer root'
    $savedGames = Join-Path $producerRoot 'Saved Games'
    Assert-KmcNotReparsePoint $producerRoot 'cold producer root'
    Assert-KmcNotReparsePoint $savedGames 'cold producer Saved Games'
    $onDisk = @(Get-ChildItem -LiteralPath $savedGames -Force)
    if ((@($onDisk | ForEach-Object { $_.Name } | Sort-Object) -join '|') -cne 'Auto_1.zks|Manual_1_KMC_CAV.zks' -or @($onDisk | Where-Object { $_.PSIsContainer }).Count -ne 0) {
        throw 'The cold producer root no longer holds exactly its Auto and Manual.'
    }
    $manualPath = Join-Path $savedGames 'Manual_1_KMC_CAV.zks'
    $autoPath = Join-Path $savedGames 'Auto_1.zks'
    foreach ($leaf in @($manualPath, $autoPath)) { Assert-KmcNotReparsePoint $leaf 'cold producer leaf'; Assert-KmcNotHardLink $leaf 'cold producer leaf' }
    $manualLength = (Get-Item -LiteralPath $manualPath).Length
    if ((Get-KmcSha256 $manualPath) -cne $ExpectedSha256 -or $manualLength -ne [long]$verified.Manual.length -or
        (Get-KmcSha256 $autoPath) -cne [string]$verified.Auto.sha256 -or (Get-Item -LiteralPath $autoPath).Length -ne [long]$verified.Auto.length) {
        throw 'The cold producer leaves differ from the pin or its recorded inventory.'
    }
    return [pscustomobject]@{path=$manualPath;sha256=$ExpectedSha256;length=$manualLength;dllSha256=[string]$producerResult.dllSha256;commit=[string]$producerResult.commit
        request=[ordered]@{producerRunId=$ProducerRunId;manual=[ordered]@{internalName='KMC_CAV';fileName='Manual_1_KMC_CAV.zks';sha256=$ExpectedSha256
            length=$manualLength;lastWriteTimeUtcTicks=0;gameId=[string]$created.manual.gameId;gameName=[string]$created.manual.gameName;area=[string]$created.manual.area}
            mainId=[string]$created.world.mainActor;ownerId=[string]$created.owner.id;petId=[string]$created.pet.id}}
}

# The combat fixture consumes the independently verified L1 Manual. Ordinary cold still requires
# producer and consumer to have identical candidates. All underlying producer checks run in both cases.
function Assert-KmcCavalierCombatProducer($Source,[string]$ConsumerRunId) {
    # Its producer was read as a whole, ledger, transaction and bytes included (Get-KmcBearBoarColdSource); here only that it is the declared one.
    if (Get-KmcRecoveryInput $ConsumerRunId) {
        if (!(Test-KmcPlanFoundation $ConsumerRunId $Source.request.producerRunId $Source.request.manual.sha256) -or $Source.request.manual.fileName -cne (Get-KmcPlanInputLeaf $ConsumerRunId)) { throw 'A retraining over a save needs that save.' }
        return
    }
    if ((Test-KmcCleanWriter $ConsumerRunId) -or (Test-KmcOrdinaryRun $ConsumerRunId)) {
        if (!(Test-KmcPlanFoundation $ConsumerRunId $Source.request.producerRunId $Source.request.manual.sha256) -or
            $Source.commit -cne '302944728be2744634a68f67e3fcc4afd9a7b340' -or
            $Source.dllSha256 -cne '5bd1e8628e7803b86d8382b749a7946d775298153ae84b63d5a76e75ba9ccd3a') { throw 'Minimal combat fixture needs the exact clean foundation.' }
        return
    }
    if ($Source.request.producerRunId -cne 'cav02-foundation-horse-01' -or
        $Source.commit -cne '0dd0aeef1c36f1365c45e8652aad9ab119386076' -or
        $Source.dllSha256 -cne 'f17b756b4acc1693ba3724d1fd2de0155ce9d3ecf8e0b1d52a08238d02abea0f' -or
        $Source.request.manual.sha256 -cne 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba') {
        throw 'The combat fixture needs the exact verified Cavalier foundation producer.'
    }
}

# Called after the ordinary result/ledger/raw-hash checks. Recheck both leaves and the producer's
# native before/after samples before passing an ordinary copy to a fresh, read-only process.
function Get-KmcVerifiedSpentManual($LabRoot,$Evidence,$RunId,$Sha256,$Request,$Result,$Game,[switch]$ChargeCheckpoint,[switch]$PartyCheckpoint,[switch]$OwnCheckpoint) {
    $valid=if ($OwnCheckpoint) {
        $Request.scenario -ceq 'cavalier-plan' -and (Test-KmcOwnWriter $RunId)
    } elseif ($PartyCheckpoint) {
        $Request.scenario -ceq 'cavalier-party-save' -and $RunId -cin @('cav03-party-save-01','cav03-party-save-02')
    } elseif ($ChargeCheckpoint) {
        $Request.scenario -ceq 'cavalier-strike-save' -and $RunId -cin (Get-KmcStrikeAttempts Save)
    } else {
        $Request.scenario -ceq 'cavalier-challenge-spent' -and $RunId -cin @('cav02-challenge-spent-01','cav02-challenge-spent-02')
    }
    if (!$valid -or $Request.runId -cne $RunId -or $Result.runId -cne $RunId -or
        $Result.scenario -cne $Request.scenario -or
        $Game.status -cne 'PASS' -or $Result.status -cne 'PASS' -or $Game.commit -cne $Request.commit -or $Game.dllSha256 -cne $Request.dllSha256 -or
        $Result.commit -cne $Request.commit -or $Result.dllSha256 -cne $Request.dllSha256 -or
        $Game.runId -cne $RunId -or $Game.scenario -cne $Request.scenario -or $Result.saveProtectionPassed -ne $true -or
        $Game.saveRequestCount -ne 1 -or $Game.loadRequestCount -ne 1 -or @($Result.errors).Count) { throw 'Checkpoint producer identity or native counts differ.' }
    if ($PartyCheckpoint) { Assert-KmcCavalierPartySaveEvidence $Request $Game.cavalierIsolatedCold } elseif ($OwnCheckpoint) { Assert-KmcCavalierPlanEvidence $Request $Game.cavalierIsolatedCold } else { Assert-KmcCavalierCombatFixtureEvidence $Request $Game.cavalierIsolatedCold }
    $cp=$Game.cavalierIsolatedCold.combatFixture.checkpoint
    if ($cp.manual.sha256 -cne $Sha256) { throw 'Checkpoint producer did not commit the pinned Manual.' }
    $staging=Join-Path $LabRoot 'runtime-staging'
    $root=Assert-KmcChildPath (Join-Path $staging ('persistence-'+$RunId)) $staging 'spent checkpoint producer root'
    $saves=Join-Path $root 'Saved Games'
    foreach ($dir in @($staging,$root,$saves)) { Assert-KmcNotReparsePoint $dir 'spent checkpoint directory' }
    $inventory=Read-KmcJson (Join-Path $Evidence 'isolated-campaign-root.json')
    $disk=@(Get-ChildItem -LiteralPath $saves -Force)
    if ($inventory.root -cne $root -or $inventory.runId -cne $RunId -or @($inventory.unexpectedLeaves).Count -ne 0 -or
        @($inventory.savedGames).Count -ne 2 -or $disk.Count -ne 2) { throw 'Checkpoint producer root or leaf count differs.' }
    foreach ($descriptor in @($Request.cavalierCold.manual,$cp.manual)) {
        $rows=@($inventory.savedGames | Where-Object name -ceq $descriptor.fileName)
        $files=@($disk | Where-Object Name -ceq $descriptor.fileName)
        if ($rows.Count -ne 1 -or $files.Count -ne 1 -or $rows[0].directory -ne $false -or $files[0].PSIsContainer -or
            $rows[0].length -ne $descriptor.length -or $files[0].Length -ne $descriptor.length -or $rows[0].sha256 -cne $descriptor.sha256) {
            throw 'Checkpoint producer leaf inventory differs from the native source or output.'
        }
        Assert-KmcNotReparsePoint $files[0].FullName 'spent checkpoint archive'
        Assert-KmcNotHardLink $files[0].FullName 'spent checkpoint archive'
        if ((Get-KmcSha256 $files[0].FullName) -cne $descriptor.sha256) { throw 'Checkpoint producer archive bytes changed.' }
    }
    $manual = [ordered]@{fileName=$cp.manual.fileName;internalName=$cp.manual.internalName;gameId=$cp.manual.gameId;
        gameName=$cp.manual.gameName;area=$cp.manual.area;length=$cp.manual.length;sha256=$Sha256;lastWriteTimeUtcTicks=0}
    $source=[ordered]@{producerRunId=$RunId;manual=$manual;
        mainId=$Request.cavalierCold.mainId;ownerId=$Request.cavalierCold.ownerId;petId=$Request.cavalierCold.petId}
    if ($ChargeCheckpoint -or $PartyCheckpoint -or $OwnCheckpoint) { $source.chargeTargetId=$Game.cavalierIsolatedCold.combatFixture.foe.id }
    return [pscustomobject]@{path=(Join-Path $saves $manual.fileName);sha256=$Sha256;length=$manual.length;
        dllSha256=$Result.dllSha256;commit=$Result.commit;request=$source}
}
