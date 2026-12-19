[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 04A focused gate (charter C04A-1 to C04A-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierChargeRules.cs) compiled from source.
#  2. The compiled product's registration on genuine Kingmaker blueprint types (scripts/cavalier/CavalierProbe.cs).
#  3. The compiled product's charge strike, its transpiled call site, the native critical interval and the native rulebook
#     (scripts/cavalier/CavalierChargeProbe.cs); the maneuver's own dice and effects, reach and unit state are stubbed there by name.
# The native maneuver, its push or prone, the saved toggle and the real roll are the milestone scenarios' own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rules = ([IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierChargeRules.cs'))).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
Add-Type -TypeDefinition $rules -Language CSharp
$R = [KingmakerMountedCombat.Domain.CavalierChargeRules]
foreach ($level in 1..20) { Check ($R::HasMightyCharge($level, $true) -eq ($level -ge 11) -and -not $R::HasMightyCharge($level, $false)) "C04A-1 level $level Mighty Charge $($R::HasMightyCharge($level, $true))" }
Check ("$($R::Preference($false, $false))" -ceq 'Off' -and "$($R::Preference($true, $false))" -ceq 'Trip' -and "$($R::Preference($false, $true))" -ceq 'BullRush' -and "$($R::Preference($true, $true))" -ceq 'Off') 'C04A-3 Off, Trip or Bull Rush; both at once is no choice'

. (Join-Path $PSScriptRoot 'cavalier\Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierChargeProbe.cs
Check ([CavalierChassisProbe]::RunMightyRegistration($kmc) -eq 0) 'the compiled product''s Mighty Charge registration probe passed'
Check ([CavalierChargeProbe]::RunMighty($kmc) -eq 0) 'the compiled product''s Mighty Charge strike probe passed'
$map = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'workflow-impact-map.json') | ConvertFrom-Json
foreach ($file in 'MountedPairAttackCommand','MountedChargeGeometry','MountedPatchController','CavalierChargeEffects','CavalierMightyCharge','CavalierCapstones') {
    $tests = @($map.families | Where-Object { @($_.paths) -ccontains "src/KingmakerMountedCombat/Integration/$file.cs" } | ForEach-Object { $_.focusedTests })
    Check (@('Test-CavalierMighty.ps1','Test-CavalierSupreme.ps1','Test-CavalierGendarme.ps1' | Where-Object { $tests -ccontains $_ }).Count -eq 3) "a change of $file.cs recommends the three charge gates"
}
Write-Output ("  Cavalier Mighty Charge: PASS=$($script:pass) FAIL=$($script:fail); offline rules, registration and strike behaviour, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
