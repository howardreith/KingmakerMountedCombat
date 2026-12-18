[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$ProductPath, [switch]$NativeRefusal)
# cavalier-tactician-combat: the hires' prescribed commands under the production non-pair party AI lease (Pro review 2, F2). Offline only.
# scripts/cavalier/CavalierTacticianCombatLeaseProbe.cs drives the compiled product's lease on genuine Kingmaker units and command slots.
# -NativeRefusal only prints the state native ForceFinishForTurnBased leaves on a genuine refused command (the combat reader test builds on it).
# -ProductPath runs the same probe on another build (used once to record the failure of the unmodified source).
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = if ($ProductPath) { [IO.Path]::GetFullPath($ProductPath) } else { Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll') }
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
Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierTacticianCombatLeaseProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), 'System.Runtime.Serialization', 'System.Core')
$refusal = [CavalierTacticianCombatLeaseProbe]::NativeRefusal()
if ($NativeRefusal) { Write-Output $refusal; return }
if ($refusal -cne 'acted=True;finished=True;result=Success;started=False;events=0') { throw "Native refusal state changed: $refusal" }
Write-Host "    PASS a natively refused genuine command ends $refusal"
$kmc = [Reflection.Assembly]::LoadFile($dll)
$failed = [CavalierTacticianCombatLeaseProbe]::Run($kmc)
if ($failed -ne 0) { throw "Tactician combat lease probe failed $failed check(s)." }
Write-Host 'PASS Cavalier Tactician combat lease probe; the compiled product, not a native run'
