# Four reviewed disposable attempts, and the Bear and Boar plans (since the other stock companions became mounts, theirs too, under the same family name)' base-game attempts (cav08-plan-bearboar-*: the stock
# companions at their own sizes, without a mod that changes them; their cav07 attempts use the full profile instead). The two
# dwarf seat plans are split the same way: cav08-plan-dwarf-* with Mounted Combat alone, cav07-plan-dwarf-* with the machine's own mods.
# The rides in turns too: cav08-plan-turnwalk-alone-* and -controls-* with Mounted Combat alone, cav08-plan-turnwalk-tabletop-* beside one other mod (Get-KmcBesideMod).
# And the Druid and the Ranger who take the Smilodon from the game's own lists: with Call of the Wild the Ranger's list has none, so only the Druid's plan has cav07 attempts too.
# A fight that a scene ends and starts again: cav08-plan-restart-tb-* with Mounted Combat alone.
# No other plan or profile inherits this selection.
# The recorded windows of the performance comparison (plans frames-*) share it too: Mounted Combat alone. Only frames-stack has a second side, cav07-plan-frames-stack-*:
# the machine's whole mod list, on the same minimal campaign, so that both sides begin from one save. It is no ordinary control, and base-game staging refuses it.
# What the launcher leaves behind a recorded run when everything about it has passed, its own final readers included.
$script:KmcFrameReceipt = 'cavalier-frames-finished.json'
function Test-KmcFrameRun([string]$Id) { return $Id -cmatch '^(cav08-plan-frames-(idle-0[1-4]|(foot|mounted|fight)-0[1-8]|stack-0[1-6])|cav07-plan-frames-stack-0[1-6])$' }
function Test-KmcFullStackRun([string]$Id) { return $Id -cmatch '^cav07-plan-frames-stack-0[1-6]$' }
# Every run that loads the minimal Horse campaign without being its clean writer.
function Test-KmcMinimalSource([string]$Id) { return (Test-KmcOrdinaryRun $Id) -or (Test-KmcFullStackRun $Id) }
# What a loaded run has to show of the bond's copied pet benefits: what the source of its campaign had before its save, unchanged. Beside the whole mod list the minimal
# campaign cannot do that. It was made without other mods and has none; with them the mount's selection shares one feature with the pet, as it did in the campaign
# that was made beside them. So that side has to begin with none and show exactly the one row that this campaign's source recorded (cav02-foundation-horse-01).
$script:KmcFullStackBenefits = '[{"fact":"CavalierMountSelection","feature":"ShareFavoredEnemyPet","featureGuid":"cd7b831693c0f3947b019321c0510915","claimsPet":true,"claimCount":1,"petHolds":true,"petRank":1,"petSource":null,"petEarns":false,"nativeGrants":false}]'
function Assert-KmcReloadedBenefits([string]$Id, $Before, $After) {
    $said = 'Cavalier isolated-cold PASS does not reload the bond pet benefits and claims the producer observed before its save.'
    if ($null -eq $Before -or $null -eq $After) { throw $said }
    $had = ConvertTo-Json -InputObject @($Before.Value) -Depth 6 -Compress; $has = ConvertTo-Json -InputObject @($After.Value) -Depth 6 -Compress
    if (Test-KmcFullStackRun $Id) { if ($had -cne '[]' -or $has -cne $script:KmcFullStackBenefits) { throw 'The minimal campaign beside the whole mod list does not show exactly the one shared pet benefit.' } }
    elseif ($had -cne $has) { throw $said }
}
function Test-KmcOrdinaryRun([string]$Id) {
    return ((Test-KmcFrameRun $Id) -and -not (Test-KmcFullStackRun $Id)) -or $Id -cin @('cav08-plan-ordinary-tb-01','cav08-plan-ordinary-tb-02','cav08-plan-ordinary-rt-01','cav08-plan-ordinary-rt-02') -or
        $Id -cmatch '^cav08-plan-(bearboar-(bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)(-[a-z]+)?|dwarf-(horse(-save)?|mammoth)|taken-(druid|ranger)-smilodon|chosen-[a-z]+|turnwalk-(alone|tabletop|controls)|world-use|restart-tb)-0[1-4]$'
}
# The one other installed mod that a run keeps beside Mounted Combat, or nothing. It is staged from the run's own verified copy of the live Mods folder, as
# a retained dependency: never installed, and put away with everything else at the end.
function Get-KmcBesideMod([string]$Id) { if ($Id -cmatch '^cav08-plan-turnwalk-tabletop-0[1-4]$') { return 'KingmakerGunslinger' }; return '' }
function New-KmcBesideDependency([string]$Id, [string]$LiveMods, [string]$StagingRoot) {
    $mod = Get-KmcBesideMod $Id
    if (!$mod) { throw "The run $Id declares no other mod beside Mounted Combat." }
    $live = Join-Path $LiveMods $mod
    if (!(Test-Path -LiteralPath $live -PathType Container)) { throw "The run $Id needs the installed mod $mod, which this PC does not have." }
    Assert-KmcNotReparsePoint $live 'mod beside Mounted Combat'
    $manifest = Get-KmcRetainedDependencyManifest $live   # refuses an unsafe tree before anything in it is read
    $meta = Read-KmcJson (Join-Path $live 'Info.json')
    $dll = if ($null -ne $meta.PSObject.Properties['AssemblyName']) { [string]$meta.AssemblyName } else { "$mod.dll" }
    if ([string]$meta.Id -cne $mod -or $dll -cnotmatch '^[A-Za-z0-9._-]{1,120}\.dll$') { throw "The installed mod $mod does not name itself and its assembly." }
    return [pscustomobject][ordered]@{ id = $mod; version = [string]$meta.Version; sourceRunId = $Id; sourcePath = (Join-Path (Join-Path $StagingRoot $Id) "Mods-live-clone\$mod"); dllName = $dll
        dllSha256 = (Get-KmcSha256 (Join-Path $live $dll)); digest = [string]$manifest.digest; fileCount = [int]$manifest.fileCount; excludedCacheFiles = @($manifest.excludedCacheFiles) }
}
function Test-KmcOrdinaryProfile([string]$Id, [string]$Scenario, [bool]$BaseOnly, [bool]$Retained) {
    # A Bear and Boar cold run of a base-game save run keeps that run's minimal profile.
    if (($Id -clike 'cav08-bearboar-cold-*' -or $Id -clike 'cav08-dwarfhorse-cold-*') -and (Get-KmcBearBoarProducer $Id)) {
        if ($Scenario -cne 'bearboar-cold' -or !$BaseOnly -or $Retained) { throw 'Ordinary controls require their minimal Horse profile alone.' }
        return $true
    }
    if ((Test-KmcFullStackRun $Id) -and ($Scenario -cne 'cavalier-plan' -or $BaseOnly -or $Retained)) { throw 'A recorded window beside the whole mod list takes the installed mods as they are, and no selection.' }
    if (!(Test-KmcOrdinaryRun $Id)) { return $false }
    if ($Scenario -cne 'cavalier-plan' -or !$BaseOnly -or $Retained) { throw 'Ordinary controls require their minimal Horse profile alone.' }
    return $true
}
function Test-KmcAttackFoundation([string]$Id, [string]$Producer, [string]$Sha) {
    if (Test-KmcMinimalSource $Id) {
        return $Producer -ceq 'cav08-minimal-horse-02' -and $Sha -ceq '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'
    }
    return $Producer -ceq 'cav02-foundation-horse-01' -and $Sha -ceq 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
}

