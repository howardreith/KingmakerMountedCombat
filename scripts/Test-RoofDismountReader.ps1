# The roof of runtime/BearBoarCold.ps1 belongs to one declared loading run (save plan bearboar-bear-saveroof). Every other run, an ordinary area change
# among them, gets off without one and is refused if it shows one. On made-up evidence; offline, needs no game.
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
function Copy-Json($Value) { return (ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $Value -Depth 20 -Compress)) }

$roofRun = 'cav08-bearboar-cold-bear-saveroof-04'; $openRun = 'cav08-bearboar-cold-bear-save-04b'
Good 'only the loads of the roof''s own save plan are roof runs' {
    foreach ($id in $roofRun, "${roofRun}c") { if (-not (Test-KmcRoofRun $id)) { throw $id } }
    foreach ($id in $openRun, 'cav08-bearboar-cold-boar-savetimed-01', 'cav08-plan-bearboar-bear-saveroof-04', 'cav08-plan-horse-point-01', '') { if (Test-KmcRoofRun $id) { throw $id } }
}
function New-Request([string]$Run, [bool]$Roof, [string]$Transfer) {
    return Copy-Json @{ runId = $Run; cavalierCold = @{ producerRunId = (Get-KmcBearBoarProducer $Run); mainId = 'a'; ownerId = 'b'; petId = 'c' }
        bearBoarCold = @{ riderId = 'd'; mountId = 'e'; profileId = 'medium-humanoid-bear-v1'; waitSeconds = 0; expect = 'restored'; transfer = $Transfer; roof = $Roof } }
}
Good 'the request of a roof run' { Assert-KmcBearBoarColdRequest (New-Request $roofRun $true 'carry') }
Good 'the request of an ordinary area change' { Assert-KmcBearBoarColdRequest (New-Request $openRun $false 'carry') }
Good 'the request of a load that stays where it is' { Assert-KmcBearBoarColdRequest (New-Request $openRun $false 'none') }
$own = 'gets off under a roof'
Refused 'an ordinary area change that asks for a roof' $own { Assert-KmcBearBoarColdRequest (New-Request $openRun $true 'carry') }
Refused 'a roof run without its roof' $own { Assert-KmcBearBoarColdRequest (New-Request $roofRun $false 'carry') }
Refused 'a roof run that stays where it is' $own { Assert-KmcBearBoarColdRequest (New-Request $roofRun $true 'none') }
Refused 'a request that does not say' 'selection' { $q = New-Request $openRun $false 'carry'; $q.bearBoarCold.PSObject.Properties.Remove('roof'); Assert-KmcBearBoarColdRequest $q }

# The numbers of job 52239909411: the slab's top at 17.56 m over a floor at 13.79 m.
$record = @{ roof = @{ forced = $true; top = 17.557; bottom = 17.157 }; dismount = @{ rider = 'd'; place = @{ unit = 'd'; found = @(1.0, 17.557, 1.0); floor = 13.79; surfaces = @(14.24); corrected = $true } }
    ground = @(@{ when = 'set down'; rider = @(1.0, 13.79, 1.0); drawn = @(1.0, 13.79, 1.0); surface = 13.8 }, @{ when = 'walked'; rider = @(7.0, 13.9, 1.0); drawn = @(7.0, 13.9, 1.0); surface = 13.8; goal = @(7.2, 13.9, 1.0); result = 'Success' }) }
