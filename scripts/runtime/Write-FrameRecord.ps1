[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$EvidenceRoot, [Parameter(Mandatory = $true)][string]$JudgedRoot, [Parameter(Mandatory = $true)][string]$Published, [Parameter(Mandatory = $true)][string]$Output)
# Writes the corrected record of the comparison of #172 beside the first one, which stays as it was published. EvidenceRoot holds the folders of the 18 runs and the two idle controls,
# JudgedRoot what Compare-CavalierFrames.ps1 wrote for each series (compare-foot, -mounted, -fight, -idle), Published the first runs.csv, long-frames.csv and launch-log.csv.
# Every table comes from one list of frames per run (FrameRecord.ps1). Reads evidence, starts no game, and writes only into a new folder.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'FrameRecord.ps1'); . (Join-Path $PSScriptRoot 'FrameRecordTables.ps1')
$Output = [IO.Path]::GetFullPath($Output); if (Test-Path -LiteralPath $Output) { throw "$Output exists." }
function Read-Json([string]$Path) { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($Path)) }
foreach ($pin in @('runs.csv','15ffe1b749b5fc054d409305efd9f15c1381068b695d6482f7bc6f2de1ebfa48'), @('long-frames.csv','7946d80cfcee0636870a8040063a3c0769c1c91711492f906544bf313aae7b31'), @('launch-log.csv','7fea6081b36c77fa4cfcc63e3e091f246432aada87ff2b8ea7f3196cbbe6cec5')) { Assert-KmcRecordPublished (Join-Path $Published $pin[0]) $pin[1] }
$summaries = @(Import-Csv -LiteralPath (Join-Path $Published 'runs.csv')); $listed = @{}; foreach ($line in Import-Csv -LiteralPath (Join-Path $Published 'long-frames.csv')) { $key = $line.workload + ' ' + $line.label; if (-not $listed.ContainsKey($key)) { $listed[$key] = New-Object Collections.ArrayList }; [void]$listed[$key].Add($line) }
$log = @(Import-Csv -LiteralPath (Join-Path $Published 'launch-log.csv')); $launches = @{}; foreach ($line in $log) { $launches[$line.'Unique approved run ID'] = $line }
$entries = @(foreach ($series in 'foot','mounted','fight','idle') { Read-KmcRecordSeries $series (Read-Json (Join-Path $JudgedRoot "compare-$series/runs.json")) $EvidenceRoot })
$measured = @($entries | Where-Object { $_.workload -cne 'idle' }); if ($measured.Count -ne 18 -or $summaries.Count -ne 18 -or $log.Count -ne 18 -or $entries.Count -ne 20) { throw 'The record needs its 18 runs and two idle controls.' }
Assert-KmcRecordWhole $entries; Assert-KmcRecordIdle $entries 'cav08-plan-frames-idle-01','cav08-plan-frames-idle-02'; Assert-KmcRecordLaunches $measured $log

$runs = @(); $sources = @(); $long = New-Object Collections.ArrayList; $around = New-Object Collections.ArrayList; $check = @(); $custody = @()
foreach ($e in $entries) {
    $folder = Join-Path $EvidenceRoot $e.run; $line = [ordered]@{ workload = $e.workload; label = $e.label; run = $e.run; commit = $e.commit; frame_file_sha256 = $e.frameFile }; foreach ($name in $e.numbers.Keys) { $line[$name] = $e.numbers[$name] }; $line.units = $e.units; $line.buffs = $e.buffs; $runs += $line
    $evidence = Read-KmcRecordEvidence $e $folder; $verdict = $evidence.verdict; $launch = $launches[$e.run]; $told = if ($null -eq $launch) { '' } else { $launch.Result }
    $sources += [ordered]@{ workload = $e.workload; label = $e.label; run = $e.run; commit = $e.commit; dll_sha256 = $e.dll; mvid = $e.mvid; plan_sha256 = $e.plan; frame_file_sha256 = $e.frameFile; request_sha256 = $evidence.hash.request; game_result_sha256 = $evidence.hash.game_result
        verdict_sha256 = $evidence.hash.verdict; artifact_list_sha256 = $evidence.hash.artifact_list; receipt_sha256 = $evidence.hash.receipt; runner_verdict = $verdict.status; mods_restored = [bool]$verdict.modsRestored; saves_protected = [bool]$verdict.saveProtectionPassed
        kmtest_verdict = $(if ($told -clike '*kmtest: unknown*') { 'unknown' } elseif ($told -clike '*kmtest: pass*') { 'pass' } elseif ($told) { throw "The launch log has no verdict of kmtest for $($e.run)." } else { 'not in the launch log' }); recovered_from_laptop = $(if ($told -clike '*RECOVERED FROM THE LAPTOP: pass*') { 'pass' } else { '' }) }
    $custody += Get-KmcRecordCustody $e
    foreach ($row in $e.record.Over([KmcFrameRecord]::Limits[0])) { [void]$long.Add((Get-KmcRecordLine $e $row)) }
    # Orders, strikes and the like that the trace of the run tells of these frames.
    $events = @{}; $first = $e.record.Rows[0].Frame; $end = $e.record.Rows[-1].Frame
    foreach ($v in $evidence.events) { if ($v.f -lt $first -or $v.f -gt $end -or $v.step -cne 'window') { continue }; $p = $v.PSObject.Properties; $text = @('k','phase','type','unit','by' | ForEach-Object { if ($p[$_]) { $p[$_].Value } }) -join ':'; if (-not $events.ContainsKey([long]$v.f)) { $events[[long]$v.f] = @() }; $events[[long]$v.f] += $text }
    foreach ($line in Get-KmcRecordAround $e $events) { [void]$around.Add($line) }
    if ($e.workload -cne 'idle') { $summary = @($summaries | Where-Object { $_.run -ceq $e.run }); if ($summary.Count -ne 1 -or $summary[0].label -cne $e.label) { throw "The published summary has no line for $($e.run)." }; $check += Compare-KmcRecordPublished $e $summary[0] $listed[$e.workload + ' ' + $e.label].ToArray() }
}

[void](New-Item -ItemType Directory -Path $Output)
Write-KmcRecordCsv $runs (Join-Path $Output 'runs.csv'); Write-KmcRecordCsv $long (Join-Path $Output 'long-frames.csv'); Write-KmcRecordCsv $around (Join-Path $Output 'around-collections.csv'); Write-KmcRecordCsv $check (Join-Path $Output 'reconciliation.csv'); Write-KmcRecordCsv $sources (Join-Path $Output 'sources.csv'); Write-KmcRecordCsv $custody (Join-Path $Output 'custody.csv')
# The page and the cases are written from the files just written and from nothing else, so that anybody can write them again.
$told = Get-KmcRecordTables $Output $Published; Write-KmcRecordCsv $told.cases (Join-Path $Output 'cases.csv'); Write-KmcRecordText $told.page (Join-Path $Output 'TABLES.md')
"$($long.Count) frames over 33.3 ms ($(@($long | Where-Object { $_.workload -cne 'idle' }).Count) in the 18 runs), written to $Output"
