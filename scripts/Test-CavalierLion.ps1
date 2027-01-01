[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$CallOfTheWild = '')
# Cavalier Sprint 05B focused gate (charter C05B-1 to C05B-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierLionRules.cs) compiled from source, every level.
#  2. The compiled product's registration and its own contract, and its components on the genuine native rulebook, event bus, buffs,
#     stats, resources and d20 (scripts/cavalier/CavalierLionProbe.cs; its world stubs are named there).
# The real cast, party, geometry, combat start and end, save file and mounted pair are native scenarios with their own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierLionRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierLionRules]
foreach ($level in 1..20) {
    $b = 1 + [Math]::Floor($level / 4)
    Check ($R::ChallengeDodge($level, $true) -eq $b -and $R::ChallengeDodge($level, $false) -eq 0) "C05B-1 level $level +$b dodge against the mark, 0 against anyone else"
    Check ($R::CallRounds($level) -eq $level) "C05B-1 level $level Lion's Call lasts $level rounds"
}
Check ($R::ChallengeDodge(0, $true) -eq 0 -and $R::ChallengeDodge(40, $true) -eq 6 -and $R::CallRounds(-1) -eq 0 -and $R::CallRounds(40) -eq 20) 'C05B-1 no level, no bonus; capped at 20'
Check ($R::Charisma(-3) -eq 0 -and $R::Charisma(0) -eq 0 -and $R::Charisma(4) -eq 4) 'C05B-1 Charisma never counts below 0'
Check ($R::FearSaveBonus(4, $true, $false) -eq 4 -and $R::FearSaveBonus(4, $false, $true) -eq 4 -and $R::FearSaveBonus(4, $false, $false) -eq 0 -and $R::FearSaveBonus(-1, $true, $true) -eq 0) 'C05B-1 the save bonus: fear or a frightening effect only'
Check ($R::MayRollTwice($true, 0) -and -not $R::MayRollTwice($false, 0) -and -not $R::MayRollTwice($true, 1)) 'C05B-1 one extra roll at most, on the original die only'
Check ($R::Receives($true, $true, $true) -and -not $R::Receives($false, $true, $true) -and -not $R::Receives($true, $false, $true) -and -not $R::Receives($true, $true, $false)) 'C05B-1 a conscious ally in range'
Check ($R::CallRangeFeet -eq 60 -and $R::CallAttackBonus -eq 1 -and $R::KingRangeFeet -eq 30 -and $R::KingRounds -eq 1 -and $R::KingUsesPerCombat -eq 1) 'C05B-2 60 and 30 feet, +1, one round, one use per combat'
Check ($R::RenewsOnJoin($true, $false) -and -not $R::RenewsOnJoin($true, $true) -and -not $R::RenewsOnJoin($false, $false)) 'C05B-2 a join renews only for its owner, entering a combat the party is not in yet'
Check ($R::LiegeBonus($true, $false, $true, $true) -eq 2 -and $R::LiegeBonus($false, $false, $true, $true) -eq 0 -and $R::LiegeBonus($true, $true, $true, $true) -eq 0 -and $R::LiegeBonus($true, $false, $false, $true) -eq 0 -and $R::LiegeBonus($true, $false, $true, $false) -eq 0) 'C05B-3 +2 from a conscious cavalier to an adjacent ally, never himself'
Check ($R::LiegeAdds(2, 0) -eq 2 -and $R::LiegeAdds(2, 1) -eq 1 -and $R::LiegeAdds(2, 2) -eq 0 -and $R::LiegeAdds(2, 5) -eq 0 -and $R::LiegeAdds(2, -1) -eq 2 -and $R::LiegeAdds(0, 0) -eq 0) 'C05B-3 only what it adds beyond the best other shield'
Check ($R::ShieldIdle(@()) -eq 0 -and $R::ShieldIdle(@(5)) -eq 0 -and $R::ShieldIdle(@(1, 4)) -eq 1 -and $R::ShieldIdle(@(5, 4)) -eq 4 -and $R::ShieldIdle(@(2, 2, 1)) -eq 3 -and $R::ShieldIdle(@(5, -2)) -eq 0 -and $R::ShieldIdle(@(-1, -2)) -eq -1) 'KI09A2 of shields that do not stack, all but the best bonus and the worst penalty never counted'
Check ($R::ShieldLossKept(@(6), $false, 5) -eq 6 -and $R::ShieldLossKept(@(6, 6), $false, 5) -eq 5 -and $R::ShieldLossKept(@(2, 6), $false, 7) -eq 6 -and $R::ShieldLossKept(@(6, 6), $true, 5) -eq 0 -and $R::ShieldLossKept(@(), $true, 5) -eq 0) 'KI09A2 one loss stays: a single one as it is, of several the largest but no more than the shields had given, and none beside a weapon that passes shields'

foreach ($i in 0..63) {
    $f = @(0..5 | ForEach-Object { [bool]($i -band (1 -shl $_)) })
    if ($R::Redirects($f[0], $f[1], $f[2], $f[3], $f[4], $f[5]) -ne ($i -eq 55)) { Check $false "C05B-3 redirect facts $($f -join ',')" }
}
Check ($R::Redirects($true, $true, $true, $false, $true, $true)) 'C05B-3 a redirect needs all six: chosen, in the fight, an enemy''s attack, not on his enemy, adjacent, in reach (64 cases)'

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierLionProbe.cs, CavalierLionWild.cs, CavalierPawProbe.cs, CavalierLiegeProbe.cs, CavalierChargeProbe.cs, CavalierPolicyProbe.cs
# The one supported build of Call of the Wild, by its hash; -CallOfTheWild names a copy of it while the installed folder is in use.
if (!$CallOfTheWild) { $CallOfTheWild = Join-Path $probeLayout.kingmakerInstallDir 'Mods\CallOfTheWild\CallOfTheWild.dll' }
if (Test-Path -LiteralPath $CallOfTheWild -PathType Leaf) {
    if ((Get-FileHash -LiteralPath $CallOfTheWild).Hash.ToLowerInvariant() -cne '4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915') { throw 'This is not the supported build of Call of the Wild (1.14.4c-2.1).' }
    [CavalierLionProbe]::Wild = [Reflection.Assembly]::LoadFile([IO.Path]::GetFullPath($CallOfTheWild))
}
Check ([CavalierLionProbe]::Run($kmc) -eq 0) 'the compiled product''s Order of the Lion probe passed'
Check ([CavalierPawProbe]::RunLiege($kmc) -eq 0) 'the compiled product''s Shield of the Liege redirect probe passed'
Write-Output ("  Cavalier Order of the Lion: PASS=$($script:pass) FAIL=$($script:fail); real Call of the Wild classes: $(if ([CavalierLionProbe]::Wild) { 'yes' } else { 'NOT RUN, not installed' }); offline rules, registration and component behaviour, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
