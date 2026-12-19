[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 04C focused gate (charter C04C-1 to C04C-3). Offline only; not native evidence.
#  1. The exact production rules (CavalierChargeRules.cs) compiled from source.
#  2. The compiled product's archetype applied level by level by the genuine native ProgressionData.
#  3. The compiled product's Transfixing Charge on the genuine event bus of the genuine native damage rule (CavalierChargeProbe.cs).
# Real level-up screens, retraining in both directions and real strikes are native scenarios with their own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierChargeRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierChargeRules]
Check ($R::ChargeMultiplier($true, $false) -eq 3 -and $R::ChargeMultiplier($true, $true) -eq 4) 'C04C-3 triple damage, quadruple with a longspear'
Check ($R::CombinedMultiplier($R::ChargeMultiplier($true, $true), 3) -eq 6 -and $R::CombinedMultiplier($R::ChargeMultiplier($true, $false), 2) -eq 4) 'C04C-3 a x3 longspear critical is x6, a x2 weapon critical x4'
. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierChargeProbe.cs
Check ([CavalierChassisProbe]::RunGendarmeRegistration($kmc) -eq 0) 'the compiled product''s Gendarme registration probe passed'
Check ([CavalierChargeProbe]::RunGendarme($kmc) -eq 0) 'the compiled product''s Transfixing Charge damage probe passed'
Write-Output ("  Cavalier Gendarme: PASS=$($script:pass) FAIL=$($script:fail); offline rules, native archetype application and native damage arithmetic, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
