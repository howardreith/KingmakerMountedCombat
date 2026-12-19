[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 04B focused gate (charter C04B-1 to C04B-3). Offline only; not native evidence.
#  1. The exact production rules (CavalierChargeRules.cs) compiled from source.
#  2. The compiled product's registration on genuine Kingmaker blueprint types.
#  3. The compiled product's capstone component subscribed on the genuine event bus of the genuine native damage rule, with
#     genuine target immunities and damage reduction; the save's, duration's and maneuver's dice are stubbed by name in the probe.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierChargeRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierChargeRules]
Check (-not $R::HasCapstone(19, $true) -and $R::HasCapstone(20, $true) -and -not $R::HasCapstone(20, $false)) 'C04B-1 the capstone at 20, not 19, and only with its feature'
Check ($R::ChargeMultiplier($false, $false) -eq 2 -and $R::ChargeMultiplier($false, $true) -eq 3) 'C04B-1 double damage, triple with a longspear'
foreach ($m in 2, 3) { foreach ($k in 1..4) { Check ($R::CombinedMultiplier($m, $k) -eq ($m + $k - 1)) "C04B-1 charge x$m with weapon x$k is x$($R::CombinedMultiplier($m, $k))" } }
Check ($R::SupremeDifficultyClass(20) -eq 30 -and $R::SupremeDifficultyClass(25) -eq 35) 'C04B-2 DC 10 + the current base attack bonus'
. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierChargeProbe.cs
Check ([CavalierChassisProbe]::RunSupremeRegistration($kmc) -eq 0) 'the compiled product''s Supreme Charge registration probe passed'
Check ([CavalierChargeProbe]::RunSupreme($kmc) -eq 0) 'the compiled product''s Supreme Charge damage and critical probe passed'
Write-Output ("  Cavalier Supreme Charge: PASS=$($script:pass) FAIL=$($script:fail); offline rules, registration, native damage arithmetic and critical effects, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
