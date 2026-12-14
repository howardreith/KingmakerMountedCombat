[CmdletBinding()]
param()
# Cavalier Sprint 02A (charter C02A-1 to C02A-3): the focused gate. Offline: the real pure rules file
# (src/KingmakerMountedCombat/Domain/CavalierChallengeRules.cs) compiled in isolation and driven through every table row and refusal.
# The native ability, swift action, resource, mark lifetime and attack/AC events are added by later slices with their own checks.
# Not native evidence.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = Split-Path -Parent $PSScriptRoot
$rulesPath = Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierChallengeRules.cs'
$source = [IO.File]::ReadAllText($rulesPath).Replace('internal static class CavalierChallengeRules', 'public static class CavalierChallengeRules').Replace('internal ', 'public ')
$typeName = 'KingmakerMountedCombat.Domain.CavalierChallengeRules'
if (-not ($typeName -as [type])) { Add-Type -TypeDefinition $source -Language CSharp }
$rules = [KingmakerMountedCombat.Domain.CavalierChallengeRules]
$refusal = [KingmakerMountedCombat.Domain.CavalierChallengeRules+ChallengeRefusal]

# C02A-1: the daily uses table, every level 1-20, and the boundaries.
$expected = @{ 1 = 1; 2 = 1; 3 = 1; 4 = 2; 5 = 2; 6 = 2; 7 = 3; 8 = 3; 9 = 3; 10 = 4; 11 = 4; 12 = 4; 13 = 5; 14 = 5; 15 = 5; 16 = 6; 17 = 6; 18 = 6; 19 = 7; 20 = 7 }
foreach ($level in 1..20) { Check ($rules::DailyUses($level) -eq $expected[$level]) ("C02A-1 level $level has " + $expected[$level] + ' daily uses') }
Check ($rules::DailyUses(0) -eq 0 -and $rules::DailyUses(-3) -eq 0 -and $rules::DailyUses(25) -eq 7) 'C02A-1 no uses below level 1; the cap holds above level 20'

# C02A-1: one valid use; every refusal names its reason (and so costs nothing).
Check ($rules::Evaluate(1, $true, $false, $true, $true, $true, $false) -eq $refusal::None) 'C02A-1 the rules accept a conscious, visible hostile target with a swift action and a use left (no budget observed here)'
$cases = [ordered]@{
    'no use left' = @(@(0, $true, $false, $true, $true, $true, $false), 'NoUsesLeft')
    'no swift action' = @(@(1, $false, $false, $true, $true, $true, $false), 'NoSwiftAction')
    'the caster itself' = @(@(1, $true, $true, $true, $true, $true, $false), 'TargetIsCaster')
    'a friendly target' = @(@(1, $true, $false, $false, $true, $true, $false), 'TargetNotHostile')
    'a hidden target' = @(@(1, $true, $false, $true, $false, $true, $false), 'TargetNotVisible')
    'an unconscious target' = @(@(1, $true, $false, $true, $true, $false, $false), 'TargetNotConscious')
    'a second target while a mark is active' = @(@(1, $true, $false, $true, $true, $true, $true), 'MarkAlreadyActive')
}
foreach ($name in $cases.Keys) {
    $a = $cases[$name][0]
    Check ([string]$rules::Evaluate($a[0], $a[1], $a[2], $a[3], $a[4], $a[5], $a[6]) -ceq $cases[$name][1]) ("C02A-1 selects the refusal " + $cases[$name][1] + ' for ' + $name + ' (refusal selection only; no budget observed here)')
}

# C02A-2: +L damage only for the caster's own melee (incl. an eligible melee AoO) against its own mark; the caster's -2 AC except vs its mark.
Check ($rules::DamageBonusFor(5, $true, $true, $true, $false, $false) -eq 5) 'C02A-2 an L5 rider melee on its mark adds +5 damage'
Check ($rules::DamageBonusFor(5, $true, $false, $true, $false, $false) -eq 0) 'C02A-2 no bonus against a different enemy'
Check ($rules::DamageBonusFor(5, $false, $true, $true, $false, $false) -eq 0) 'C02A-2 no bonus for another rider on the same target'
Check ($rules::DamageBonusFor(5, $true, $true, $false, $false, $false) -eq 0) 'C02A-2 no bonus for a ranged attack'
Check ($rules::DamageBonusFor(5, $true, $true, $true, $true, $false) -eq 0) 'C02A-2 no bonus for an area effect'
Check ($rules::DamageBonusFor(5, $true, $true, $true, $false, $true) -eq 0) 'C02A-2 no bonus for a pet or mount attack'
Check ($rules::CasterArmorPenaltyAgainst($true, $false) -eq 2 -and $rules::CasterArmorPenaltyAgainst($true, $true) -eq 0 -and $rules::CasterArmorPenaltyAgainst($false, $false) -eq 0) 'C02A-2 the rider has -2 AC against everyone but its mark, only while the mark is active'

# C02A-3: Demanding Challenge at 12, never 11; other attackers only; exempt only from one's own effect; capped at -2.
Check (-not $rules::HasDemandingChallenge(11) -and $rules::HasDemandingChallenge(12) -and $rules::HasDemandingChallenge(20)) 'C02A-3 Demanding Challenge from level 12, never 11'
Check ($rules::DemandingPenaltyFor(1) -eq 2 -and $rules::DemandingPenaltyFor(0) -eq 0) 'C02A-3 the penalty calculation: one other qualifying source gives -2, none gives 0 (actual threat and source identity not observed here)'
Check ($rules::DemandingPenaltyFor(2) -eq 2) 'C02A-3 the penalty calculation: two other qualifying sources still give -2 (no stacking; source identity not observed here)'
Write-Output ('CAVALIER CHALLENGE PASS=' + $script:pass + ' FAIL=' + $script:fail + '; the pure rules only, not a native run')
if ($script:fail -ne 0) { exit 1 }
