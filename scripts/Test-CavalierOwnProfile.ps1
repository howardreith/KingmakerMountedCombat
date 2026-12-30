[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Routing and replay of synthetic receipts only. No transaction, native evidence or save writes.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierColdSource.ps1')
$script:passed = 0
function Confirm-Condition([bool]$Success,[string]$Label) {
    if (!$Success) { throw "FAIL $Label" }
    $script:passed++
    Write-Output "    PASS $Label"
}
function Deny-Example([scriptblock]$Block,[string]$Pattern) {
    $failure = ''
    try { $null = & $Block } catch { $failure = $_.Exception.Message }
    Confirm-Condition ($failure -clike ('*' + $Pattern + '*')) "required '$Pattern', observed '$failure'"
}
$writer = 'cav08-plan-own-save-03'
$clean = 'cav08-minimal-horse-02'
$pin = '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'
$ordinary = 'cav02-foundation-horse-01'
$old = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
foreach ($id in $writer,'cav08-own-cold-05','cav08-own-cold-06','cav08-plan-own-save-05','cav08-own-cold-09','cav08-own-cold-10') {
    $scenario = Get-KmcCavalierPlannedScenario $id
    Confirm-Condition (Test-KmcOwnProfile $scenario $id $true $false) "$id minimal"
    Deny-Example { Test-KmcOwnProfile $scenario $id $false $false } 'Minimal OWN'
    Deny-Example { Test-KmcOwnProfile $scenario $id $true $true } 'Minimal OWN'
    Deny-Example { Test-KmcOwnProfile 'cavalier-isolated-create' $id $true $false } 'Minimal OWN'
}
foreach ($id in 'cav08-plan-own-save-01','cav08-plan-own-save-02','cav08-plan-own-save-04','cav08-own-cold-04','cav08-own-cold-07','CAV08-PLAN-OWN-SAVE-03','cav06-plan-paw-base-02') {
    Confirm-Condition (!(Test-KmcOwnProfile 'cavalier-plan' $id $true $false) -and !(Test-KmcPlanFoundation $id $clean $pin)) "no minimal routing for $id"
}
foreach ($id in @(Get-KmcOwnColdAttempts)) {
    $suffix = [int]$id.Substring($id.Length - 2)
    $paid = $id -clike 'cav08-mark-cold-*'
    $quiet = $id -clike 'cav08-peace-cold-*'
    foreach ($i in 1..2) {
        Confirm-Condition ((Test-KmcOwnPair $id ('cav08-plan-peace-mark-{0:00}' -f $i)) -eq ($quiet -and $suffix -eq $i)) "$id peace pairing $i"
    }
    Confirm-Condition ((Test-KmcQuietMark $id) -eq $quiet) "$id is quiet only by its own name"
    foreach ($i in 1..4) {
        Confirm-Condition ((Test-KmcOwnPair $id ('cav08-plan-mark-save-{0:00}' -f $i)) -eq ($paid -and $suffix -eq $i)) "$id paid encounter pairing $i"
    }
    $expected = if ($id -clike 'cav08-lion-cold-*') { 0 } elseif ($suffix -in 33,34) { 17 } elseif ($suffix -in 31,32) { 16 } elseif ($suffix -in 29,30) { 15 } elseif ($suffix -in 27,28) { 14 } elseif ($suffix -in 25,26) { 13 } elseif ($suffix -in 23,24) { 12 } elseif ($suffix -in 21,22) { 11 } elseif ($suffix -in 19,20) { 10 } elseif ($suffix -gt 8) { 5 } elseif ($suffix -gt 6) { 4 } elseif ($suffix -gt 4) { 3 } elseif ($suffix % 2) { 1 } else { 2 }
    if ($paid -or $quiet) { $expected = -1 }
    if ($id -cmatch '^cav08-transfer-cold-0[12]\z') { $expected = if ($suffix -eq 1) { 15 } else { 17 } }
    Confirm-Condition ((Test-KmcBoundProducerRun $id) -and ((Test-KmcOwnTurns $id) -eq ($expected -gt 0 -and $suffix -in 3,4,6,8,10,20,22,24,26,28,30,32,34))) "$id package and mode"
    foreach ($i in 1..17) {
        Confirm-Condition ((Test-KmcOwnPair $id ('cav08-plan-own-save-{0:00}' -f $i)) -eq ($i -eq $expected)) "$id pairing with writer $i"
    }
    foreach ($i in 1..11) { Confirm-Condition ((Test-KmcOwnPair $id ('cav08-plan-lion-keep-{0:00}' -f $i)) -eq ($expected -eq 0 -and $suffix -eq $i)) "$id Lion pairing $i" }
    $minimal = if ($expected) { $expected -in 3,5,10,12,14,16 } else { $suffix -in 1,4,6,8,10 }
    Confirm-Condition ((Test-KmcOwnMinimal $id) -eq $minimal) "$id loader profile"
}
Confirm-Condition ((Test-KmcPlanFoundation $writer $clean $pin) -and (Test-KmcPlanFoundation 'cav08-plan-own-save-02' $ordinary $old)) 'two distinct foundations'
foreach ($pair in @(@($ordinary,$pin),@($clean,$old),@($ordinary,$old),@($clean,('f' * 64)))) {
    Confirm-Condition (!(Test-KmcPlanFoundation $writer $pair[0] $pair[1])) "refuse mix $($pair[0]) $($pair[1])"
}
$producer = [pscustomobject]@{ request = @{producerRunId=$clean; manual=@{sha256=$pin}};commit='302944728be2744634a68f67e3fcc4afd9a7b340';dllSha256='5bd1e8628e7803b86d8382b749a7946d775298153ae84b63d5a76e75ba9ccd3a' }
Assert-KmcCavalierCombatProducer $producer $writer
Deny-Example { Assert-KmcCavalierCombatProducer $producer 'cav08-plan-own-save-02' } 'exact verified'
Deny-Example { $producer.dllSha256='b' * 64; Assert-KmcCavalierCombatProducer $producer $writer } 'exact clean'

# Exercise receipt validation apart from the existing loader inventory validator.
function Get-KmcSha256($Path) { return ('4' * 64) }
function Read-KmcChunk7ManifestArtifact($Request,$Manifest,$Leaf,$Kind) {
    if ($Leaf -cne 'runtime-loader-inventory.json' -or $Kind -cne 'runtime-loader-inventory') { throw 'inventory call' }
    return $sample
}
function Assert-KmcBaseGameNativeInventory($Request,$Artifact,$Dependencies,$LoaderProfileId) {
    if ($LoaderProfileId -cne 'verified' -or $Artifact -ne $sample -or $Dependencies -ne $admit.dependencies) { throw 'wrong loader' }
    $script:replayed++
}
function Invoke-ReceiptExample([scriptblock]$Change) {
    $fake = [IO.Path]::GetFullPath($PSScriptRoot)
    $mockTransaction = [IO.Path]::GetFullPath((Join-Path $fake "runtime-state/transactions/$clean.json"))
    $d = '4' * 64
    $identity = @{runId=$clean;transactionToken=$d;scenario='cavalier-isolated-create';dllMvid='id';dllSha256=$d;commit='c' * 40}
    $job = $identity + @{status='PASS';kingmakerProcessId=13;processId=13}
    $final = $identity + @{status='PASS';errors=@();modsRestored=$true;saveProtectionPassed=$true}
    $sample = @{observations=@{processId=13}}
    $mode = @{runId=$clean;stagingMode='base-game-only-kmc'}
    $deps = @{dependencyDigest=$d;mode=$mode.stagingMode}
    $admit = [pscustomobject]($mode + @{transactionToken=$d;transactionStatePath=$mockTransaction;dependencies=$deps;runtimeLoaderProfile=@{id='verified'}})
    $result = [pscustomobject]($mode + @{stageVerified=$true;dependenciesUnchanged=$true;processExited=$true;modsRestored=$true;saveProtectionPassed=$true;gameReportedPass=$true;nativeInventoryObserved=$true;nativeCompatibilityQualified=$true;transactionStatePath=$mockTransaction;transactionStateSha256=$d;dependencyDigest=$d;runtimeLoaderInventorySha256=$d})
    $mods = [pscustomobject]($mode + @{beforeDigest=$d;restoredDigest=$d;token=$d;phase='restored';baseGameDependencies=$deps})
    $both = @{mode='no-save-v1'; baselineImmutable=$true; workingRestored=$true; saveWriteAllowlistPassed=$true; startupSmokeScenario='cavalier-isolated-create';runId=$clean;token=$d;phase='restored';restorationErrors=@();modsDigestBefore=$d;restoredModsDigest=$d;saveInventoryDigestBefore=$d;restoredSaveInventoryDigest=$d;modsRestored=$true;saveProtectionPassed=$true}
    $profile = @{runId=$clean;profileRestoredAndVerified=$true}
    $receipts = @{'cavalier-profile-settled.json'=$profile;'base-game-isolation-admission.json'=$admit;'base-game-isolation-result.json'=$result;'orchestration.json'=$job}
    $receipts['runtime-artifacts.json'] = $identity + @{schemaVersion=1}
    function Read-KmcJson($Path) {
        if ($Path -ceq $mockTransaction) { return $mods }
        if ($Path -like '*run-transactions*') { return $both }
        return $receipts[(Split-Path -Leaf $Path)]
    }
    & $Change
    Assert-KmcMinimalIsolation $fake $fake $identity $job $final
}
$script:replayed = 0
Invoke-ReceiptExample {}
Confirm-Condition ($script:replayed -eq 1) 'loader replay required'
Deny-Example { Invoke-ReceiptExample { $admit.stagingMode='live-clone-plus-kmc-overlay' } } 'mode'
Deny-Example { Invoke-ReceiptExample { $admit | Add-Member -NotePropertyName retainedDependencies -NotePropertyValue @('extra') } } 'retained dependencies'
Deny-Example { Invoke-ReceiptExample { $result.nativeCompatibilityQualified=$false } } 'Unverified'
Deny-Example { Invoke-ReceiptExample { $profile.profileRestoredAndVerified='true' } } 'Unverified'
foreach ($key in 'baselineImmutable','workingRestored','saveWriteAllowlistPassed') {
    foreach ($fault in $false,'true',1,@($true,$false)) {
        Deny-Example { Invoke-ReceiptExample { $both[$key]=$fault } } 'Incomplete OWN'
    }
}
Deny-Example { Invoke-ReceiptExample { $both.startupSmokeScenario='cavalier-plan' } } 'transaction mode'
Deny-Example { Invoke-ReceiptExample { $both.mode='write-enabled' } } 'transaction mode'
Deny-Example { Invoke-ReceiptExample { $job.processId=12 } } 'manifest or process'
Deny-Example { Invoke-ReceiptExample { $receipts['runtime-artifacts.json'].runId='cav08-minimal-horse-01' } } 'manifest or process'
Deny-Example { Invoke-ReceiptExample { $receipts['runtime-artifacts.json'].scenario='cavalier-plan' } } 'manifest or process'
Deny-Example { Invoke-ReceiptExample { $both.token='1' * 64 } } 'not restored'
Deny-Example { Invoke-ReceiptExample { $both.restoredSaveInventoryDigest='0' * 64 } } 'digests'
Deny-Example { Invoke-ReceiptExample { $mods.restoredDigest='5' * 64 } } 'digests'
Deny-Example { Invoke-ReceiptExample { $result.transactionStateSha256='5' * 64 } } 'digests'
Deny-Example { Invoke-ReceiptExample { $final.commit='e' * 40 } } 'binary'
Deny-Example { Invoke-ReceiptExample { $admit.runtimeLoaderProfile.id='foreign' } } 'wrong loader'
Deny-Example { Invoke-ReceiptExample { $sample.observations.processId=14 } } 'inventory differs'
Deny-Example { Invoke-ReceiptExample { $result.runtimeLoaderInventorySha256='6' * 64 } } 'inventory differs'
# Exercise the Lion checkpoint independently from the timed OWN controls.
. (Join-Path $PSScriptRoot 'runtime/CavalierOwn.ps1')
foreach ($runId in 'cav08-plan-own-save-12','cav08-own-cold-23','cav08-own-cold-24','cav08-plan-lion-keep-06','cav08-lion-cold-06',
        'cav08-plan-own-save-13','cav08-own-cold-25','cav08-own-cold-26','cav08-plan-lion-keep-07','cav08-lion-cold-07') {
    $grant = 'cd7b831693c0f3947b019321c0510915'
    $minimal = $runId -cmatch '(save-12|own-cold-2[34]|lion-(keep|cold)-06)$'
    $state = [pscustomobject]@{ donor=[pscustomobject]@{ selection='ee63330662126374e8785cc901941ac7'; benefits=@() } }
    if (!$minimal) { $state.donor.benefits = @($grant) }
    Assert-KmcOwnDonor $runId $state
    Deny-Example { $state.donor.selection='f'*32; Assert-KmcOwnDonor $runId $state } 'native companion donor'
    $state.donor.selection='ee63330662126374e8785cc901941ac7'
    Deny-Example { $state.donor.benefits=@($grant); if (!$minimal) { $state.donor.benefits=@() }; Assert-KmcOwnDonor $runId $state } 'native companion donor'
    Deny-Example { $state.donor.benefits=@($grant,$grant); Assert-KmcOwnDonor $runId $state } 'native companion donor'
    Deny-Example { $state.donor.benefits=@(('e'*32)); Assert-KmcOwnDonor $runId $state } 'native companion donor'
    Deny-Example { $state.donor.benefits=$grant; Assert-KmcOwnDonor $runId $state } 'native companion donor'
    Deny-Example { $state.donor.benefits=$null; Assert-KmcOwnDonor $runId $state } 'native companion donor'
}
$keeper='cav08-plan-lion-keep-01'
$reload='cav08-lion-cold-01'
$rebuilt='cav08-plan-lion-keep-03'
$rebuiltCold='cav08-lion-cold-03'
Confirm-Condition ((Test-KmcOwnPair $rebuiltCold $rebuilt) -and (Test-KmcOwnWriter $rebuilt) -and (Get-KmcCavalierPlanSelection $rebuilt).name -ceq 'lion-keep' -and
    !(Test-KmcOwnMinimal $rebuilt) -and !(Test-KmcOwnMinimal $rebuiltCold) -and !(Test-KmcOwnPair $reload $rebuilt) -and
    !(Test-KmcOwnPair $rebuiltCold $keeper) -and !(Test-KmcOwnPair 'cav08-own-cold-07' $rebuilt) -and !(Test-KmcOwnTurns $rebuiltCold) -and
    (Test-KmcPlanFoundation $rebuilt $ordinary $old) -and !(Test-KmcPlanFoundation $rebuilt $clean $pin)) 'matched ordinary Lion checkpoint'
Confirm-Condition ((Test-KmcOwnPair $reload $keeper) -and !(Test-KmcOwnPair $reload $writer) -and
    !(Test-KmcOwnPair 'cav08-own-cold-05' $keeper) -and !(Test-KmcOwnPair 'CAV08-LION-COLD-01' $keeper)) 'Lion-only writer and consumer'
Confirm-Condition ((Test-KmcOwnProfile 'cavalier-plan' $keeper $true $false) -and (Test-KmcOwnProfile 'cavalier-own-cold' $reload $true $false) -and
    (Test-KmcPlanFoundation $keeper $clean $pin) -and !(Test-KmcPlanFoundation $keeper $ordinary $old)) 'clean Lion checkpoint'
Deny-Example { Test-KmcOwnProfile 'cavalier-plan' $keeper $false $true } 'Minimal OWN'
$declared = Get-KmcCavalierPlanSelection $keeper
$spawn = @(($declared.text | ConvertFrom-Json).steps | Where-Object id -ceq 'spawn-kept')
Confirm-Condition ($spawn.Count -eq 1 -and $spawn[0].of -ceq 'second' -and $spawn[0].actor -ceq 'second' -and
    $spawn[0].min -ge 6 -and $spawn[0].max -le 10 -and $null -eq (Get-KmcPlanField $spawn[0] 'lane')) 'hostile clear of the mounted destination'
Confirm-Condition ($declared.name -ceq 'lion-keep' -and (Get-KmcCavalierPlannedScenario $reload) -ceq 'cavalier-own-cold') 'reviewed Lion plan and cold load'
$mounted = [pscustomobject]@{ id='acfd797053914dc680bc63a2804468d3'; generation=2; rider='r'; mount='h'; state='Mounted'; seated=$true; riderAt=1,2,3; mountAt=1,2,3 }
$order = 'CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b:1'
$horse = '4016c7db400ab721ff125aef9e65e202'
$animal = @{id='h'; ref=1; master='r'; type=$horse; destroyed=$false; pendingDestroy=$false; inState=$true; controls=@()}
$example = @{
    frame=7; pairs=@($mounted)
    units=@(@{id='r'; master=$null; pet='h'; level=1; features=@($order); picks=@(); loans=@()},@{id='h'; level=2; blueprint="Horse:$horse"; master='r'})
    lion=@{ level=1; cavalier=1; archetypes=@('Gendarme:25d03c8015ffc2c5485ec5a7251a176b'); orders=@('Lion'); features=@($order); resources=@(); abilities=@() }
    bondTrace=@(@{phase='settled'; frame=7; mounted=$true; controlSettled=$true; partyWithPets='r','h'; animals=@($animal); resolvedPet=$animal
        currentSource=2; linked=1; ambiguous=$false
        live=@{unit='r'; pet='h'; sources=,(@(2,'b9cfcda10883b8e6a33f85f7ba829127',$horse,'h')); claims=@(@('cd7b831693c0f3947b019321c0510915','h'),@('6d3728d4e9c9898458fe5e9532951132','h'))
            controls='26151090ad4744ea96dbb7e0537a4a7f','27364df661b3c121eabb97a31aa73a83','3af2b81f4d72bbb30501fa730fcdf36e','d79eaec224a7a832e738eb81baef9d49','f88a50d6fdbebbd709c3e323d2f52f5e'}})
}
$rankFact = 'AnimalCompanionRank:1670990255e4fe948a863bafd5dbda5d'
$bondFact = 'CavalierMountProgression:a1762daa510ac89e28120399e864437e'
$horseFact = 'CavalierMountHorse:b9cfcda10883b8e6a33f85f7ba829127'
$benefit = 'ShareFavoredEnemyPet:cd7b831693c0f3947b019321c0510915'
$example.units[1].features = @("${benefit}:1")
$example.units[1].origins = ,@($benefit,1,$null,@())
$challenge = 'CavalierChallengeResource:41793a4d36279bbceeca0b2d0a3eaa6f'
$example.lion.abilities = @('CavalierChallengeAbility:baafaf605cf7ae6d09d4f054690406c5')
$example.lion.resources = @("${challenge}:1")
$example.units[0].pools = ,@($challenge,1)
$grants = @($order, "${rankFact}:1", "${bondFact}:1", "${horseFact}:1")
$example.units[0].features = $grants
$example.lion.features = $grants
$example.units[0].origins = @(
    @($order.Substring(0,$order.Length-2),1,'CavalierProgression:61b188a84459c0b2da215abe64d116bf',@()),
    @($rankFact,1,$null,@()), @($bondFact,1,$null,@()),
    @($horseFact,1,$order.Substring(0,$order.Length-2),@())
)
$stepPair = @{ id='acfd7970-5391-4dc6-80bc-63a2804468d3'; generation=2; rider='r'; mount='h' }
Assert-KmcLionSnapshot $example (Get-KmcLionSavedPair $stepPair)
function Test-MinimalLionControl([scriptblock]$Change) {
    $state = ConvertFrom-Json (ConvertTo-Json $example -Depth 24)
    $state.bondTrace[0].live.claims=,@('6d3728d4e9c9898458fe5e9532951132','h')
    $state.units[1].features=@()
    $state.units[1].origins=@()
    $selection='CavalierMountSelection:ae01aac3ed65d90e7acc46b66356e0cd'
    $lionSource='CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b'
    $swordSource='CavalierOrderSwordProgression:1584aaa4ad32ff2b3f86e5513b84759a'
    $state.lion.features+="$selection`:1"
    $state.units[0].features+="$selection`:1"
    $state.units[0].origins+=,@($selection,1,$lionSource,@())
    $state.units[0] | Add-Member -NotePropertyName blueprint -NotePropertyValue 'Hero:4016c7db400ab721ff125aef9e65e201'
    $state.units+=@(
        [pscustomobject]@{id='o';blueprint=$state.units[0].blueprint;master=$null;level=5;pet='a';features=@("$selection`:1");origins=,@($selection,1,$lionSource,@())},
        [pscustomobject]@{id='s';blueprint=$state.units[0].blueprint;master=$null;level=1;pet='b';features=@("$selection`:1");origins=,@($selection,1,$swordSource,@())},
        [pscustomobject]@{id='a';blueprint="Horse:$horse";level=5;master='o';features=@("$benefit`:1");origins=,@($benefit,1,'AnimalProgression:ca3fcf31e31262d44a999a1733bbd84d',@())},
        [pscustomobject]@{id='b';blueprint="Horse:$horse";level=2;master='s';features=@();origins=@()}
    )
    foreach ($pet in $state.units[1],$state.units[4],$state.units[5]) {
        $progression='AnimalProgression:ca3fcf31e31262d44a999a1733bbd84d'
        $pet.features+="$progression`:1"
        $pet.origins+=,@($progression,1,'AnimalClass:4cd1757a0eea7694ba5c933729a53920',@())
    }
    $controls=@{rider=@{id='o'};riderMount=@{id='a'};owner=@{id='s'};ownerMount=@{id='b'}}
    & $Change
    Assert-KmcLionSnapshot $state (Get-KmcLionSavedPair $stepPair) -Minimal -Controls $controls
    Assert-KmcLionTransfer $state $state (Get-KmcLionSavedPair $stepPair) -Minimal
}
Test-MinimalLionControl {}
Confirm-Condition $true 'minimal Lion has two young Horses and the older Horse earns the benefit from progression'
Deny-Example { Test-MinimalLionControl { $state.bondTrace[0].live.claims=,@('cd7b831693c0f3947b019321c0510915','h') } } 'ambiguous'
Deny-Example { Test-MinimalLionControl { $state.bondTrace[0].live.claims=@() } } 'ambiguous'
Deny-Example { Test-MinimalLionControl { $state.bondTrace[0].live.claims+=,@('cd7b831693c0f3947b019321c0510915','h') } } 'ambiguous'
Deny-Example { Test-MinimalLionControl { $state.bondTrace[0].live.claims[0][1]='old' } } 'ambiguous'
Deny-Example { Test-MinimalLionControl { $state.bondTrace[0].live.sources[0][3]='other' } } 'ambiguous'
Deny-Example { Test-MinimalLionControl { $state.units[1].features+=@("$benefit`:1") } } 'low-level benefit'
Deny-Example { Test-MinimalLionControl { $state.units[1].level=1 } } 'Wrong Lion'
Deny-Example { Test-MinimalLionControl { $state.units[5].origins+=,@($benefit,1,$null,@()) } } 'low-level benefit'
Deny-Example { Test-MinimalLionControl { $state.units[1].features=@();$state.units[1].origins=@() } } 'multiplicity for AnimalProgression'
Deny-Example { Test-MinimalLionControl { $state.units[5].origins[0][2]=$null } } 'grant source for AnimalProgression'
Deny-Example { Test-MinimalLionControl {
    $state.units[4].id='b';$state.units[5].id='a';$state.units[2].pet='b';$state.units[3].pet='a'
} } 'control identities'
Deny-Example { Test-MinimalLionControl { $controls.owner.id='o' } } 'control identities'
Deny-Example { Test-MinimalLionControl { $state.units[4].origins[0][2]=$null } } 'Wrong Lion grant source'
Deny-Example { Test-MinimalLionControl { $state.units[4].features+=@("$benefit`:1") } } 'multiplicity'
Deny-Example { Test-MinimalLionControl { $state.units[4].master='s' } } 'control identities'
Deny-Example { Test-MinimalLionControl { $state.units[2].pet='b' } } 'control riders'
Deny-Example { Test-MinimalLionControl { $state.units[3].pet=@('b') } } 'control riders'
Deny-Example { Test-MinimalLionControl { $state.units[5].master=@('s') } } 'control horses'
Deny-Example { Test-MinimalLionControl { $state.units[3].origins[0][2]=$lionSource } } 'Wrong Lion grant source'
Deny-Example { Test-MinimalLionControl { $state.units[0].origins[-1][2]=$swordSource } } 'Wrong Lion grant source'
Deny-Example { Test-MinimalLionControl { Assert-KmcLionSnapshot $state (Get-KmcLionSavedPair $stepPair) } } 'ambiguous'
Confirm-Condition ($stepPair.id -ceq 'acfd7970-5391-4dc6-80bc-63a2804468d3') 'native plan D matched saved N without changing the trace'
foreach ($invalid in '00000000-0000-0000-0000-000000000000',$mounted.id,'p') {
    $bad = $stepPair.Clone(); $bad.id=$invalid
    Deny-Example { Get-KmcLionSavedPair $bad } 'Invalid second'
}
$bad = $stepPair.Clone(); $bad.id='bcfd7970-5391-4dc6-80bc-63a2804468d3'
Deny-Example { Assert-KmcLionSnapshot $example (Get-KmcLionSavedPair $bad) } 'another pair'
$bad = $stepPair.Clone(); $bad.generation++
Deny-Example { Assert-KmcLionSnapshot $example (Get-KmcLionSavedPair $bad) } 'another pair'
function Test-Survivor([scriptblock]$Change) {
    $world = $example | ConvertTo-Json -Depth 10 | ConvertFrom-Json
    $now = $world.bondTrace[0]
    & $Change
    Assert-KmcLionSnapshot $world $mounted
}
Test-Survivor {}
foreach ($wrong in 1,3) {
    Deny-Example { Test-Survivor { $world.units[1].level=$wrong } } 'Wrong Lion'
    $savedLion = $example | ConvertTo-Json -Depth 10 | ConvertFrom-Json
    $loadedLion = $example | ConvertTo-Json -Depth 10 | ConvertFrom-Json
    Assert-KmcLionTransfer $savedLion $loadedLion $mounted
    $loadedLion.units[1].level = $wrong
    Deny-Example { Assert-KmcLionTransfer $savedLion $loadedLion $mounted } 'Wrong Lion'
    $savedLion.units[1].level = $wrong
    Deny-Example { Assert-KmcLionTransfer $savedLion $loadedLion $mounted } 'Wrong Lion'
}
Confirm-Condition $true 'one mounted rebuilt Lion'
# Synthetic snapshots of a restored relationship, followed by a new one.
function New-LionState([int]$Frame, [int]$Distance, [switch]$Down) {
    $s = $example | ConvertTo-Json -Depth 10 | ConvertFrom-Json
    $s | Add-Member -NotePropertyName worldIds -NotePropertyValue @('r','h')
    $s.frame = $Frame; $s.bondTrace[0].frame = $Frame
    if ($Down) {
        $s.bondTrace[0].mounted = $false
        $s.bondTrace[0].live.controls = @('f053faad986631688defa003cd7bda0e','26151090ad4744ea96dbb7e0537a4a7f')
        $s.pairs = @()
    } elseif ($Frame -gt 7) {
        $s.pairs[0].id = 'fbcd797053914dc680bc63a2804468d3'
        $s.pairs[0].riderAt[0] += $Distance; $s.pairs[0].mountAt[0] += $Distance
    }
    return $s
}
$actions = @(
    @{action='down';frame=8;rider='r';horse='h';result=@{dismounted=$true};state=New-LionState 10 0 -Down}
    @{action='remount';frame=12;rider='r';horse='h';state=New-LionState 20 0
      result=@{pair=@{id='fbcd7970-5391-4dc6-80bc-63a2804468d3';generation=2;rider='r';mount='h'}}}
    @{action='move';frame=21;rider='r';horse='h';state=New-LionState 30 5
      result=@{orders=1;goal=@(6,2,3);gap=0;walks=,(,@(5,1,30,6,5));moving=New-LionState 25 2}}
    @{action='finish';frame=31;rider='r';horse='h';result=@{dismounted=$true};state=New-LionState 40 5 -Down}
)
$rideData = @{first=New-LionState 1 0;settled=New-LionState 3 0;later=New-LionState 5 0;final=New-LionState 7 0
    ride=@{reselected=$true;steps=$actions}} | ConvertTo-Json -Depth 18
function Test-LionRide([scriptblock]$Change) {
    $p = $rideData | ConvertFrom-Json
    $rows = $p.ride.steps
    & $Change
    Assert-KmcLionRide $p $mounted
    Assert-KmcLionRetirement @{plan=@{steps=@(@{id='retrain';result=@{mount=@('retired','h')}})}} $p
}
Test-LionRide {}
Deny-Example { Test-LionRide { $p.later.frame = 8; $p.later.bondTrace[0].frame = 8 } } 'restoration frame'
Deny-Example { Test-LionRide { $p.later.frame = 3; $p.later.bondTrace[0].frame = 3 } } 'restoration frame'
Test-LionRide { $p.later.frame = 7; $p.later.bondTrace[0].frame = 7 }
$controls = @{runId=$rebuiltCold; scenario='cavalier-own-cold'; status='PASS'; relationshipState='Unmounted'
    nativeCastRequestCount=3;dispatchAcceptedCount=3;registeredRelationshipShellCount=3;relationshipProcessBindingCount=3;dispatchRejectedCount=0}
Assert-KmcLionCommands $controls
foreach ($field in 'nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount','dispatchRejectedCount') {
    foreach ($offset in 1,-1) {
        $wrongCount=$controls.Clone(); $wrongCount[$field]+=$offset
        Deny-Example { Assert-KmcLionCommands $wrongCount } 'Wrong Lion command count'
    }
}
$wrongRun=$controls.Clone(); $wrongRun.runId='cav08-own-cold-09'
Deny-Example { Assert-KmcLionCommands $wrongRun } 'Wrong Lion command scope'
Confirm-Condition $true 'new Lion pair, mounted walk and final dismount'
Deny-Example { Test-LionRide { $rows[0].state.pairs = @($mounted) } } 'still seated'
Deny-Example { Test-LionRide { $rows[0].state.bondTrace[0].mounted = $true } } 'still seated'
Deny-Example { Test-LionRide { $rows[1].result.pair.id = $stepPair.id } } 'Stale'
Deny-Example { Test-LionRide { $rows[1].result.pair.mount = 'other' } } 'substituted'
Deny-Example { Test-LionRide { $rows[1].state.pairs[0].seated = $false } } 'off his saddle'
Deny-Example { Test-LionRide { $rows[2].result.moving.pairs[0].rider = 'other' } } 'another pair'
Deny-Example { Test-LionRide { $rows[2].result.moving.pairs = @() } } 'one mounted pair'
Deny-Example { Test-LionRide { $rows[2].result.moving.pairs[0].seated = $false } } 'off his saddle'
Deny-Example { Test-LionRide { $rows[2].result.walks[0][0][4] = 0 } } 'No verified'
Deny-Example { Test-LionRide { $rows[2].state.pairs[0].riderAt[0] = 3.8 } } 'No verified'
Deny-Example { Test-LionRide { $rows[3].state.units[1].master = 'other' } } 'Wrong Lion'
Deny-Example { Test-LionRide { $rows[3].state.bondTrace[0].live.controls = @() } } 'dismounted controls'
Deny-Example { Test-LionRide { $p.first.worldIds += 'retired' } } 'Retired Lion'
Deny-Example { Test-LionRide { $rows[3].state.worldIds += 'retired' } } 'Retired Lion'
Deny-Example { Test-LionRide { $p.ride.steps = @($rows[0],$rows[1],$rows[2]) } } 'Missing Lion cold'
Deny-Example { Test-Survivor { $world.lion.abilities=$null } } 'incomplete'
Deny-Example { Test-Survivor { $world.lion.resources=$null } } 'incomplete'
Deny-Example { Test-Survivor { $world.lion.abilities=@() } } 'incomplete'
Deny-Example { Test-Survivor { $world.units[0].pools=@() } } 'incomplete'
Deny-Example { Test-Survivor { $world.units[0].pools+=,@('CavalierTacticianResource:6fcc16a6de4db5a16f804dfad3dcc7d8',0) } } 'Retained'
Deny-Example { Test-Survivor { $world.units[0].pools+=,@('Other:6fcc16a6de4db5a16f804dfad3dcc7d8',0) } } 'Retained'
Deny-Example { Test-Survivor { $world.units[0].pools+=,@('CavalierChallengeResource:41793a4d36279bbceeca0b2d0a3eaa6f',1) } } 'incomplete'
Deny-Example { Test-Survivor { $world.units[1].features=@(); $world.units[1].origins=@() } } 'rank'
Deny-Example { Test-Survivor { $world.units[1].features+="${benefit}:1"; $world.units[1].origins+=,$world.units[1].origins[0] } } 'rank'
Deny-Example { Test-Survivor { $world.units[1].features[0]="${benefit}:2"; $world.units[1].origins[0][1]=2 } } 'rank'
Deny-Example { Test-Survivor { $world.units[1].origins[0][2]=$horseFact } } 'grant source'
Deny-Example { Test-Survivor { $world.units[1].origins=@() } } 'grant source'
Deny-Example { Test-Survivor { $world.units[1].origins+=,$world.units[1].origins[0] } } 'grant source'
Deny-Example { Test-Survivor { $world.units[0].features[1]="${rankFact}:2"; $world.lion.features[1]="${rankFact}:2"; $world.units[0].origins[1][1]=2 } } 'rank'
Deny-Example { Test-Survivor { $world.lion.features+= "${horseFact}:1" } } 'rank'
Deny-Example { Test-Survivor { $world.units[0].features = @($order) } } 'rank'
Deny-Example { Test-Survivor { $world.units[0].origins[3][2]=$null } } 'grant source'
Deny-Example { Test-Survivor { $world.units[0].origins[1][1]='1' } } 'grant source'
Deny-Example { Test-Survivor { $world.units[0].origins+=,$world.units[0].origins[3] } } 'grant source'
Deny-Example { Test-Survivor { $world.units[0].origins[2][3]=,@('stale',$true) } } 'grant source'
Deny-Example { Test-Survivor { $now.live.claims+=,@('cd7b831693c0f3947b019321c0510915','old') } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.claims[0][1]='old' } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.claims[1][1]='old' } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.claims=@(,$now.live.claims[0]) } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.claims[1][0]='46f4fb320f35704488ba3d513397789d' } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.sources[0][3]='old' } } 'ambiguous'
Deny-Example { Test-Survivor { $now.currentSource=3 } } 'ambiguous'
Deny-Example { Test-Survivor { $now.animals += $animal } } 'ambiguous'
Deny-Example { Test-Survivor { $now.resolvedPet.master='other' } } 'surviving'
Deny-Example { Test-Survivor { $now.resolvedPet.master=@() } } 'surviving'
Deny-Example { Test-Survivor { $now.resolvedPet.ref=@() } } 'surviving'
Deny-Example { Test-Survivor { $now.animals[0].type=@() } } 'surviving'
Deny-Example { Test-Survivor { $now.live.pet=@() } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.sources[0][0]='2' } } 'ambiguous'
Deny-Example { Test-Survivor { $now.live.claims[0][1]=@('h') } } 'ambiguous'
Deny-Example { Test-Survivor { $world.lion.cavalier=@(1) } } 'Wrong Lion'
Deny-Example { Test-Survivor { $now.animals[0].pendingDestroy=$true } } 'surviving'
Deny-Example { Test-Survivor { $world.lion.abilities += 'CavalierTacticianAbility' } } 'Retained'
Deny-Example { Test-Survivor { $world.units[0].picks += 'CavalierTacticianSelection:0067e86b72d5971a30deeedbd6229b4e/1/X' } } 'Retained'
Deny-Example { Test-Survivor { $world.units[0].features += $order } } 'rank'
Deny-Example { Test-Survivor { $world.lion.orders=@('Paw') } } 'Wrong Lion'
Deny-Example { Test-Survivor { $world.pairs[0].generation=1 } } 'another pair'
Deny-Example { Test-Survivor { $now.live.controls=@() } } 'Lion mounted controls'
function Test-FoundationPick([scriptblock]$Edit, [string]$Id = 'cav08-plan-own-save-03') {
    $featName = 'CoordinatedDefense:992fd59da1783de49b135ad89142c6d7'
    $q = [pscustomobject]@{runId=$Id; cavalierCold=@{producerRunId=$clean; manual=@{sha256=$pin}
        ownerId='377f3bb9-e8c9-4631-906e-0623822b06a7'; petId='4d5ec21a-2c23-40ea-86cf-ab0509a26582'}}
    $u = [pscustomobject]@{id=$q.cavalierCold.ownerId; pet=$q.cavalierCold.petId
        picks=@("${script:KmcOwnTandem}1/$featName"); features=@("${featName}:1")
        origins=,@($featName,1,'CavalierProgression:61b188a84459c0b2da215abe64d116bf',@())}
    & $Edit
    Assert-KmcOwnFoundationChoice $u $q 'saved fixture'
}
Test-FoundationPick {}
Test-FoundationPick { $u.picks=@() } 'cav08-plan-own-save-02'
Confirm-Condition $true 'each Sword has exactly its own historical choices'
Deny-Example { Test-FoundationPick {} 'cav08-plan-own-save-02' } 'never made one'
Deny-Example { Test-FoundationPick { $u.id='other' } } 'owner or horse'
Deny-Example { Test-FoundationPick { $q.cavalierCold.ownerId='other'; $u.id='other' } } 'owner or horse'
Deny-Example { Test-FoundationPick { $u.pet='other' } } 'owner or horse'
Deny-Example { Test-FoundationPick { $q.cavalierCold.manual.sha256='a'*64 } } 'owner or horse'
Deny-Example { Test-FoundationPick { $u.picks=@() } } 'one Coordinated'
Deny-Example { Test-FoundationPick { $u.picks+=$u.picks[0] } } 'one Coordinated'
Deny-Example { Test-FoundationPick { $u.picks[0]=$u.picks[0].Replace('/1/','/2/') } } 'one Coordinated'
Deny-Example { Test-FoundationPick { $u.picks[0]+='other' } } 'one Coordinated'
Deny-Example { Test-FoundationPick { $u.features=@() } } 'foreign Coordinated'
Deny-Example { Test-FoundationPick { $u.features+="${featName}:2" } } 'foreign Coordinated'
Deny-Example { Test-FoundationPick { $u.origins+=,$u.origins[0] } } 'foreign Coordinated'
Deny-Example { Test-FoundationPick { $u.origins[0][1]=2 } } 'foreign Coordinated'
Deny-Example { Test-FoundationPick { $u.origins[0][2]='stale' } } 'foreign Coordinated'
Deny-Example { Test-FoundationPick { $u.origins[0][3]=@('stale') } } 'foreign Coordinated'

