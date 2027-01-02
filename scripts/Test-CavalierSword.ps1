[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 05A focused gate, Order of the Sword (charter C05A-1 to C05A-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierSwordRules.cs) compiled from source.
#  2. The compiled product (scripts/cavalier/CavalierSwordProbe.cs): registration on genuine Kingmaker blueprint types, and the registered
#     components on genuine character statistics, rules, rulebook, event bus, resource pool and level-up state. The probe names its stubs:
#     dice, Armor Class, concealment, hostility, unit state, and the delivery of damage to hit points.
# The level-up screens, the mark buff's real life, the swift action, a saved game, rest and a real mounted charge are native runs of their own.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierSwordRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierSwordRules]
foreach ($level in 1..20) {
    $b = 1 + [int][Math]::Floor($level / 4)
    Check ($R::ChallengeAttackBonus($level, $true, $true) -eq $b -and $R::ChallengeAttackBonus($level, $false, $true) -eq 0 -and $R::ChallengeAttackBonus($level, $true, $false) -eq 0) "C05A-1 level $level +$b against the mark while mounted, else nothing"
}
Check ((@(1, 4, 20) | ForEach-Object { $R::ChallengeAttackBonus($_, $true, $true) }) -join ',' -ceq '1,2,6') 'C05A-1 +1/+2/+6 at 1/4/20'
Check ($R::ChallengeAttackBonus(0, $true, $true) -eq 0 -and $R::ChallengeAttackBonus(25, $true, $true) -eq 6) 'C05A-1 nothing without a cavalier level; never above the level 20 value'
Check ($R::HonorBonus -eq 2 -and $R::HonorAlignments.Count -eq 9 -and @($R::HonorAlignments | Select-Object -Unique).Count -eq 9 -and ($R::HonorSaves -join ',') -ceq 'Fortitude,Reflex,Will') 'C05A-1 +2, nine alignments, three saves'
Check ($R::MasteryDamage(5, $true) -eq 5 -and $R::MasteryDamage(-2, $true) -eq -2 -and $R::MasteryDamage(5, $false) -eq 0) 'C05A-2 the mount''s Strength modifier as it is, only on the qualifying strike'
Check ($R::KnightsBonus(4) -eq 4 -and $R::KnightsBonus(-2) -eq 0 -and $R::KnightsConfirmationBonus -eq 4 -and $R::KnightsDailyUses -eq 1) 'C05A-3 +C never negative; +4 to confirm; once per day'

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs
$patches = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\MountedPatchController.cs'))
foreach ($native in @([Kingmaker.UnitLogic.Class.LevelUp.Actions.SelectFeature].GetMethod('Check'), [Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState].GetMethod('CanSelectAnything'),
    [Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionViewState].GetMethod('RefreshCanSelectState'))) {
    Check ($patches.Contains(('"{0}", 0x{1:X8},' -f $native.Name, $native.MetadataToken))) "C05A-2 the patch of $($native.DeclaringType.Name).$($native.Name) names the installed method"
}
Check ([CavalierChassisProbe]::RunSword($kmc) -eq 0) 'the compiled product''s Order of the Sword probe passed'
Write-Output ("  Cavalier Order of the Sword: PASS=$($script:pass) FAIL=$($script:fail); offline rules, registration and component behaviour, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
