[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Cavalier Sprint 03B focused gate (charter C03B-1 to C03B-3). Offline only; not native evidence.
#  1. The exact production rules (src/KingmakerMountedCombat/Domain/CavalierBannerRules.cs) compiled from source: every level's
#     fear, charge and charm/compulsion values, the one-morale-value save rule, charge-roll scoping and membership conditions.
#  2. The native morale rule the Banner relies on, applied to the rules' values: within one descriptor (morale) only the highest
#     modifier counts (Kingmaker ModifiableValue: Morale is not in DefaultStackingDescriptors), so two Banners of different strength
#     give the stronger once and the weaker returns when the stronger leaves; a stronger existing morale bonus is kept.
#  3. The compiled product's registration (scripts/cavalier/CavalierProbe.cs RunBanner): feature, aura, 60-foot area, member effect,
#     Greater Banner and the level entries, on genuine Kingmaker blueprint types created without the engine.
# Membership, visibility, the source's consciousness, real saves and charge rolls are native scenarios with their own runs.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rulesPath = Join-Path $repoRoot 'src\KingmakerMountedCombat\Domain\CavalierBannerRules.cs'
$rules = ([IO.File]::ReadAllText($rulesPath)).Replace('internal static class', 'public static class').Replace('internal ', 'public ')
if (-not ('KingmakerMountedCombat.Domain.CavalierBannerRules' -as [type])) { Add-Type -TypeDefinition $rules -Language CSharp }
$R = [KingmakerMountedCombat.Domain.CavalierBannerRules]

# C03B-1 tables.
foreach ($level in 1..20) {
    $step = if ($level -lt 5) { 0 } else { [Math]::Floor(($level - 5) / 5) }
    Check ($R::FearBonus($level) -eq $(if ($level -lt 5) { 0 } else { 2 + $step })) "C03B-1 level $level fear morale +$($R::FearBonus($level))"
    Check ($R::ChargeBonus($level) -eq $(if ($level -lt 5) { 0 } else { 1 + $step })) "C03B-1 level $level charge morale +$($R::ChargeBonus($level))"
    Check ($R::CharmCompulsionBonus($level) -eq $(if ($level -ge 14) { 2 } else { 0 })) "C03B-1 level $level charm/compulsion morale +$($R::CharmCompulsionBonus($level))"
}
Check (-not $R::HasBanner(4) -and $R::HasBanner(5)) 'C03B-1 no aura at 4, the aura from 5'
Check ((@(5, 10, 15, 20) | ForEach-Object { $R::FearBonus($_) }) -join ',' -ceq '2,3,4,5' -and (@(5, 10, 15, 20) | ForEach-Object { $R::ChargeBonus($_) }) -join ',' -ceq '1,2,3,4') 'C03B-1 +2/+3/+4/+5 fear and +1/+2/+3/+4 charge at 5/10/15/20'
Check ($R::CharmCompulsionBonus(13) -eq 0 -and $R::CharmCompulsionBonus(14) -eq 2) 'C03B-1 Greater Banner at 14, not 13'
Check ($R::SaveBonus(14, $true, $true) -eq 3 -and $R::SaveBonus(14, $false, $true) -eq 2 -and $R::SaveBonus(14, $true, $false) -eq 3) 'C03B-1 a multi-descriptor save at 14 takes one morale value (+3), never +5'
Check ($R::SaveBonus(20, $false, $false) -eq 0 -and $R::SaveBonus(13, $false, $true) -eq 0) 'C03B-1 an unrelated save, and a compulsion save at 13, get nothing'
Check ($R::ChargeAttackBonus(5, $true, $false, $true, $true) -eq 1) 'C03B-3 a level 5 Banner adds +1 to a charge roll'
Check ($R::ChargeAttackBonus(5, $false, $false, $true, $true) -eq 0 -and $R::ChargeAttackBonus(5, $true, $true, $true, $true) -eq 0) 'C03B-3 never an ordinary attack or an attack of opportunity'
Check ($R::ChargeAttackBonus(5, $true, $false, $false, $true) -eq 0 -and $R::ChargeAttackBonus(5, $true, $false, $true, $false) -eq 0) 'C03B-3 never a non-member or a member who cannot see the banner'
Check ($R::Benefits($true, $true, $false) -and -not $R::Benefits($false, $true, $false) -and -not $R::Benefits($true, $false, $false) -and -not $R::Benefits($true, $true, $true)) 'C03B-2 a conscious source, an ally, not blinded'
Check (-not $R::Benefits($true, $true, $false, $true) -and $R::Benefits($true, $true, $false, $false)) 'C03B-2 an invisible source unseen by the member gives nothing'
Check (-not $R::CanSee($true, $true, $false, $false) -and -not $R::CanSee($true, $false, $false, $false)) 'C03B-2 allies who can see it: a blinded recipient sees no banner, the blinded source its own included'
Check ($R::Benefits($true, $true, -not $R::CanSee($false, $false, $false, $false)) -and $R::CanSee($false, $true, $true, $false) -and -not $R::CanSee($false, $false, $true, $false) -and $R::CanSee($false, $false, $true, $true)) 'C03B-2 a conscious blinded source still helps a sighted ally (its own blindness is no input); an invisible source is seen by itself or with See Invisibility'
$production = [IO.File]::ReadAllText((Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\CavalierBanner.cs'))
Check ($production.Contains('CavalierBannerRules.CanSee(Owner.State.HasCondition(UnitCondition.Blindness), self,') -and -not $production.Contains('!self && Owner.State.HasCondition(UnitCondition.Blindness)')) 'C03B-2 the production bonus applies the visibility rule to every recipient, the source included'
Check ($R::SaveBonus(16, $false, $true, $false) -eq 0 -and $R::SaveBonus(16, $false, $true, $true) -eq 2 -and $R::SaveBonus(16, $true, $true, $false) -eq 4) 'C03B-1 the charm/compulsion term follows the actual Greater Banner feature (an archetype may remove it)'

# C03B-2 / C03B-3: arithmetic over the rules' values (PowerShell maximum), modelling the native morale rule (Kingmaker ModifiableValue:
# Morale is not in DefaultStackingDescriptors, so the highest morale modifier counts once); not a test of the native stat itself, which
# the native Banner runs observe (two Banners in P2, existing morale in P7).
function Native([int[]]$morale) { if ($morale.Count -eq 0) { 0 } else { ($morale | Measure-Object -Maximum).Maximum } }
Check ((Native @($R::FearBonus(20), $R::FearBonus(5))) -eq 5) 'C03B-2 two Banners of different strength give the stronger once (+5, not +7)'
Check ((Native @($R::FearBonus(5))) -eq 2) 'C03B-2 when the stronger Banner leaves, the weaker returns once (+2)'
Check ((Native @(2, $R::ChargeBonus(5))) -eq 2) 'C03B-2 a stronger existing morale bonus (+2) is kept over a level 5 charge Banner (+1)'
Check ((2 + 2 + (Native @($R::ChargeBonus(5)))) -eq 5 -and (2 + (Native @($R::ChargeBonus(5)))) -eq 3) 'C03B-3 the L5 control: a level 3+ Cavalier gets stock +2, Cavalier +2 and Banner +1; an ordinary ally stock +2 and Banner +1'

# Registration in the compiled product.
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw ('Built product missing: ' + $dll) }
$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        foreach ($dir in @($managed, (Join-Path $managed 'UnityModManager'))) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
[Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')) | Out-Null
$kmc = [Reflection.Assembly]::LoadFile($dll)
Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')
$probeExit = [CavalierChassisProbe]::RunBanner($kmc)
Check ($probeExit -eq 0) 'the compiled product''s Banner registration probe passed'

Write-Output ("  Cavalier Banner: PASS=$($script:pass) FAIL=$($script:fail); offline rules, native morale rule and compiled registration, not native gameplay")
if ($script:fail -gt 0 -or $script:pass -eq 0) { exit 1 }
