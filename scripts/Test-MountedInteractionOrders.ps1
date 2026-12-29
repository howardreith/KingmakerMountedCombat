# The production interaction decisions, log lines and player messages over a minimal engine boundary (offline).
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$source=Join-Path $root 'src/KingmakerMountedCombat'
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$compiler=[string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe')|Select-Object -First 1)}}
if(-not$compiler -or -not(Test-Path -LiteralPath $compiler)){throw 'csc.exe not found.'}
$dir=Join-Path $root ('obj/InteractionOrders/'+[guid]::NewGuid().ToString('N'))
[void](New-Item -Type Directory -Path $dir)
$files=@((Join-Path $root 'tests/Chunk7Diagnostics/InteractionOrders.cs'),(Join-Path $source 'Integration/MountedInteractionJournal.cs'),(Join-Path $source 'Integration/IMountedInteractionHost.cs'),(Join-Path $source 'Logging/IModLogger.cs'),(Join-Path $source 'Integration/InteractionOrderOrigin.cs'))+
    @(Get-ChildItem -LiteralPath (Join-Path $source 'Domain') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
& $compiler /nologo /langversion:7.3 /warn:0 /target:exe "/out:$dir/probe.exe" @files
if ($LASTEXITCODE) { throw 'Interaction order harness compilation failed' }
& "$dir/probe.exe"
if ($LASTEXITCODE) { throw 'Interaction order regression' }
