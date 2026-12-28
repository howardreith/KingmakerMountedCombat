# What a mounted rider can use in the world, judged by its effect: the installed game's own assemblies and the built mod run
# in ordinary processes (no game window, no saves), a scenario orders something through the game's own click and command code,
# and the outcome is read from the world. -DllPath judges any build, so the same scenarios hold before and after a refactor.
[CmdletBinding()]
param(
    [string]$DllPath,
    [string]$Scenario = '',
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [string]$ManagedPath,
    [switch]$EveryOnFoot
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot
if (-not $DllPath) { $DllPath = Join-Path $root "bin/$Configuration/KingmakerMountedCombat.dll" }
if (-not $ManagedPath) {
    [xml]$paths = Get-Content -Raw -LiteralPath (Join-Path $root 'LocalGamePaths.props')
    $ManagedPath = Join-Path $paths.Project.PropertyGroup.KingmakerInstallDir 'Kingmaker_Data/Managed'
}
# Before anything is looked up at either place.
foreach ($path in $DllPath, $ManagedPath) {
    $full = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($path)
    if ($full -notmatch '^[A-Za-z]:' -or [IO.DriveInfo]::new($full.Substring(0, 2)).DriveType -ne 'Fixed') { throw "Only local files are judged: $path" }
}
if (-not (Test-Path -LiteralPath $DllPath -PathType Leaf)) { throw "The mod DLL to judge is missing: $DllPath" }
$DllPath = (Resolve-Path -LiteralPath $DllPath).ProviderPath
if (-not (Test-Path -LiteralPath (Join-Path $ManagedPath 'Assembly-CSharp.dll') -PathType Leaf)) { throw "The game's assemblies are missing: $ManagedPath" }
$ManagedPath = (Resolve-Path -LiteralPath $ManagedPath).ProviderPath
$compiler = 'C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $compiler = [string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe') | Select-Object -First 1)
}
if (-not $compiler -or -not (Test-Path -LiteralPath $compiler)) { throw 'csc.exe not found.' }

$tests = Join-Path $root 'tests/MountedInteractions'
$out = Join-Path $root ('obj/MountedInteractions/' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path (Join-Path $out 'unity'))
$callersChoice = $env:KMC_EVERY_ON_FOOT
$loader = Join-Path $ManagedPath 'UnityModManager'
function Compile([string]$Output, [string]$Target, [string[]]$References, [string[]]$Sources) {
    & $compiler /nologo /langversion:7.3 /platform:x64 /nowarn:0618,0649 "/target:$Target" "/out:$Output" @($References | ForEach-Object { "/reference:$_" }) @Sources
    if ($LASTEXITCODE) { throw "Compilation failed: $Output" }
}
try {
    $unity = @('UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.AnimationModule', 'UnityEngine.PhysicsModule', 'UnityEngine.UI') | ForEach-Object { Join-Path $ManagedPath "$_.dll" }
    $game = @('Assembly-CSharp', 'Assembly-CSharp-firstpass', 'Newtonsoft.Json', 'UniRx') | ForEach-Object { Join-Path $ManagedPath "$_.dll" }
    Copy-Item -LiteralPath (Join-Path $loader 'dnlib.dll') -Destination $out
    Compile (Join-Path $out 'UnityRewriter.exe') 'exe' @((Join-Path $out 'dnlib.dll')) @((Join-Path $tests 'UnityRewriter.cs'))
    Compile (Join-Path $out 'UnityStandIn.dll') 'library' $unity @((Join-Path $tests 'UnityStandIn.cs'))
    & (Join-Path $out 'UnityRewriter.exe') $ManagedPath (Join-Path $out 'unity') (Join-Path $out 'UnityStandIn.dll')
    if ($LASTEXITCODE) { throw 'The Unity modules could not be prepared.' }
    $sources = @(Get-ChildItem -LiteralPath $tests -Filter '*.cs' | Where-Object { $_.Name -notin 'UnityRewriter.cs', 'UnityStandIn.cs' } | ForEach-Object { $_.FullName })
    Compile (Join-Path $out 'MountedInteractions.exe') 'exe' ($unity + $game + @((Join-Path $loader 'UnityModManager.dll'), (Join-Path $loader '0Harmony12.dll'), (Join-Path $out 'UnityStandIn.dll'))) $sources
    [void](New-Item -ItemType Directory -Path (Join-Path $out 'mod'))
    $judged = Copy-Item -LiteralPath $DllPath -Destination (Join-Path $out 'mod/KingmakerMountedCombat.dll') -PassThru
    Write-Host ("Judged DLL: {0} (SHA-256 {1})" -f $DllPath, (Get-FileHash -LiteralPath $judged.FullName -Algorithm SHA256).Hash.ToLowerInvariant())
    $env:KMC_EVERY_ON_FOOT = if ($EveryOnFoot) { '1' } else { $null }
    & (Join-Path $out 'MountedInteractions.exe') $ManagedPath $judged.FullName $Scenario
    if ($LASTEXITCODE) { throw 'Mounted interaction behaviour regression' }
}
finally {
    $env:KMC_EVERY_ON_FOOT = $callersChoice
    # The prepared Unity modules hold the game's code; they never outlive the run. A process that just ended may hold a file briefly.
    for ($try = 0; $try -lt 20 -and (Test-Path -LiteralPath $out); $try++) {
        if ($try) { Start-Sleep -Milliseconds 500 }
        Remove-Item -LiteralPath $out -Recurse -Force -ErrorAction SilentlyContinue
    }
    if (Test-Path -LiteralPath $out) { throw "Prepared Unity modules are left behind; delete this folder: $out" }
}
