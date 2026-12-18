param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [Parameter(Mandatory = $true)][string[]]$Sources)
# Dot-sourced by the Cavalier gates: loads the installed Kingmaker assemblies and the built product as $kmc, and compiles the named probes.
# The probes replace small native getters that an optimizing JIT compiles into their callers, where no replacement is reached: which caller was
# compiled first varied from run to run (6 of 42 runs failed under load, 0 of 90 without optimization). The setting is read when a process
# starts, so a gate that is its process's own script runs once more in a child that has it, and that run is the result. (A dot-sourced
# 'exit' would only leave this file; an interactive session is left alone and runs as it is.)
$gate = $MyInvocation.ScriptName
if ($env:COMPLUS_JITMinOpts -cne '1' -and @([Environment]::GetCommandLineArgs() | Where-Object { $_.EndsWith((Split-Path -Leaf $gate), [StringComparison]::OrdinalIgnoreCase) }).Count) {
    $env:COMPLUS_JITMinOpts = '1'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $gate -Configuration $Configuration
    [Environment]::Exit($LASTEXITCODE)
}
$probeRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$probeLayout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $probeRoot '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $probeLayout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = Join-Path $probeRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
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
Add-Type -Path @($Sources | ForEach-Object { Join-Path $PSScriptRoot $_ }) -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'Assembly-CSharp-firstpass.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')
