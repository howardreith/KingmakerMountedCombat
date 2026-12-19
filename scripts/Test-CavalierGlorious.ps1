[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 07A focused gate (charter C07A-1 to C07A-4). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierFlameRules.cs) compiled from source.
#  2. The compiled product's Order of the Flame driven on the genuine Kingmaker rulebook, event bus, damage rule, life controller, buff
#     collection, stats and save settings (scripts/cavalier/CavalierFlameProbe.cs, which names every stub).
# The real cast, its swift action, the real turn order, kills by a played character and a real save are the milestone's native runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierFlameRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierFlameRules]

foreach ($n in 0..12) { Check ($R::DamageBonus($n) -eq 2 * $n -and $R::ArmorPenalty($n) -eq 2 * $n -and $R::Next($n) -eq $n + 1) "C07A-2 count ${n}: +$(2 * $n) damage, -$(2 * $n) Armor Class, next $($n + 1), no cap" }
Check ($R::DamageBonus(-1) -eq 0 -and $R::ArmorPenalty(-1) -eq 0) 'C07A-2 no count, no adjustment'
foreach ($level in 1..20) { Check (($level + $R::DamageBonus(3)) -eq ($level + 6)) "C07A-2 level $level with n = 3 totals +$($level + 6) damage with the ordinary Challenge" }
foreach ($case in @(@(0, 0, $true), @(4.572, 0, $true), @(4.58, 0, $false), @(5.5, 1.0, $true), @(5.6, 1.0, $false))) { Check ($R::Within(15, $case[0], $case[1]) -eq $case[2]) "C07A-1 15 feet inclusive: $($case[0]) m between centers, $($case[1]) m of footprints -> $($case[2])" }
Check ($R::IsDrop($true, $false, $false, 1, 1, 0) -and $R::IsDrop($true, $false, $false, 30, 10, -20)) 'C07A-1 his attack from positive hit points to 0 or below'
foreach ($case in @(@('no attack roll of his', $false, $false, $false, 5, 5, 0), @('a fake rule', $true, $true, $false, 5, 5, 0), @('damage over time', $true, $false, $true, 5, 5, 0), @('no damage', $true, $false, $false, 0, 5, 0), @('already at 0', $true, $false, $false, 5, 0, -5), @('still standing', $true, $false, $false, 5, 6, 1))) {
    Check (-not $R::IsDrop($case[1], $case[2], $case[3], $case[4], $case[5], $case[6])) "C07A-3 not a qualifying drop: $($case[0])"
}
# entered, owner's turn, same turn, entered turn delayed -> step
foreach ($case in @(@($false, $false, $false, $false, 'Keep'), @($false, $true, $false, $false, 'Enter'), @($true, $true, $true, $false, 'Keep'), @($true, $false, $false, $false, 'Close'), @($true, $false, $false, $true, 'Rearm'), @($true, $true, $false, $false, 'Close'))) {
    Check ("$($R::OnTurnStarted($case[0], $case[1], $case[2], $case[3]))" -ceq $case[4]) "C07A-1 turn-based window: entered=$($case[0]) own=$($case[1]) same=$($case[2]) delayed=$($case[3]) -> $($case[4])"
}
$kept = $R::Capture([string[]]@('aa', 'bb'))
Check ($R::Captured($kept, 'aa') -and $R::Captured($kept, 'bb') -and -not $R::Captured($kept, 'a') -and -not $R::Captured($kept, 'aa|bb') -and -not $R::Captured($null, 'aa') -and -not $R::Captured($kept, '')) 'C07A-1 only an exact captured identity is eligible'

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierFlameProbe.cs, CavalierBlazeProbe.cs
Check ([CavalierChassisProbe]::RunGlorious($kmc) -eq 0) 'the compiled product''s Glorious Challenge probe passed'
Write-Output ("  Cavalier Glorious Challenge: PASS=$($script:pass) FAIL=$($script:fail); offline rules and behavior on native rule types, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
