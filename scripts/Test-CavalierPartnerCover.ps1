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
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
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
    foreach ($step in 'clear','stock-cover','foot-cover','between','settle') {
        $row = Get-KmcPlanRow $p $step
        $mounted = $step -cin 'between','settle'
        $rows = @(foreach ($who in $(if ($mounted) { 'rider','riderMount' } elseif ($step -ceq 'foot-cover') { 'rider' } else { 'main' })) {
            foreach ($attacks in $(if ($mounted) { $true,$false } else { $false })) {
                $foe = $u.$(if ($mounted) { 't-close' } else { 't-far' }).id
                $body = if ($step -cne 'settle') { 'ownerMount' } elseif ($who -ceq 'rider') { 'riderMount' } else { 'rider' }
                $c = [pscustomobject]@{
                    module='980f03cb-a29f-4ed1-9903-086f5ab23328'; refusals=1
                    subject=[pscustomobject]@{frame=$row.done.f; id=$u.$who.id; paired=$mounted; cavalier=$(if ($who -ceq 'rider') {5} else {0})}
                    actor=$(if ($attacks) {$u.$who.id} else {$foe}); target=$(if ($attacks) {$foe} else {$u.$who.id})
                    provider=$u.$body.id; master=$(switch ($body) { 'ownerMount' {$u.owner.id} 'riderMount' {$u.rider.id} default {$null} })
                    weapon=$(if (!$attacks) {'1'*32} elseif ($who -ceq 'rider') {'6fd0a849531617844b195f452661b2cd'} else {'2'*32})
                    raw=30; effective=30; excluded=@(7,7); partner=$false; providerPaired=$false; at=@(4,0,0); body=@(7,0,0); foe=@(10,0,0)
                }
                if ($step -ceq 'clear') { $c.raw = 16; $c.effective = 0; $c.body = @(7,0,5) }
                # A seat 0.47 m before the Horse's own position. Behind the rider the Horse is only High cover, and that refuses too.
                if ($mounted) { $c.at = if ($who -ceq 'rider') { @(0.47,1.4,0) } else { @(0,0,0) }; $c.body = @(3,0,0); $c.foe = @(6,0,0) }
                if ($step -ceq 'settle') {
                    $c.at[0] += 4; $c.body = if ($who -ceq 'rider') { @(4,0,0) } else { @(4.47,1.4,0) }
                    $c.raw = if ($who -ceq 'rider') { 16 } elseif ($attacks) { 0 } else { 30 }; $c.effective = 0; $c.excluded = @(7,$(if ($c.raw) { 8 } else { 7 })); $c.partner = $true; $c.providerPaired = $true
                }
                $c
            }
        })
        $samples[$step] = $rows
        $row.result | Add-Member -NotePropertyName cover -NotePropertyValue $rows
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
Reject-Pair 'PF2 identity' { param($c) $c.clear[0].module='wrong' }
Reject-Pair 'PF2 opportunity refusal' { param($c) $c.settle[0].refusals=0 }
Reject-Pair 'sample frame' { param($c) $c.settle[0].subject.frame++ }
Reject-Pair 'Not one cover sample' { param($c) $c.'foot-cover'[0].target=$c.clear[0].target }
Reject-Pair 'Not one cover sample' { param($c) $c.'foot-cover'[0].actor=$c.settle[0].actor }
Reject-Pair 'Not one cover sample' { param($c) $c.settle[0].target=$c.clear[0].target }
Reject-Pair 'Not one cover sample' { param($c) $x=$c.settle[0]; foreach ($k in 'actor','target') { $x.$k=$c.settle[1].$k } }
Reject-Pair 'Wrong number of cover samples' { param($c,$p) (Get-KmcPlanRow $p 'settle').result.cover=@($c.settle[0..2]) }
Reject-Pair 'Wrong number of cover samples' { param($c,$p) (Get-KmcPlanRow $p 'clear').result.cover=@($c.clear[0],$c.clear[0]) }
Reject-Pair 'subject' { param($c) $c.'foot-cover'[0].subject.id=$c.clear[0].subject.id }
Reject-Pair 'class' { param($c) $c.clear[0].subject.cavalier=1 }
Reject-Pair 'provider' { param($c) $c.settle[0].provider=$c.clear[0].provider }
Reject-Pair 'master' { param($c) $c.'stock-cover'[0].master=$c.settle[0].master }
Reject-Pair 'relationship' { param($c) $c.settle[0].providerPaired=$false }
Reject-Pair 'relationship' { param($c) $c.settle[2].partner=$false }
Reject-Pair 'relationship' { param($c) $c.between[1].partner=$true }
Reject-Pair 'relationship' { param($c) $c.'foot-cover'[0].subject.paired=$true }
Reject-Pair 'Invalid PF2 mask' { param($c) $c.clear[0].raw=32 }
Reject-Pair 'Invalid exclusion count' { param($c) $c.settle[0].excluded=@(-1,0) }
Reject-Pair 'Missing at position' { param($c) $c.settle[3].at=$null }
Reject-Pair 'clear baseline' { param($c) $c.clear[0].effective=14 }
Reject-Pair 'same hostile weapon' { param($c) $c.clear[0].weapon='2'*32 }
Reject-Pair 'Different at position' { param($c) $c.'foot-cover'[0].at[0]++ }
Reject-Pair 'Different foe position' { param($c) $c.'foot-cover'[0].foe[1]++ }
Reject-Pair 'Different cover position' { param($c) $c.'foot-cover'[0].body[2]++ }
Reject-Pair 'unrelated cover contribution' { param($c) $c.'stock-cover'[0].effective=17 }
Reject-Pair 'same provider mask' { param($c) $c.'foot-cover'[0].raw=0 }
Reject-Pair 'same cover' { param($c) $c.'foot-cover'[0].effective=0 }
foreach ($i in 0..3) {
    Reject-Pair 'lost its cover beside the mounted pair' { param($c) $c.between[$i].effective=0 }
    Reject-Pair 'lost its cover beside the mounted pair' { param($c) $c.between[$i].raw=$c.between[$i].effective=16 }
    # Two is the Horse's own attack, on which the rider is no cover in Proper Flanking 2 itself.
    Reject-Pair 'exclusion of the mounted partner' { param($c) $c.settle[$i].raw=$(if ($i -eq 2) { 16 } else { 0 }) }
    # High alone still refuses an opportunity attack.
    Reject-Pair 'exclusion of the mounted partner' { param($c) $c.settle[$i].effective=16 }
    # The partner was never asked: nothing to exclude, so nothing shown.
    Reject-Pair 'exclusion of the mounted partner' { param($c) $c.settle[$i].excluded=@(7,$(if ($i -eq 2) { 8 } else { 7 })) }
    Reject-Pair 'exclusion of the mounted partner' { param($c) $c.settle[$i].excluded=@(7,9) }
}
Reject-Pair 'same melee weapon' { param($c) $c.settle[0].weapon='1'*32 }
Write-Output "TOTAL PASS=$script:pass FAIL=$script:fail"
if ($script:fail -or !$script:pass) { exit 1 }
