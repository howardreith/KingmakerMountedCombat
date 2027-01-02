[CmdletBinding()]
param([Parameter(Mandatory)][string]$Budget, [string]$Out = 'docs/evidence/known-issues-2/lion-foot-reader.txt')
# Runs Test-CavalierPlanReader.ps1 once on the committed state of this worktree and writes what it said, all of it, with its exit code, seconds, commit and
# built mod, and the sprint's test budget (the workflow budget file, read and not changed) as it stood then. Nothing is started but that offline check.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
function Read-Git([string[]]$Words) { $said = @(& git -C $repo @Words); if ($LASTEXITCODE -ne 0) { throw ('git ' + ($Words -join ' ')) }; return $said }
$commit = @(Read-Git @('rev-parse', 'HEAD'))[0]
$changed = @(Read-Git @('status', '--porcelain', '--untracked-files=all'))
if ($changed.Count) { throw ('The record is for a commit, and this worktree has changes: ' + ($changed -join '; ')) }
$product = Get-Item -LiteralPath (Join-Path $repo 'bin/Release/KingmakerMountedCombat.dll')
$committed = [DateTimeOffset]::Parse(@(Read-Git @('log', '-1', '--format=%cI'))[0]).UtcDateTime
if ($product.LastWriteTimeUtc -lt $committed) { throw 'The mod was built before this commit. Build first.' }
$hash = { param($path) (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant() }
$started = [DateTime]::UtcNow; $clock = [Diagnostics.Stopwatch]::StartNew()
$said = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $repo 'scripts/Test-CavalierPlanReader.ps1') 2>&1 | ForEach-Object { [string]$_ })
$code = $LASTEXITCODE; $clock.Stop(); $seconds = $clock.Elapsed.TotalSeconds.ToString('F1', [Globalization.CultureInfo]::InvariantCulture)
$sound = @($said | Where-Object { $_ -cmatch '^ *PASS OFFLINE liege-foot.*agree on a correct run$' }).Count
$refused = @($said | Where-Object { $_ -cmatch '^ *PASS OFFLINE refused ' }).Count
$failed = @($said | Where-Object { $_ -cmatch '^ *FAIL' }).Count
$file = Get-Content -Raw -LiteralPath $Budget | ConvertFrom-Json
$used = [double](@($file.entries | ForEach-Object { [double]$_.seconds }) | Measure-Object -Sum).Sum
$minutes = { param($value) ([double]$value / 60).ToString('F1', [Globalization.CultureInfo]::InvariantCulture) }
$gate = @($file.entries | Where-Object { [string]$_.selection -clike 'Candidate*' }) | Select-Object -Last 1
$left = [double]$file.allowanceMinutes * 60 - $used
$lines = @(
    'The reader of the plan liege-foot, by itself and offline, on the development machine. No game was started. Written by scripts/cavalier/New-LionReaderRecord.ps1; the output is complete.',
    '',
    ('Commit: ' + $commit + ' (no changes in the worktree)'),
    ('Built mod: ' + (& $hash $product.FullName) + ', built ' + $product.LastWriteTimeUtc.ToString('yyyy-MM-ddTHH:mm:ssZ')),
    'Files of the check (SHA-256):')
foreach ($name in 'scripts/Test-CavalierPlanReader.ps1', 'scripts/cavalier/Test-LiegeFootPlan.ps1', 'scripts/Test-CavalierPlan.ps1') { $lines += ('  ' + $name + ': ' + (& $hash (Join-Path $repo $name))) }
$lines += @(
    ('Started: ' + $started.ToString('yyyy-MM-ddTHH:mm:ssZ')),
    'Command: powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-CavalierPlanReader.ps1',
    ('Exit code: ' + $code),
    ('Seconds: ' + $seconds),
    ('Counted from the output below: ' + $sound + ' sound worlds accepted, ' + $refused + ' altered ones refused, ' + $failed + ' failed.'),
    '',
    'Output',
    $said,
    '',
    ('Test budget of this sprint (' + $file.budgetId + ') when this ran: ' + $file.allowanceMinutes + ' minutes allowed, ' + (& $minutes $used) + ' used, ' + (& $minutes $left) + ' left; one block may take ' + $file.blockCeilingMinutes + '.'))
foreach ($entry in $file.entries) { $lines += ('  ' + ([DateTime]$entry.startedUtc).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ') + ', ' + $entry.seconds + ' s, ' + $entry.status + ': ' + ([string]$entry.selection).Split(':')[0] + $(if ([double]$entry.seconds -gt 60 * [double]$file.blockCeilingMinutes) { ', longer than one block may take' } else { '' })) }
$lines += '  This check was run directly and not through the controller, which therefore has no entry for it; its seconds are above.'
if ($null -ne $gate) { $lines += ('  The next whole check of this pull request needs about ' + (& $minutes $gate.seconds) + ' minutes. ' + $(if ([double]$gate.seconds -gt $left) { 'That does not fit: it waits for the owner to raise the limit, and was not run.' } else { 'That fits.' })) }
[IO.File]::WriteAllText((Join-Path $repo $Out), (($lines | ForEach-Object { $_ }) -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding $false))
Write-Output ('Written: ' + $Out + ', exit code ' + $code)
if ($code -ne 0 -or $sound -ne 4 -or $refused -ne 19 -or $failed -ne 0) { exit 1 }