# Bear and Boar save and reload (scripts/runtime/BearBoarCold.ps1): a plan named bearboar-<animal>-save... ends in the one step save and
# writes one guarded Manual; each cold run loads the Manual of exactly its one plan run (the same number; a letter b to d names a
# further load of the same Manual). The product keeps the same two patterns (RuntimeProtocol.cs: BearBoarWriter, BearBoarProducer).
# A dwarf on the Horse takes the same route under its own names (0.2.30 follow-up): plan dwarf-horse-save, runs cav08-dwarfhorse-cold-*, its own
# Manual. A run's name alone says which Manual is its own.
$script:KmcBearBoarSavePlanPattern = '^(bearboar-(bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)-save[a-z]*|dwarf-horse-save)$'
function Test-KmcDwarfHorseSave([string]$RunId) { return $RunId -cmatch '^cav08-(plan-dwarf-horse-save-0[1-4]|dwarfhorse-cold-0[1-4][b-d]?)$' }
function Get-KmcPlanSaveName([string]$RunId) { if (Test-KmcDwarfHorseSave $RunId) { return 'KMC_DWARFHORSE' }; return 'KMC_BEARBOAR' }
function Get-KmcPlanSaveLeaf([string]$RunId) { return 'Manual_2_' + (Get-KmcPlanSaveName $RunId) + '.zks' }
function Test-KmcBearBoarWriter([string]$RunId) { return $RunId -cmatch '^(cav0[78]-plan-bearboar-(bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)-save[a-z]*|cav08-plan-dwarf-horse-save)-0[1-4]$' }
function Get-KmcBearBoarProducer([string]$RunId) {
    if ($RunId -cmatch '^(cav0[78])-bearboar-cold-((bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)-save[a-z]*-0[1-4])[b-d]?$') { return $Matches[1] + '-plan-bearboar-' + $Matches[2] }
    if ($RunId -cmatch '^cav08-dwarfhorse-cold-(0[1-4])[b-d]?$') { return 'cav08-plan-dwarf-horse-save-' + $Matches[1] }
    return $null
}
# The one loading run that puts a roof over its pair is the one whose save plan is named for it (bearboar-bear-saveroof). An ordinary area change has none.
function Test-KmcRoofRun([string]$RunId) { return [string](Get-KmcBearBoarProducer $RunId) -clike '*-saveroof-*' }

# Same producer checks as the isolated minimal Horse workflow (f4ae53ad).
# This reader consumes only the creation receipt. There is no writer route.
function Assert-KmcOrdinaryIsolation($LabRoot,$Evidence,$Request,$Game,$Final) {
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
        else { throw 'Unknown minimal producer.' }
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
    $Combined = $both
    $mode = 'base-game-only-kmc'
    if ($Mods.stagingMode -cne $mode -or $Combined.mode -cne 'no-save-v1' -or $Combined.startupSmokeScenario -cne $Scenario) {
        throw 'Wrong minimal Horse transaction mode or scenario.'
    }
    foreach ($ok in $Combined.baselineImmutable,$Combined.workingRestored,$Combined.saveWriteAllowlistPassed) {
        if ($ok -isnot [bool] -or !$ok) { throw 'Incomplete minimal Horse save protection.' }
    }
    if ($Combined.restorationErrors -isnot [array] -or $Combined.restorationErrors.Count -or
        $Combined.modsDigestBefore -cnotmatch '^[0-9a-f]{64}$' -or $Combined.saveInventoryDigestBefore -cnotmatch '^[0-9a-f]{64}$' -or
        $Mods.beforeDigest -cne $Combined.modsDigestBefore -or $Mods.restoredDigest -cne $Mods.beforeDigest -or
        $Combined.restoredModsDigest -cne $Mods.restoredDigest -or $Combined.restoredSaveInventoryDigest -cne $Combined.saveInventoryDigestBefore) {
        throw 'minimal Horse restoration digests differ.'
    }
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
