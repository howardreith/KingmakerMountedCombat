[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 07B focused gate (charter C07B-1 to C07B-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierFlameRules.cs) compiled from source.
#  2. The compiled product's Foolhardy Rush, Daunting Success and Blaze of Glory driven by genuine Kingmaker initiative, flat-footed, buff,
#     attack and damage events with the product's own immediate-action accounting (scripts/cavalier/CavalierBlazeProbe.cs and
#     CavalierFlameProbe.cs, which name every stub).
# The real turn order, movement, charge path, terrain areas and skill rolls are the milestone's native runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierFlameRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierFlameRules]

foreach ($die in 1..20) { Check ($R::GrantsRush($die) -eq ($die -ge 11)) "C07B-1 natural $die -> $($R::GrantsRush($die))" }
Check ($R::SpeedBonusFeet -eq 10) 'C07B-1 and C07B-3 +10 feet'
foreach ($charisma in -5..8) { $expected = [Math]::Max(1, $charisma); Check ($R::BlazeRounds($charisma) -eq $expected) "C07B-3 Charisma modifier ${charisma}: $expected round(s)" }
$wrong = 0
foreach ($bits in 0..31) {
    $f = @(0..4 | ForEach-Object { ($bits -band (1 -shl $_)) -ne 0 })
    $expected = if ($f[0] -and $f[1] -and -not $f[2] -and $f[3] -and -not $f[4]) { 2 } else { 0 }
    if ($R::ChargeTopUp($f[0], $f[1], $f[2], $f[3], $f[4]) -ne $expected) { $wrong++ }
}
Check ($wrong -eq 0) 'C07B-3 the top-up is 2 only for a first melee charge attack that is no attack of opportunity and not already raised (32 combinations)'

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierFlameProbe.cs, CavalierBlazeProbe.cs
Check ([CavalierChassisProbe]::RunBlaze($kmc) -eq 0) 'the compiled product''s Foolhardy Rush, Daunting Success and Blaze of Glory probe passed'
Write-Output ("  Cavalier Blaze of Glory: PASS=$($script:pass) FAIL=$($script:fail); offline rules and behavior on native rule types, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