# The Tactician event and its raw save row straddle a centisecond midpoint.
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
$expiry = Get-KmcOwnCastEnd 43277.135 -Event
$rawEnd = [double]::Parse('43277.134999999995', [Globalization.CultureInfo]::InvariantCulture)
Confirm-Condition ([Math]::Round($rawEnd, 2) -ne [Math]::Round(43277.135, 2)) 'reproduce the original disagreement'
Confirm-Condition ($expiry -ceq (Get-KmcOwnCastEnd $rawEnd)) 'same expiry at the observed millisecond'
Confirm-Condition ($expiry -ceq (Get-KmcOwnCastEnd 43277.13500000001)) 'same expiry above midpoint'
foreach ($changed in 43277.134,43277.136) {
    Deny-Example { Assert-KmcOwnLines @($expiry) @((Get-KmcOwnCastEnd $changed)) 'expiry mismatch' } 'expiry mismatch'
}
Deny-Example { Get-KmcOwnCastEnd 43277.1351 -Event } 'trace precision'
Deny-Example { Get-KmcOwnCastEnd ([double]::NaN) } 'Nonfinite'
Deny-Example { Get-KmcOwnCastEnd ([double]::PositiveInfinity) } 'Nonfinite'
Deny-Example { Get-KmcOwnCastEnd '43277.135' -Event } 'not a number'

# Constructed R2 examples, independent of the actual native midpoint above.
Confirm-Condition ([Math]::Round(43208.125,2) -ne [Math]::Round(43208.1251,2)) 'old comparison rejects the same expiry'
Confirm-Condition ((Get-KmcOwnCastEnd 43208.125 -Event) -ceq (Get-KmcOwnCastEnd 43208.1251)) 'one millisecond projection agrees'
Confirm-Condition ([Math]::Round(43208.121,2) -eq [Math]::Round(43208.124,2)) 'old comparison hides drift'
Deny-Example { Assert-KmcOwnLines @((Get-KmcOwnCastEnd 43208.121 -Event)) @((Get-KmcOwnCastEnd 43208.124)) 'three milliseconds' } 'three milliseconds'

Write-Output "OWN PROFILE PASS=$script:passed FAIL=0"
