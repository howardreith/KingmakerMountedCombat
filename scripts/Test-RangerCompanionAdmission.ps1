[CmdletBinding()]
param([string]$Configuration = 'Release')
# Another mod's companion in the Ranger list (Evocation Plus's Sir Maximus): the compiled product takes the list, offers and withdraws its own
# two companions, and rolls back, on genuine Kingmaker blueprint objects made without the engine. Covers the reported Call of the Wild list, the
# native one and both without the addition; unsound additions; later edits by other mods; the reasons that withhold the Cavalier without his
# mounts. Not covered: the rest of the registration and the class offer itself, which need the engine, and Evocation Plus itself. Offline only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$lab = [IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))
$layout = (Get-Content -Raw -LiteralPath (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$product = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
if (-not (Test-Path -LiteralPath $product -PathType Leaf)) { throw ('Built product missing: ' + $product) }
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$compiler = [string](@(& $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe') | Select-Object -First 1)
if (-not $compiler) { throw 'The C# compiler is missing.' }
$output = Join-Path ([IO.Path]::GetTempPath()) ('kmc-ranger-admission-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($output)
try {
    $probe = Join-Path $output 'RangerAdmissionProbe.exe'
    $references = @('Assembly-CSharp.dll', 'UnityEngine.CoreModule.dll', 'UnityEngine.dll', 'Newtonsoft.Json.dll') | ForEach-Object { '/reference:' + (Join-Path $managed $_) }
    & $compiler /nologo /target:exe /langversion:7.3 /warnaserror+ "/out:$probe" $references (Join-Path $repoRoot 'tests\Chunk7Diagnostics\RangerAdmissionProbe.cs')
    if ($LASTEXITCODE -ne 0) { throw 'The Ranger admission probe did not compile.' }
    & $probe $managed $product
    if ($LASTEXITCODE -ne 0) { throw 'The Ranger admission probe failed.' }
}
finally { Remove-Item -LiteralPath $output -Recurse -Force -ErrorAction SilentlyContinue }