function Read-Roof([bool]$Declared, [scriptblock]$Change) { $b = Copy-Json $record; if ($Change) { . $Change }; Assert-KmcColdRoof ([pscustomobject]@{ roof = $Declared; transfer = 'carry' }) $b }
Good 'a rider set down under the declared roof' { Read-Roof $true }
Good 'an ordinary area change without a roof' { Assert-KmcColdRoof ([pscustomobject]@{ roof = $false; transfer = 'carry' }) (Copy-Json @{ dismount = @{ rider = 'd' } }) }
Refused 'a roof in an ordinary area change' 'declares none' { Read-Roof $false }
Refused 'a walk under a roof in an ordinary area change' 'declares none' { Read-Roof $false { $b.PSObject.Properties.Remove('roof') } }
Good 'an ordinary area change whose place on the open ground is recorded' { Read-Roof $false { foreach ($n in 'roof','ground') { $b.PSObject.Properties.Remove($n) }; $b.dismount.place.found[1] = 13.8; $b.dismount.place.corrected = $false } }
Refused 'a corrected roof that only the place shows' 'got off under a roof' { Read-Roof $false { foreach ($n in 'roof','ground') { $b.PSObject.Properties.Remove($n) } } }
Refused 'a kept roof that only the place shows' 'got off under a roof' { Read-Roof $false { foreach ($n in 'roof','ground') { $b.PSObject.Properties.Remove($n) }; $b.dismount.place.corrected = $false } }
Good 'a platform the game knows as ground' { Read-Roof $false { foreach ($n in 'roof','ground') { $b.PSObject.Properties.Remove($n) }; $b.dismount.place.corrected = $false; $b.dismount.place.found[1] = 3.0; $b.dismount.place.floor = 0.0; $b.dismount.place.surfaces = @(3.0) } }
Refused 'a kept roof over ground the game knows' 'got off under a roof' { Read-Roof $false { foreach ($n in 'roof','ground') { $b.PSObject.Properties.Remove($n) }; $b.dismount.place.corrected = $false; $b.dismount.place.surfaces = @(13.8) } }
Good 'a pair whose growth ran out, with no order to get off' { Read-Roof $false { foreach ($n in 'roof','ground','dismount') { $b.PSObject.Properties.Remove($n) } } }
Refused 'a corrected place on the open ground' 'got off under a roof' { Read-Roof $false { foreach ($n in 'roof','ground') { $b.PSObject.Properties.Remove($n) }; $b.dismount.place.found[1] = 13.8 } }
Refused 'a roof run without a roof' 'did not put a roof' { Read-Roof $true { $b.PSObject.Properties.Remove('roof') } }
Refused 'a place the roof did not touch' 'Not exercised' { Read-Roof $true { $b.dismount.place.found[1] = 13.79 } }
Refused 'the roof kept as the place' 'it was kept' { Read-Roof $true { $b.dismount.place.corrected = $false } }
Refused 'a rider on the roof' 'not under the roof' { Read-Roof $true { $b.ground[0].rider[1] = 17.56 } }
Refused 'a rider drawn on the roof' 'not under the roof' { Read-Roof $true { $b.ground[1].drawn[1] = 17.56 } }
Refused 'another unit''s place' 'its own rider' { Read-Roof $true { $b.dismount.place.unit = 'x' } }
Refused 'no walk' 'walked' { Read-Roof $true { $b.ground = @($b.ground[0]) } }
Refused 'a walk that ends elsewhere' 'from its goal' { Read-Roof $true { $b.ground[1].goal[0] = 9.0 } }

Good 'the game side declares and builds it the same way' {
    $at = { param($File) [IO.File]::ReadAllText((Join-Path $PSScriptRoot "../src/KingmakerMountedCombat/Diagnostics/$File")).Replace("`r", '') }
    $protocol = & $at 'RuntimeProtocol.cs'; $driver = & $at 'RuntimeAutomationHost.BearBoarCold.cs'
    if (-not $protocol.Contains('selection.Roof != (producer != null && producer.Contains("-saveroof-")) || selection.Roof && selection.Transfer != "carry"')) { throw 'RuntimeProtocol.cs' }
    if (-not $driver.Contains('if (selection.Roof) { roof = BearBoarRoof(') -or ([regex]::Matches($driver, 'BearBoarRoof\(')).Count -ne 2) { throw 'RuntimeAutomationHost.BearBoarCold.cs' }
}
Write-Output "Roof reader: $script:passed checks passed."
