# The encounter-restart scenarios on the offline game table of draft PR #161: the installed game's own controllers, commands, turns and rules
# on stand-in Unity, no game window, no saves. The table is not on main, so it is taken from one pinned revision into obj/ and removed again.
# -DllPath judges any build with the same scenarios, before or after a change. When the table is on main, Restart.cs belongs beside its other scenarios.
[CmdletBinding()]
param([string]$DllPath, [string]$Scenario = 'Restart.')
$ErrorActionPreference = 'Stop'
$table = 'a0791eebe709589ed540e2c325478007072339e9'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $DllPath) { $DllPath = Join-Path $root 'bin/Release/KingmakerMountedCombat.dll' }
$DllPath = (Resolve-Path -LiteralPath $DllPath).ProviderPath
& git -C $root cat-file -e "$table^{commit}" 2>$null
if ($LASTEXITCODE) { throw "The pinned table is not in this clone. Fetch it first: git fetch origin codex/mounted-combat-exploration" }
$work = Join-Path $root ('obj/EncounterRestart/' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $work)
try {
    $archive = Join-Path $work 'table.zip'
    & git -C $root archive --format=zip "--output=$archive" $table tests/MountedInteractions scripts/Test-MountedInteractionBehavior.ps1
    if ($LASTEXITCODE) { throw 'The pinned table could not be read.' }
    Expand-Archive -LiteralPath $archive -DestinationPath $work
    Copy-Item -LiteralPath (Join-Path $root 'LocalGamePaths.props') -Destination $work
    Copy-Item -LiteralPath (Join-Path $root 'tests/EncounterRestart/Restart.cs') -Destination (Join-Path $work 'tests/MountedInteractions')
    Write-Host "Table: $table"
    & (Join-Path $work 'scripts/Test-MountedInteractionBehavior.ps1') -DllPath $DllPath -Scenario $Scenario
}
finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
