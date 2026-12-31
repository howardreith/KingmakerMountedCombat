# The reader of the plan retrain-next (runtime/cavalier-plans/retrain-next.assert.ps1) on made-up runs: it accepts a sound one and names each defect. Offline.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
function Case([string]$Name, [scriptblock]$Body) { & $Body }
$reader = Join-Path $PSScriptRoot 'runtime/cavalier-plans/retrain-next.assert.ps1'
$selection = Get-KmcCavalierPlanSelection 'cav08-plan-retrain-next-01'   # the tracked plan at its reviewed hash, valid for the engine
if ($selection.name -cne 'retrain-next') { throw 'FAIL the plan is not the reviewed one' }
function New-Retraining([string]$Id, [string]$Class, [string]$Old, [string]$New) {
    return @{ id = $Id; do = 'retrain'; result = @{ mount = @($Old, $New); button = @(4, 4); levels = @(@{ nextLevel = 1; class = $Class }, @{ nextLevel = 2; class = $Class })
        nextLevels = @(@{ level = 2; linked = $New; copy = $New; row = $true; click = $true }) } }
}
$healthy = ConvertTo-Json -Depth 8 -Compress -InputObject @{ events = @(); steps = @((New-Retraining 'to-lion' 'CavalierClass' 'horse-one' 'horse-two'), (New-Retraining 'to-druid' 'DruidClass' 'horse-two' 'cat')) }
$passed = 0
function Test-Retraining([string]$What, [string]$Refusal, [scriptblock]$Change = { }) {
    $run = ConvertFrom-Json -InputObject $healthy; & $Change
    $said = $null; try { [void](& $reader $run) } catch { $said = $_.Exception.Message }
    if (($Refusal -and [string]$said -cnotlike "*$Refusal*") -or (-not $Refusal -and $null -ne $said)) { throw "FAIL ${What}: $(if ($null -eq $said) { 'accepted' } else { $said })" }
    $script:passed++; Write-Output "PASS $What"
}
function Row([string]$Id) { return @($run.steps | Where-Object { $_.id -ceq $Id })[0].result }
Test-Retraining 'a sound run' ''
Test-Retraining 'a second level opened without a link' 'to-lion opened level 2 without the link to the new animal (linked)' { (Row 'to-lion').nextLevels[0].linked = $null }
Test-Retraining 'a window that copied the character too early' 'to-druid opened level 2 without the link to the new animal (copy)' { (Row 'to-druid').nextLevels[0].copy = $null }
Test-Retraining 'a link to the animal he gave up' 'to-druid opened level 2 without the link to the new animal (linked)' { (Row 'to-druid').nextLevels[0].linked = 'horse-two' }
Test-Retraining 'a retraining that kept the animal' 'to-lion brought no new animal' { (Row 'to-lion').mount = @('horse-one', 'horse-one') }
Test-Retraining 'a retraining without a new animal' 'to-druid brought no new animal' { (Row 'to-druid').mount = @('horse-two', $null) }
Test-Retraining 'a retraining to level 1 alone' 'to-lion opened 0 further levels' { (Row 'to-lion').nextLevels = @() }
Test-Retraining 'another class than Druid' 'did not take two levels of Druid' { (Row 'to-druid').levels[1].class = 'CavalierClass' }
Test-Retraining 'Cavalier barred when the level opens' 'Cavalier is barred for the level after the Druid''s first (row)' { (Row 'to-druid').nextLevels[0].row = $false }
Test-Retraining 'Cavalier barred when it is clicked' 'Cavalier is barred for the level after the Druid''s first (click)' { (Row 'to-druid').nextLevels[0].click = $false }
Test-Retraining 'a reading that never came' 'Cavalier is barred for the level after the Druid''s first (click)' { (Row 'to-druid').nextLevels[0].click = $null }
Test-Retraining 'a bar without the button at the start' 'There was no Mount button before to-lion' { (Row 'to-lion').button = @(-1, 4) }
Test-Retraining 'a button that did not come back' 'was at 4 before to-druid and is at -1 now' { (Row 'to-druid').button = @(4, -1) }
Test-Retraining 'a button in another place' 'was at 4 before to-lion and is at 7 now' { (Row 'to-lion').button = @(4, 7) }
Test-Retraining 'a bar nobody read' 'to-druid did not read the bar' { (Row 'to-druid').button = @(4) }
Write-Output "SUMMARY PASS=$passed FAIL=0"
