[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductDll = '')
# Cavalier Sprint 01 bond gate (charter 01B, C01B-1 to C01B-3). The compiled product's own CavalierClassBlueprints.Register
# and CavalierClassService run on genuine Kingmaker 2.1.7b objects created without the engine: the native class, stat
# progression, proficiency, selection, race, prerequisite and fact types of the installed Assembly-CSharp. Only the engine
# boundary is substituted (object creation, Unity names, the blueprint library's two collections and the units' fact lists).
# The native prerequisites decide eligibility through their own Check methods. Not covered here: the native level-up
# preview, the level-up UI and a game process (the native demonstration is a separate, guarded run). Offline only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = if ([string]::IsNullOrWhiteSpace($ProductDll)) { Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll') } else { [IO.Path]::GetFullPath($ProductDll) }
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw ('Built product missing: ' + $dll) }
if ((Get-FileHash (Join-Path $managed 'Assembly-CSharp.dll')).Hash.ToLowerInvariant() -cne '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb') { throw 'Installed native identity changed.' }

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
$game = [Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
$kmc = [Reflection.Assembly]::LoadFile($dll)

# The live removal scan reaches every character, benched companions included, through one enumeration.
$scan = Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\MountedRemovalPreparation.cs')
$scanSources = @([regex]::Matches($scan, 'foreach \(var unit in LoadedUnits\(game\)\)[\s\S]*game\.State\.Units\.Concat\(game\.Player\.AllCharacters\)') | ForEach-Object { $_.Value })
# The live synchronization lookup reaches the Cavalier companions (deferred AddPet progression).
$sync = Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'src\KingmakerMountedCombat\Integration\HorseCompanionBlueprintService.cs')
if ($sync -notmatch 'GetFact\(divineMountRidingDog\)\)\s*\?\?\s*CavalierCompanionFact\(owner\)') { $scanSources += 'MISSING: the live synchronization lookup does not reach CavalierCompanionFact' }
# A faulted companion registration keeps the guarded bond-benefit step (the probe calls that step directly).
if ($sync -notmatch 'state == HorseCompanionBlueprintState\.Faulted\)\s*\{[^}]*cavalierBondSelections\.Length > 0\) SynchronizeBondBenefitsWhileFaulted\(\);') { $scanSources += 'MISSING: the faulted Horse update does not run the bond-benefit step' }
# The probe (shared with Test-CavalierChassis.ps1): scripts/cavalier/CavalierProbe.cs.
Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')

exit ([CavalierChassisProbe]::RunBond($kmc, [string[]]$scanSources))
