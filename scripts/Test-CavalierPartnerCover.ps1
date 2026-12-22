[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Synthetic fixture and reader checks only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
foreach ($id in '01','02','03','04') {
    $run = 'cav08-plan-partner-cover-' + $id
    $selection = Get-KmcCavalierPlanSelection $run
    Check ($selection.name -ceq 'partner-cover' -and (Get-KmcCavalierPlannedScenario $run) -ceq 'cavalier-plan' -and !(Test-KmcOwnWriter $run)) "$run is listed, read only"
}

Check ($null -ne (Reason { Get-KmcCavalierPlanSelection 'cav08-plan-partner-cover-05' })) 'Unlisted run refused'
# The order world produces the attack. The PF2 calls below are synthetic
# inputs to the reader and give no evidence of the installed mod.
$sample = New-KmcPlanSample $kmc $run
function Read-Pair([scriptblock]$Edit) {
    $e = ConvertFrom-Json -InputObject $sample
    $p = $e.game.cavalierIsolatedCold.combatFixture.plan
    if ($e.reports.Count) { throw ($e.reports -join ',') }
    $u = $p.units
    $samples = @{}
    foreach ($step in 'clear','stock-cover','foot-cover','close') {
        $row = Get-KmcPlanRow $p $step
        $pair = $step -ceq 'close'
        $stock = $step -cin 'clear','stock-cover'
        $who = if ($stock) { $u.main.id } else { $u.rider.id }
        $c = [pscustomobject]@{
            module='980f03cb-a29f-4ed1-9903-086f5ab23328'
            subject=[pscustomobject]@{frame=$row.done.f; id=$who; paired=$pair; cavalier=$(if ($stock) {0} else {5})}
            actor=$(if ($pair) {$who} else {$u.'t-far'.id})
            target=$(if ($pair) {$u.'t-close'.id} else {$who})
            provider=$(if ($pair) {$u.riderMount.id} else {$u.ownerMount.id})
            master=$(if ($pair) {$u.rider.id} else {$u.owner.id})
            weapon=$(if ($pair) {'6fd0a849531617844b195f452661b2cd'} else {'1'*32})
            raw=$(if ($step -ceq 'clear') {17} else {14})
            effective=$(if ($pair -or $step -ceq 'clear') {0} else {14})
            paired=$pair; providerPaired=$pair; at=@(4,0,0); body=@(7,0,0); foe=@(10,0,0)
        }
        if ($step -ceq 'clear') { $c.body = @(7,0,5) }
        if ($pair) { $c.body = @(4,0,0); $c.foe = @(5.9,0,0) }
        $samples[$step] = $c
        $row.result | Add-Member -NotePropertyName cover -NotePropertyValue $c
    }
    & $Edit $samples $p
    return Reason { Assert-KmcCavalierPlanEvidence $e.request $e.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $e.game $e.request }
}
$why = Read-Pair {}
Check (!$why) "OFFLINE matched cover and reaction. $why"
function Reject-Pair([string]$Expected, [scriptblock]$Change) {
    $why = Read-Pair $Change
    Check ($why -and $why.Contains($Expected)) ("Refuse $Expected" + $(if (!$why -or !$why.Contains($Expected)) { " ($why)" }))
}
Reject-Pair 'PF2 identity' { param($c) $c.clear.module='wrong' }
Reject-Pair 'sample frame' { param($c) $c.close.subject.frame++ }
Reject-Pair 'subject' { param($c) $c.'foot-cover'.subject.id=$c.clear.subject.id }
Reject-Pair 'class' { param($c) $c.clear.subject.cavalier=1 }
Reject-Pair 'provider' { param($c) $c.close.provider=$c.clear.provider }
Reject-Pair 'master' { param($c) $c.'stock-cover'.master=$c.close.master }
Reject-Pair 'attacker' { param($c) $c.'foot-cover'.actor=$c.close.actor }
Reject-Pair 'target' { param($c) $c.close.target=$c.clear.target }
Reject-Pair 'relationship' { param($c) $c.close.providerPaired=$false }
Reject-Pair 'relationship' { param($c) $c.'foot-cover'.paired=$true }
Reject-Pair 'Invalid PF2 mask' { param($c) $c.clear.raw=32 }
Reject-Pair 'clear baseline' { param($c) $c.clear.effective=14 }
Reject-Pair 'same hostile weapon' { param($c) $c.clear.weapon='2'*32 }
Reject-Pair 'Different at position' { param($c) $c.'foot-cover'.at[0]++ }
Reject-Pair 'Different foe position' { param($c) $c.'foot-cover'.foe[1]++ }
Reject-Pair 'Different cover position' { param($c) $c.'foot-cover'.body[2]++ }
Reject-Pair 'unrelated cover contribution' { param($c) $c.'stock-cover'.effective=17 }
Reject-Pair 'same provider mask' { param($c) $c.'foot-cover'.raw=0 }
Reject-Pair 'same cover' { param($c) $c.'foot-cover'.effective=0 }
Reject-Pair 'exclusion' { param($c) $c.close.raw=0 }
Reject-Pair 'exclusion' { param($c) $c.close.effective=4 }
Reject-Pair 'same melee weapon' { param($c) $c.close.weapon='1'*32 }
Write-Output "TOTAL PASS=$script:pass FAIL=$script:fail"
if ($script:fail -or !$script:pass) { exit 1 }
