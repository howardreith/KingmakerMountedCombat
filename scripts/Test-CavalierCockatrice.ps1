[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 05C focused gate (charter C05C-1 to C05C-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierCockatriceRules.cs) compiled from source.
#  2. The compiled product's registration on genuine Kingmaker blueprint types (scripts/cavalier/CavalierProbe.cs).
#  3. The compiled product's components and its two Harmony hooks on the genuine native rulebook, event bus, collections, stats,
#     Demoralize action, attack roll, damage, resources and forced opportunity queue (scripts/cavalier/CavalierCockatriceProbe.cs);
#     what needs a loaded world or the engine is stubbed there by name.
# Reach on a map, the ability bar, real commands and turns, effects and saved games are native scenarios with their own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierCockatriceRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierCockatriceRules]
foreach ($level in 1..20) {
    $b = 1 + [Math]::Floor($level / 4)
    Check ($R::ChallengeDamage($level, $true, $true) -eq $b -and $R::ChallengeDamage($level, $false, $true) -eq 0 -and $R::ChallengeDamage($level, $true, $false) -eq 0) "C05C-1 level $level +$b on melee damage as the sole threat only"
}
Check ($R::ChallengeDamage(0, $true, $true) -eq 0 -and $R::ChallengeDamage(25, $true, $true) -eq 6) 'C05C-1 nothing below level 1, capped at level 20'
$wrong = @(foreach ($case in 0..7) { $f = @(0..2 | ForEach-Object { [bool](($case -shr $_) -band 1) }); if ($R::BraggartAttack($f[0], $f[1], $f[2]) -ne $(if ($case -eq 7) { 2 } else { 0 })) { $case } })
Check ($wrong.Count -eq 0) 'C05C-1 +2 only for a melee attack roll on a demoralized and shaken foe (all 8 combinations)'
$wrong = @(foreach ($case in 0..127) {
    $f = @(0..6 | ForEach-Object { [bool](($case -shr $_) -band 1) })
    if ($R::StealsGlory($f[0], $f[1], $f[2], $f[3], $f[4], $f[5], $f[6]) -ne ($f[0] -and $f[1] -and -not $f[2] -and -not $f[3] -and $f[4] -and $f[5] -and $f[6])) { $case }
})
Check ($wrong.Count -eq 0) 'C05C-2 all 128 combinations of confirmed, hit, own, from Steal Glory, living foe, available and threatened'
foreach ($modifier in -3..6) { Check ($R::TriumphBonus($modifier) -eq [Math]::Max(0, $modifier)) "C05C-3 Charisma modifier $modifier gives $($R::TriumphBonus($modifier))" }
Check ($R::ConfirmsThreat($false) -and -not $R::ConfirmsThreat($true) -and $R::TriumphUsesPerDay -eq 1 -and $R::TriumphRounds -eq 1) 'C05C-3 threats of a rolled attack only; once a day, one round'

$families = @((Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'workflow-impact-map.json') | ConvertFrom-Json).families | ForEach-Object { $_.id })
Check ($families -ccontains 'cavalier-cockatrice' -and @($families | Select-Object -Unique).Count -eq $families.Count) 'each workflow impact family is listed once'

$wiring = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\MountedPatchController.cs'))
Check ($wiring.Contains('PatchExact(typeof(UnitCombatEngagementController), "Tick", MountedRangedProvocationSeam.EngagementTickToken, Type.EmptyTypes, null, null, nameof(PatchMethods.ForcedOpportunityTranspiler));')) 'KI09B3 the product registers its reads in native''s own loop over the forced requests'
. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierCockatriceProbe.cs
Check ([CavalierChassisProbe]::RunCockatriceRegistration($kmc) -eq 0) 'the compiled product''s Order of the Cockatrice registration probe passed'
Check ([CavalierChassisProbe]::RunCockatrice($kmc) -eq 0) 'the compiled product''s Order of the Cockatrice rule probe passed'
Write-Output ("  Cavalier Order of the Cockatrice: PASS=$($script:pass) FAIL=$($script:fail); offline rules, registration and native rule behaviour, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
