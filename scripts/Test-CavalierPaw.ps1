[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 06B focused gate, Order of the Paw (charter C06B-1 to C06B-4). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierPawRules.cs) compiled from source, every level.
#  2. The compiled product (scripts/cavalier/CavalierPawProbe.cs): registration and its own contract on genuine Kingmaker blueprint types, and
#     the registered components, the pair lookup and the Mounted Combat reaction service on the genuine rulebook, event bus, buffs, toggles,
#     statistics, saving throws, attacks, maneuvers and damage. The probe names its stubs.
# The level-up screens, the real casts and toggles on screen, real threat geometry, the dog's real bite, a saved game and both combat modes
# in play are native runs of their own.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierPawRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierPawRules]
foreach ($level in 1..20) {
    $b = 1 + [int][Math]::Floor($level / 4)
    $slay = if ($level -ge 15) { [int][Math]::Floor($level / 2) } else { 0 }
    Check ($R::ChallengeDodge($level, $true) -eq $b -and $R::ChallengeDodge($level, $false) -eq 0 -and $R::GiantSlayerDamage($level, $true, $true, 2) -eq $slay) "level $level +$b dodge while the dog threatens the mark; Giant Slayer +$slay"
}
Check ($R::ChallengeDodge(0, $true) -eq 0 -and $R::ChallengeDodge(25, $true) -eq 6 -and $R::GiantSlayerDamage(25, $true, $true, 2) -eq 10) 'nothing without a cavalier level; never above the level 20 values'
Check ((@(14, 15, 20) | ForEach-Object { $R::GiantSlayerDamage($_, $true, $true, 2) }) -join ',' -ceq '0,7,10') 'C06B-4 Giant Slayer +0/+7/+10 at 14/15/20'
Check ((@(-1, 0, 1, 2, 3) | ForEach-Object { $R::GiantSlayerDamage(20, $true, $true, $_) }) -join ',' -ceq '0,0,0,10,10') 'C06B-4 at least two size categories larger'
Check ($R::GiantSlayerDamage(20, $false, $true, 3) -eq 0 -and $R::GiantSlayerDamage(20, $true, $false, 3) -eq 0) 'C06B-4 melee only, the mark only'
Check ($R::Reacts($true, $true, $true) -and -not $R::Reacts($true, $false, $true) -and -not $R::Reacts($true, $false, $false) -and $R::Reacts($true, $true, $false) -and -not $R::Reacts($false, $false, $true) -and $R::Reacts($false, $false, $false)) 'C06B-2 the toggle decides; without one only an ally the player does not control reacts'
Check ($R::WardRangeFeet -eq 30 -and $R::WardMinutes -eq 1 -and $R::WardDailyUses -eq 1 -and $R::WardBonus -eq 4 -and $R::FerocityBonus -eq 4 -and ($R::Wards -join ',') -ceq 'Fortitude,Reflex,Will') 'C06B-2 three wards, one use each, 30 feet, one minute, +4'

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierPawProbe.cs
Check ([CavalierPawProbe]::Run($kmc) -eq 0) 'the compiled product''s Order of the Paw probe passed'
Write-Output ("  Cavalier Order of the Paw: PASS=$($script:pass) FAIL=$($script:fail); offline rules, registration and component behaviour, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
