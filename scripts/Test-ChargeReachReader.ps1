param([string[]]$StoredResult = @())
# The reader of bearboar-bear-charges: a strike in the last 5 cm of a charge is judged from the recorded distance, not from what the record says of itself.
# Offline, on made-up records; -StoredResult reads runtime-game-result.json files of real runs of that plan with the same reader.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime\CavalierPlan.ps1')
$passed = 0
function Case([string]$Name, [scriptblock]$Body) { & $Body }
function Read-Charges($Run) { & (Join-Path $PSScriptRoot 'runtime\cavalier-plans\bearboar-bear-charges.assert.ps1') $Run }
# Eight charges; the mount strikes at $Distance in the first and well inside its reach in the others.
function New-Charges([double]$Distance, [hashtable]$Change = @{}) {
    $steps = @(); $events = @(); $n = 0
    foreach ($i in 1..8) {
        $gap = $(if ($i -eq 1) { $Distance } else { 2.31 })
        $follow = @{ strike = 'delivered'; distance = $gap; measured = 'mount strike'; reach = 2.42; within = ($gap -le 2.42); allowance = 0.05; allowanceUsed = ($gap -gt 2.37 -and $gap -le 2.42) }
        if ($i -eq 1) { foreach ($key in $Change.Keys) { $follow[$key] = $Change[$key] } }
        $steps += [pscustomobject]@{ id = "charge-$i"; result = [pscustomobject]@{ acted = $true; follow = [pscustomobject]$follow } }
        foreach ($by in 'rider','riderMount') { $n++; $events += [pscustomobject]@{ n = $n; k = 'attack'; step = "charge-$i"; by = $by; opportunity = $false } }
    }
    return [pscustomobject]@{ steps = $steps; events = $events }
}
function Test-Charges([string]$What, $Run, [string]$Refusal) {
    $said = $null; try { Read-Charges $Run } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
Test-Charges 'a strike 1.1 mm beyond the ordinary reach' (New-Charges 2.3711) ''
Test-Charges 'a strike in the middle of the five centimetres' (New-Charges 2.411) ''
Test-Charges 'eight strikes inside the ordinary reach prove nothing' (New-Charges 2.36) 'Not exercised'
Test-Charges 'a strike 0.9 mm beyond is too close to tell' (New-Charges 2.3709) 'Not exercised'
Test-Charges 'a record that only claims the allowance' (New-Charges 2.3695 @{ allowanceUsed = $true }) 'says of its allowance'
Test-Charges 'a record that denies the allowance it used' (New-Charges 2.41 @{ allowanceUsed = $false }) 'says of its allowance'
Test-Charges 'a strike half a millimetre beyond the allowance that claims to be within' (New-Charges 2.4205 @{ within = $true }) 'says of its allowance'
Test-Charges 'another tolerance than 5 cm' (New-Charges 2.41 @{ allowance = 0.06 }) 'an allowance of 0.06 m'
Test-Charges 'the place where the charge ended instead of the mount''s strike' (New-Charges 2.41 @{ measured = 'charge end' }) 'does not measure the mount''s own strike'
$lost = New-Charges 2.41; $lost.events = @($lost.events | Where-Object { $_.step -cne 'charge-3' -or $_.by -cne 'riderMount' }); Test-Charges 'a charge without the mount''s strike' $lost '0 of the Bear'
$twice = New-Charges 2.41; $twice.events += [pscustomobject]@{ n = 99; k = 'attack'; step = 'charge-3'; by = 'riderMount'; opportunity = $false }; Test-Charges 'a charge with two strikes of the mount' $twice '2 of the Bear'
foreach ($path in $StoredResult) {
    $run = (Get-Content -Raw -LiteralPath $path | ConvertFrom-Json).cavalierIsolatedCold.combatFixture.plan
    Test-Charges "stored run $path" $run ''
    foreach ($i in 1..8) { $f = (Get-KmcPlanRow $run "charge-$i").result.follow; Write-Output ('    charge-{0}: {1:N6} m, ordinary reach {2:N6} m, {3}' -f $i, [double]$f.distance, ([double]$f.reach - [double]$f.allowance), $(if ([double]$f.distance -gt [double]$f.reach - [double]$f.allowance + 0.001) { 'beyond it' } else { 'inside' })) }
}
Write-Output "CHARGE REACH READER PASS=$passed FAIL=0 (offline)"
