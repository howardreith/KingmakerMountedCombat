[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 06A focused gate (charter C06A-1 to C06A-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierShroudRules.cs) compiled from source, at every level.
#  2. The compiled product's registration on genuine Kingmaker blueprint types.
#  3. The compiled product's components on the genuine native rulebook, event bus, typed stats, attack, armor class and damage rules,
#     damage reduction, attack of opportunity allowance and command slots (scripts/cavalier/CavalierShroudProbe.cs names every stub).
#  4. Stand Against Darkness from the hit to the attack it buys, on the native engagement and action ticks with the product's own hooks
#     (the fight of scripts/cavalier/CavalierCockatriceProbe.cs, shared).
# Positions, reach, real dice, real undead and the executed attack of opportunity are the native scenarios' own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierShroudRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierShroudRules]
foreach ($level in 1..20) {
    $b = 1 + [Math]::Floor($level / 4)
    Check ($R::AttackBonus($level, $true, 0) -eq $b -and $R::AttackBonus($level, $true, 59.999) -eq $b -and $R::AttackBonus($level, $true, 60) -eq 0 -and $R::AttackBonus($level, $false, 0) -eq 0) "C06A-1 level $level marked undead +$b, for less than 60 seconds"
}
Check ($R::AttackBonus(0, $true, 0) -eq 0 -and $R::AttackBonus(20, $true, -1) -eq 0 -and $R::AttackBonus(25, $true, 0) -eq 6) 'C06A-1 nothing below level 1 or before the Challenge; capped at level 20'
foreach ($modifier in -3..6) {
    $c = [Math]::Max(0, $modifier)
    Check ($R::Deflection($modifier, $true, $false, $false) -eq $c -and $R::Deflection($modifier, $true, $false, $true) -eq $c -and $R::Deflection($modifier, $true, $true, $true) -eq $c -and
        $R::Deflection($modifier, $true, $true, $false) -eq 0 -and $R::Deflection($modifier, $false, $false, $true) -eq 0) "C06A-1, C06A-3 Charisma modifier $modifier gives $c deflection; the level 15 part only on confirmation"
}
$wrong = @(foreach ($case in 0..63) {
    $f = @(0..5 | ForEach-Object { [bool](($case -shr $_) -band 1) })
    if ($R::MayStand($f[0], $f[1], $f[2], $f[3], $f[4], $f[5]) -ne ($f[0] -and $f[1] -and $f[2] -and ($f[3] -or ($f[4] -and $f[5])))) { $case }
})
Check ($wrong.Count -eq 0) "C06A-3 all 64 combinations of marked undead, hit, melee, rider, ally and adjacent (wrong: $($wrong -join ','))"

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierCockatriceProbe.cs, CavalierShroudProbe.cs
Check ([CavalierChassisProbe]::RunShroudRegistration($kmc) -eq 0) 'the compiled product''s Order of the Shroud registration probe passed'
Check ([CavalierChassisProbe]::RunShroud($kmc) -eq 0) 'the compiled product''s Order of the Shroud rule probe passed'
Check ([CavalierChassisProbe]::RunShroudDelivery($kmc) -eq 0) 'the compiled product''s Stand Against Darkness delivery probe passed'
Write-Output ("  Cavalier Order of the Shroud: PASS=$($script:pass) FAIL=$($script:fail); offline rules, registration and native rule behaviour, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
