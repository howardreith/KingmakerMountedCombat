[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# The native plan mounted-archery, played offline on the compiled product: its own reader, in a world where every attack bonus is worked out once, in one
# where it is worked out before the roll's body too (what Proper Flanking 2 does), and on altered records. Offline only; it launches nothing.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier/Start-CavalierGate.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierPlanProbe.cs
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output "    PASS $Name" } else { $script:fail++; Write-Output "    FAIL $Name" } }
$run = 'cav08-plan-mounted-archery-01'
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-archery-' + [Guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($folder)
# The game's list of its mods as RuntimeLoaderInventory writes it, bound by the run's artifact list.
function Set-Mods([scriptblock]$Edit, [switch]$Unbound) {
    $mods = [pscustomobject]@{ runId = $run; commit = 'a' * 40; dllSha256 = 'b' * 64; status = 'PASS'; observations = [pscustomobject]@{ modEntries = @([pscustomobject]@{ id = 'ProperFlanking2'; active = $true; enabled = $true }); loadedAssemblies = @([pscustomobject]@{ name = 'ProperFlanking20' }) } }
    if ($Edit) { $null = & $Edit $mods }
    $path = Join-Path $folder 'runtime-loader-inventory.json'; [IO.File]::WriteAllText($path, (ConvertTo-Json $mods -Depth 6))
    $sha = if ($Unbound) { 'c' * 64 } else { (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant() }
    [IO.File]::WriteAllText((Join-Path $folder 'runtime-artifacts.json'), (ConvertTo-Json @{ artifacts = @(@{ relativePath = 'runtime-loader-inventory.json'; sha256 = $sha }) } -Depth 4))
}
# Every failed check of one record; none when the reader accepts it.
function Read-Record([string]$Json, [scriptblock]$Edit) {
    $o = ConvertFrom-Json -InputObject $Json; $o.request | Add-Member -NotePropertyName evidenceRoot -NotePropertyValue $folder; $p = $o.game.cavalierIsolatedCold.combatFixture.plan
    if ($Edit) { $null = & $Edit $p }
    try { $null = Assert-KmcCavalierPlanEvidence $o.request $o.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $o.game $o.request; return } catch { return @($_.Exception.Message.Substring($_.Exception.Message.IndexOf(': ') + 2) -split ' \|\| ') }
}
function Refused([string]$Json, [string[]]$Why, [string]$Name, [scriptblock]$Edit) {
    $got = @(Read-Record $Json $Edit); $wrong = @($got | Where-Object { $line = $_; @($Why | Where-Object { $line -clike "*$_*" }).Count -eq 0 })
    Check ($got.Count -eq $Why.Count -and $wrong.Count -eq 0) ("refused: $Name" + $(if ($got.Count -ne $Why.Count -or $wrong.Count) { ' -- ' + $(if ($got.Count) { $got -join ' || ' } else { 'ACCEPTED' }) }))
}
function At($Plan, [string]$Step, [string]$Kind) { return @($Plan.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq $Kind })[0] }
function Row($Plan, [string]$Step) { return @($Plan.steps | Where-Object { $_.id -ceq $Step })[0] }
function Entries($Json, [string]$Step) { return @((At (ConvertFrom-Json -InputObject $Json).game.cavalierIsolatedCold.combatFixture.plan $Step 'roll').sources | ForEach-Object { "$($_.v)" }) -join ',' }
try {
    Set-Mods
    # One calculation for each roll: the penalty is in the roll, and the reader accepts it.
    $once = New-KmcPlanSample $kmc $run ''; $lines = @([CavalierChassisProbe]::ArcheryLines)
    $why = @(Read-Record $once $null); $reports = @((ConvertFrom-Json -InputObject $once).reports)
    Check ($why.Count -eq 0 -and $reports.Count -eq 0) ('with one calculation for each roll the reader accepts the run' + $(if ($why.Count) { ' -- ' + ($why -join ' || ') } elseif ($reports.Count) { ' -- ' + ($reports -join ' || ') }))
    Check ((@('shot-foot','shot-ride','shot-one','shot-two' | ForEach-Object { $_ + '=' + (Entries $once $_) }) -join ' ') -ceq 'shot-foot= shot-ride=-4 shot-one= shot-two=-4') 'and the four rolls hold: none on foot, -4, none after one move, -4'
    Check ($lines.Count -eq 3 -and @($lines | Where-Object { $_ -clike '*;contribution=-4;*' }).Count -eq 2) 'the product''s service itself judged the three mounted shots'
    # A calculation before the roll's body too: whatever the product build does with it, the reader judges the roll. 0.2.29 loses the penalty.
    $early = New-KmcPlanSample $kmc $run 'bonus-early'; $lines = @([CavalierChassisProbe]::ArcheryLines)
    Refused $early @('row C (real time, after the ride): the attack roll holds the mounted movement penalty 0 times, not once (-4).','row B (turn-based, more than one move): the attack roll holds the mounted movement penalty 0 times, not once (-4).') 'with an early calculation the product of 0.2.29 loses both penalties, and the reader names the two rows'
    Check (@($lines | Where-Object { $_ -clike '*;contribution=-4;*' }).Count -eq 2) 'while the product''s own log line still claims -4 for both'
    # The rule on altered records.
    foreach ($bad in @(@('shot-ride','C'),@('shot-two','B'))) {
        Refused $once @("row $($bad[1]) (*2 times, not once (-4).") "the penalty of $($bad[0]) entered twice" { param($p) $r = At $p $bad[0] 'roll'; $r.sources = @($r.sources) + @($r.sources) }
        Refused $once @("row $($bad[1]) (*holds -2 of*not -4.") "$($bad[0]) with -2" { param($p) (At $p $bad[0] 'roll').sources[0].v = -2 }
    }
    foreach ($bad in @(@('shot-foot','D'),@('shot-one','A'))) { Refused $once @("row $($bad[1]) (*(-4), and none is due.") "the penalty in $($bad[0])" { param($p) (At $p $bad[0] 'roll').sources = @([pscustomobject]@{ v = -4; s = 'KMC_MountedRangedMovement_Label:' }) } }
    # A faulty setup never reads as a fault of the rule.
    Refused $once @('UNQUALIFIED the mount moved for only*shot-ride') 'a ride too short in time' { param($p) foreach ($id in 'ride-out','ride-again') { (Row $p $id).result.walks[0][0][1] = 0.5 } }
    Refused $once @('UNQUALIFIED the mount moved for only*shot-ride') 'a ride that ended long before the shot' { param($p) foreach ($id in 'ride-out','ride-back') { (Row $p $id).t -= 6 }; $p.steps[9].t -= 6; $p.steps[8].t -= 6; foreach ($id in 'spawn-ride','ready-ride','ride-out') { (Row $p $id).done.t -= 6 } }
    Refused $once @('UNQUALIFIED ride-back is no ride') 'a ride that never happened' { param($p) (Row $p 'ride-back').result.walks[0][0][0] = 0.2 }
    Refused $once @('UNQUALIFIED the mount used 3.2 s*shot-two') 'a second move of the mount that was too short' { param($p) @((Row $p 'shot-two').before | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = 3.2 }
    Refused $once @('UNQUALIFIED the mount used 3.4 s*shot-one') 'more than one move before the shot of row A' { param($p) @((Row $p 'shot-one').before | Where-Object { $_.unit -ceq 'riderMount' })[0].actions[1] = 3.4 }
    Refused $once @('UNQUALIFIED shot-two is not in the turn') 'the ride and the shot in two turns' { param($p) $e = At $p 'shot-two' 'roll'; $e.turn = @(($e.turn[0] + 1), 'rider', $e.turn[2]) }
    Refused $once @('UNQUALIFIED shot-one is not the rider''s own shot') 'another weapon' { param($p) (At $p 'shot-one' 'attack').weapon = 'StandardLongsword:6fd0a849531617844b195f452661b2cd' }
    # The proof that the mod is there.
    foreach ($bad in @(@('not active', { param($m) $m.observations.modEntries[0].active = $false }),@('not active', { param($m) $m.observations.modEntries = @() }),@('not active', { param($m) $m.observations.loadedAssemblies = @() }),@('has another runId', { param($m) $m.runId = 'cav08-plan-mounted-archery-02' }),@('has another dllSha256', { param($m) $m.dllSha256 = 'd' * 64 }))) {
        Set-Mods $bad[1]; Refused $once @('case Proper Flanking 2 is active in this game: UNQUALIFIED*' + $bad[0]) "a list of mods whose proof fails ($($bad[1].ToString().Trim()))" }
    Set-Mods $null -Unbound; Refused $once @('UNQUALIFIED the list of mods is not the one this run wrote') 'a list of mods the run did not bind'
    [IO.File]::Delete((Join-Path $folder 'runtime-loader-inventory.json')); Refused $once @('UNQUALIFIED the game left no list of its mods') 'no list of mods'
} finally { Remove-Item -LiteralPath $folder -Recurse -Force }
Write-Output ("  Mounted archery plan: PASS=$($script:pass) FAIL=$($script:fail), offline checks only")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
