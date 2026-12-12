[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductDll = '')
# Cavalier Sprint 01 chassis gate (charter 01A, C01A-1 to C01A-3). The compiled product's own CavalierClassBlueprints.Register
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

# Source facts the compiled probe cannot see: the class list has one writer, and no ordinary path calls the private publication.
$sourceRoot = Join-Path $repoRoot 'src\KingmakerMountedCombat'
$writers = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | Where-Object { (Get-Content -Raw -LiteralPath $_.FullName) -match 'CharacterClasses\s*=(?!=)' } | ForEach-Object { $_.Name })
$serviceText = Get-Content -Raw -LiteralPath (Join-Path $sourceRoot 'Integration\CavalierClassService.cs')
$serviceCalls = [regex]::Matches($serviceText, 'PublishPrivately\(').Count
$classAssignments = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | ForEach-Object { [regex]::Matches((Get-Content -Raw -LiteralPath $_.FullName), 'CharacterClasses\s*(\[[^\]]*\]\s*)?=(?!=)|CharacterClasses\s*\.\s*SetValue') }).Count
$updateBody = [regex]::Match($serviceText, 'internal void Update\(\)[\s\S]*?internal bool PublishPrivately').Value
$updateTouchesClasses = [string]::IsNullOrEmpty($updateBody) -or $updateBody -match 'PublishPrivately\(|CharacterClasses'
$publicationCallers = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter *.cs | Where-Object { $_.Name -ne 'CavalierClassService.cs' -and (Get-Content -Raw -LiteralPath $_.FullName) -match 'PublishPrivately' } | ForEach-Object { $_.Name })

# The probe (shared with Test-CavalierBond.ps1): scripts/cavalier/CavalierProbe.cs.
Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), 'System.Runtime.Serialization', 'System.Core')

exit ([CavalierChassisProbe]::RunChassis($kmc, [string[]]$writers, [string[]]$publicationCallers, [int]$serviceCalls, [int]$classAssignments, [bool]$updateTouchesClasses))
