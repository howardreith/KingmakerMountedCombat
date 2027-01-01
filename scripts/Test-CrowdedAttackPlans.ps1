[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
# The two modes have identical setup, placements and orders apart from turn waits.
$common = $null
foreach ($mode in 'tb','rt') {
    $selection = Get-KmcCavalierPlanSelection "cav08-plan-crowded-$mode-03"
    $plan = ConvertFrom-Json -InputObject $selection.text
    $hits = @($plan.steps | Where-Object do -ceq 'attack')
    if (@($plan.steps | Where-Object do -ceq 'mount').Count -ne 1 -or @($plan.steps | Where-Object do -ceq 'dismount').Count -ne 0 -or
        $hits[-1].id -cne 'hit-beyond') { throw "Crowded $mode must keep the mounted pair and defer the approach control." }
    if ($plan.steps[0].turnBased -ne ($mode -ceq 'tb') -or $hits.Count -ne 5 -or $plan.cases.Count -ne 5) { throw "Crowded $mode controls changed." }
    foreach ($hit in $hits) {
        if ($hit.actor -cne 'rider' -or $hit.target -cne ($hit.id -creplace '^hit-', 't-') -or
            ($hit.PSObject.Properties.Name -join ',') -cne 'id,do,actor,target') { throw "Unexpected attack $($hit.id)." }
    }
    $shape = ConvertTo-Json -Compress -Depth 8 -InputObject @($plan.actors,$plan.targets,$plan.cases,@($plan.steps | Where-Object { $_.do -cnotin 'wait','mode' }))
    if ($null -ne $common -and $common -cne $shape) { throw 'Crowded setups differ.' }
    $common = $shape
}
Write-Output 'PASS crowded modes and ordinary orders match'
foreach ($scope in 'ordinary','reach') {
    $matched = $null
    foreach ($mode in 'tb','rt') {
        $selection = Get-KmcCavalierPlanSelection "cav08-plan-$scope-$mode-01"
        $plan = ConvertFrom-Json -InputObject $selection.text
        $hits = @($plan.steps | Where-Object do -ceq 'attack')
        $expected = if ($scope -ceq 'ordinary') { 'hit-open,hit-crowd,hit-band,hit-beyond' } else { 'hit-legal,hit-near' }
        if (($hits.id -join ',') -cne $expected -or $plan.cases.Count -ne $hits.Count -or
            $plan.steps[0].turnBased -ne ($mode -ceq 'tb')) { throw "Mixed $scope or missing controls" }
        $shape = ConvertTo-Json -Compress -Depth 8 -InputObject @($plan.actors,$plan.targets,$plan.cases,@($plan.steps | Where-Object { $_.do -cnotin 'wait','mode' }))
        if ($null -ne $matched -and $matched -cne $shape) { throw "Mismatched $scope geometry" }
        $matched = $shape
    }
    Write-Output "PASS independent $scope arena and matching modes"
}
# The two profiles are disjoint even when a valid hash is paired with a different run.
. (Join-Path $PSScriptRoot 'runtime/CavalierColdSource.ps1')
$producer = 'cav08-minimal-horse-02'
$pin = '4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a'
$old = 'cav02-foundation-horse-01'
$oldPin = 'eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'
function Expect-ProfileRefusal([scriptblock]$Action, [string]$Reason) {
    try { & $Action } catch { if ($_.Exception.Message -notlike $Reason) { throw }; return }
    throw "Accepted forbidden profile ($Reason)"
}
foreach ($mode in 'tb','rt') {
    foreach ($attempt in '01','02') {
        $id = "cav08-plan-ordinary-$mode-$attempt"
        if (!(Test-KmcOrdinaryProfile $id cavalier-plan $true $false) -or
            !(Test-KmcAttackFoundation $id $producer $pin) -or (Test-KmcAttackFoundation $id $old $oldPin) -or
            (Test-KmcAttackFoundation $id $producer $oldPin) -or (Test-KmcAttackFoundation $id $old $pin)) { throw "Wrong source for $id" }
        Expect-ProfileRefusal { Test-KmcOrdinaryProfile $id cavalier-plan $false $false } 'Ordinary controls*'
        Expect-ProfileRefusal { Test-KmcOrdinaryProfile $id cavalier-plan $true $true } 'Ordinary controls*'
        Expect-ProfileRefusal { Test-KmcOrdinaryProfile $id cavalier-isolated-cold $true $false } 'Ordinary controls*'
        Expect-ProfileRefusal { Get-KmcCavalierColdSource '' $null $old $oldPin -ConsumerRunId $id } 'Unbound minimal*'
        $proof = [pscustomobject]@{request=@{ producerRunId=$producer; manual=@{sha256=$pin} }
            commit='302944728be2744634a68f67e3fcc4afd9a7b340';dllSha256='5bd1e8628e7803b86d8382b749a7946d775298153ae84b63d5a76e75ba9ccd3a'}
        Assert-KmcCavalierCombatProducer $proof $id
        $proof.dllSha256 = $oldPin
        Expect-ProfileRefusal { Assert-KmcCavalierCombatProducer $proof $id } 'Minimal combat*'
    }
}
# The dwarf seat plans: Mounted Combat alone under cav08, the machine's own mods under cav07. Never a save.
foreach ($mount in 'horse','mammoth') {
    $id = "cav08-plan-dwarf-$mount-02"
    if (!(Test-KmcOrdinaryProfile $id cavalier-plan $true $false) -or !(Test-KmcAttackFoundation $id $producer $pin) -or
        (Test-KmcAttackFoundation $id $old $oldPin) -or (Test-KmcBearBoarWriter $id) -or (Get-KmcBearBoarProducer $id)) { throw "Wrong source for $id" }
    Expect-ProfileRefusal { Test-KmcOrdinaryProfile $id cavalier-plan $false $false } 'Ordinary controls*'
}
# The rides in turns: Mounted Combat alone, or beside exactly one other mod of this PC.
foreach ($who in 'alone','tabletop','controls') {
    $id = "cav08-plan-turnwalk-$who-02"
    if (!(Test-KmcOrdinaryProfile $id cavalier-plan $true $false) -or !(Test-KmcAttackFoundation $id $producer $pin) -or
        (Get-KmcBesideMod $id) -cne $(if ($who -ceq 'tabletop') { 'KingmakerGunslinger' } else { '' })) { throw "Wrong source for $id" }
    Expect-ProfileRefusal { Test-KmcOrdinaryProfile $id cavalier-plan $false $false } 'Ordinary controls*'
    Expect-ProfileRefusal { Test-KmcOrdinaryProfile $id cavalier-plan $true $true } 'Ordinary controls*'
}
if ((Get-KmcBesideMod 'cav08-plan-barding-beside-02') -cne 'CallOfTheWild' -or !(Test-KmcOrdinaryProfile 'cav08-plan-barding-beside-02' cavalier-plan $true $false)) { throw 'Wrong source for the barding run beside another mod' }
foreach ($id in 'cav08-plan-barding-horse-02','cav08-plan-barding-beside-05','cav08-plan-turnwalk-alone-02','cav08-plan-dwarf-horse-02','cav07-plan-turnwalk-horse-02','cav08-plan-turnwalk-tabletop-05') {
    if (Get-KmcBesideMod $id) { throw "Another mod leaked to $id" }
    Expect-ProfileRefusal { New-KmcBesideDependency $id 'C:\none' 'C:\none' } "The run $id declares no*"
}
Expect-ProfileRefusal { New-KmcBesideDependency 'cav08-plan-turnwalk-tabletop-02' ([IO.Path]::GetTempPath() + [guid]::NewGuid()) 'C:\none' } '*needs the installed mod*'
# The product keeps the same pattern: a run must not be admitted by one side alone.
# Every barding plan runs with Mounted Combat alone, but for the one beside another mod. A plan whose name the route does not know would run with every mod of the PC.
$barding = @((ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/cavalier-plans/manifest.json')))).plans | Where-Object { [string]$_.name -clike 'barding-*' })
if ($barding.Count -lt 44) { throw "Only $($barding.Count) barding plans were found." }
foreach ($plan in $barding) { foreach ($id in $plan.runs) {
    if (!(Test-KmcOrdinaryProfile $id cavalier-plan $true $false) -or (Get-KmcBesideMod $id) -cne $(if ($plan.name -ceq 'barding-beside') { 'CallOfTheWild' } else { '' })) { throw "Wrong source for $id" }
} }
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeProtocol.cs'))
$route = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/OrdinaryAttackFoundation.ps1'))
$shared = '^cav08-plan-(bearboar-(bear|boar|dog|wolf|ekunwolf|elk|smilodon|leopard|monitorlizard)(-[a-z]+)?|dwarf-(horse(-save)?|mammoth)|taken-(druid|ranger)-smilodon|chosen-[a-z]+|turnwalk-(alone|tabletop|controls)|world-use|restart-tb|barding-([a-z]+|tiers-(light|heavy)))-0[1-4]$'
if (!$protocol.Contains('"' + $shared + '"') -or !$route.Contains("'" + $shared + "'")) { throw 'The two minimal profile patterns differ.' }
foreach ($other in 'cav07-plan-dwarf-horse-02','cav08-plan-dwarf-horse-05','cav08-plan-dwarf-pony-01','cav08-plan-bearboar-centipede-01','cav08-plan-bearboar-ridingdog-01','cav08-plan-bearboar-dog-arms-05','cav08-plan-bearboar-monitor-01','cav08-plan-chosen-01','cav08-plan-barding-tiers-wood-01','cav08-plan-barding-tiers-beside-01','cav08-plan-barding-tiers-light-05','cav08-plan-barding-horse-light-01','cav08-plan-chosen-wolf-pack-01','cav07-plan-chosen-paw-01','cav08-plan-saddle-legs-01','cav08-plan-crowded-rt-03','cav08-plan-reach-tb-01','cav08-plan-ordinary-rt-03','CAV08-PLAN-ORDINARY-TB-01') {
    if ((Test-KmcOrdinaryRun $other) -or (Test-KmcAttackFoundation $other $producer $pin) -or
        !(Test-KmcAttackFoundation $other $old $oldPin)) { throw "Minimal route leaked to $other" }
    Expect-ProfileRefusal { Get-KmcCavalierColdSource '' $null $producer $pin -ConsumerRunId $other } 'Unbound minimal*'
}
Write-Output 'PASS minimal source, build identity, profile and foreign route refusals'
& (Join-Path $PSScriptRoot 'Test-CrowdedReaction.ps1')
if (!$?) { throw 'Crowded reaction controls failed.' }
& (Join-Path $PSScriptRoot 'Test-CrowdedTrajectory.ps1')
if (!$?) { throw 'Crowded trajectory controls failed.' }
& (Join-Path $PSScriptRoot 'Test-CavalierPlan.ps1') -Configuration $Configuration -EngineContracts
if (!$?) { throw 'Crowded engine contracts failed.' }
