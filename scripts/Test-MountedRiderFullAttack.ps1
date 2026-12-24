# The production rider full-attack hooks inside a model of native's hover loop (tests/Chunk7Diagnostics/RiderFullAttackCursor.cs).
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$integration=Join-Path $root 'src/KingmakerMountedCombat/Integration'
$adapter=[IO.File]::ReadAllText((Join-Path $integration 'MountedMovementStateAdapter.cs'))
$from=$adapter.IndexOf('internal bool MoveTickPending;'); $to=$adapter.IndexOf('internal void SettleStepTravel(',$from)
if($from -lt 0 -or $to -lt 0){throw 'Missing the movement tick bookkeeping.'}
$test=[IO.File]::ReadAllText((Join-Path $root 'tests/Chunk7Diagnostics/RiderFullAttackCursor.cs')).Replace('/*TRAVEL*/',$adapter.Substring($from,$to-$from))
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$compiler=[string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe')|Select-Object -First 1)}}
if(-not$compiler -or -not(Test-Path -LiteralPath $compiler)){throw 'csc.exe not found.'}
$dir=Join-Path $root ('obj/RiderFullAttack/'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Type Directory -Path $dir)
[IO.File]::WriteAllText("$dir/probe.cs",$test)
& $compiler /nologo /langversion:7.3 /warn:0 /target:exe "/out:$dir/probe.exe" "$dir/probe.cs" (Join-Path $integration 'PairedRiderFullAttack.cs') (Join-Path $root 'src/KingmakerMountedCombat/Domain/MountedRiderFullAttackPolicy.cs')
if ($LASTEXITCODE) { throw 'Rider full-attack harness compilation failed' }
& "$dir/probe.exe"
if ($LASTEXITCODE) { throw 'Rider full-attack regression' }
