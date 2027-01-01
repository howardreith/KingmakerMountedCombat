[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$EvidenceRoot, [Parameter(Mandatory = $true)][string]$JudgedRoot, [Parameter(Mandatory = $true)][string]$Published, [Parameter(Mandatory = $true)][string]$Output)
# Writes the corrected record of the comparison of #172 beside the first one, which stays as it was published. EvidenceRoot holds the folders of the 18 runs and the two idle controls,
# JudgedRoot what Compare-CavalierFrames.ps1 wrote for each series (compare-foot, -mounted, -fight, -idle), Published the first runs.csv, long-frames.csv and launch-log.csv.
# Every table comes from one list of frames per run (FrameRecord.ps1). Reads evidence, starts no game, and writes only into a new folder.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'FrameRecord.ps1')
$Output = [IO.Path]::GetFullPath($Output); if (Test-Path -LiteralPath $Output) { throw "$Output exists." }
function Read-Json([string]$Path) { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($Path)) }
function Hash([string]$Path) { return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() }
$summaries = @(Import-Csv -LiteralPath (Join-Path $Published 'runs.csv')); $listed = @{}; foreach ($line in Import-Csv -LiteralPath (Join-Path $Published 'long-frames.csv')) { $key = $line.workload + ' ' + $line.label; if (-not $listed.ContainsKey($key)) { $listed[$key] = New-Object Collections.ArrayList }; [void]$listed[$key].Add($line) }
$launches = @{}; foreach ($line in Import-Csv -LiteralPath (Join-Path $Published 'launch-log.csv')) { $launches[$line.'Unique approved run ID'] = $line }
$entries = @(foreach ($series in 'foot','mounted','fight','idle') { Read-KmcRecordSeries $series (Read-Json (Join-Path $JudgedRoot "compare-$series/runs.json")) $EvidenceRoot })
$measured = @($entries | Where-Object { $_.workload -cne 'idle' }); if ($measured.Count -ne 18 -or $summaries.Count -ne 18 -or $launches.Count -ne 18) { throw 'The record needs its 18 runs.' }

$runs = @(); $sources = @(); $long = New-Object Collections.ArrayList; $around = New-Object Collections.ArrayList; $check = @()
foreach ($e in $entries) {
    $folder = Join-Path $EvidenceRoot $e.run; $line = [ordered]@{ workload = $e.workload; label = $e.label; run = $e.run; commit = $e.commit; frame_file_sha256 = $e.frameFile }; foreach ($name in $e.numbers.Keys) { $line[$name] = $e.numbers[$name] }; $line.units = $e.units; $line.buffs = $e.buffs; $runs += $line
    $verdict = Read-Json (Join-Path $folder 'runtime-result.json'); $request = Read-Json (Join-Path $folder 'runtime-request.json'); $launch = $launches[$e.run]; $told = if ($null -eq $launch) { '' } else { $launch.Result }
    if ($null -ne $launch) { foreach ($pair in @('Instrumented SHA','commit'), @('DLL SHA256','dll'), @('MVID','mvid'), @('Plan hash','plan')) { if ($launch.($pair[0]) -cne $e.($pair[1])) { throw "The launch log names another $($pair[1]) for $($e.run)." } } }
    $sources += [ordered]@{ workload = $e.workload; label = $e.label; run = $e.run; commit = $e.commit; dll_sha256 = $e.dll; mvid = $e.mvid; plan_sha256 = $e.plan; frame_file_sha256 = $e.frameFile; request_sha256 = Hash (Join-Path $folder 'runtime-request.json'); game_result_sha256 = Hash (Join-Path $folder 'runtime-game-result.json')
        verdict_sha256 = Hash (Join-Path $folder 'runtime-result.json'); artifact_list_sha256 = Hash (Join-Path $folder 'runtime-artifacts.json'); receipt_sha256 = Hash (Join-Path $folder 'cavalier-frames-finished.json'); runner_verdict = $verdict.status; mods_restored = [bool]$verdict.modsRestored; saves_protected = [bool]$verdict.saveProtectionPassed
        kmtest_verdict = $(if ($told -clike '*kmtest: unknown*') { 'unknown' } elseif ($told -clike '*kmtest: pass*') { 'pass' } elseif ($told) { throw "The launch log has no verdict of kmtest for $($e.run)." } else { 'not in the launch log' }); recovered_from_laptop = $(if ($told -clike '*RECOVERED FROM THE LAPTOP: pass*') { 'pass' } else { '' }) }
    if ($request.runId -cne $e.run) { throw "The request of $($e.run) belongs to another run." }
    foreach ($row in $e.record.Over([KmcFrameRecord]::Limits[0])) { [void]$long.Add((Get-KmcRecordLine $e $row)) }
    # Orders, strikes and the like that the trace of the run tells of these frames.
    $events = @{}; $game = Read-Json (Join-Path $folder 'runtime-game-result.json'); $first = $e.record.Rows[0].Frame; $end = $e.record.Rows[-1].Frame
    foreach ($v in $game.cavalierIsolatedCold.combatFixture.plan.events) { if ($v.f -lt $first -or $v.f -gt $end -or $v.step -cne 'window') { continue }; $p = $v.PSObject.Properties; $text = @('k','phase','type','unit','by' | ForEach-Object { if ($p[$_]) { $p[$_].Value } }) -join ':'; if (-not $events.ContainsKey([long]$v.f)) { $events[[long]$v.f] = @() }; $events[[long]$v.f] += $text }
    foreach ($line in Get-KmcRecordAround $e $events) { [void]$around.Add($line) }
    if ($e.workload -cne 'idle') { $summary = @($summaries | Where-Object { $_.run -ceq $e.run }); if ($summary.Count -ne 1 -or $summary[0].label -cne $e.label) { throw "The published summary has no line for $($e.run)." }; $check += Compare-KmcRecordPublished $e $summary[0] $listed[$e.workload + ' ' + $e.label].ToArray() }
}

# ---- the tables of the page
$text = New-Object Text.StringBuilder; function Say([string]$Line = '') { [void]$text.Append($Line).Append("`n") }
function Show($Value, [int]$Digits) { if ($null -eq $Value) { return '-' }; return ([double]$Value).ToString("N$Digits", $script:KmcRecordInvariant) }
function Middle([object[]]$Values) { return [KmcFrameRecord]::Median([double[]]@($Values | Where-Object { $null -ne $_ })) }
Say '# Tables of the corrected record'; Say; Say 'Written by `scripts/runtime/Write-FrameRecord.ps1` from the frame files; not edited by hand. Every length of a frame is stopwatch start to stopwatch start. A and B hold the median of the three runs of a side.'
$table = @('Median frame, ms','median_ms',2), @('95th percentile, ms','p95_ms',2), @('99th percentile, ms','p99_ms',2), @('Longest, ms','longest_ms',1), @('Frames over 33.3 ms','over33',0), @('Frames from 33.3 to 50 ms','from33to50',0), @('Frames over 50 ms','over50',0), @('Frames over 100 ms','over100',0), @('of these, with a collection','over100_with_collection',0), @('Second stops','second_stops',0),
    @('Over 33.3 ms, a minute','over33_per_min',1), @('Over 50 ms, a minute','over50_per_min',1), @('Frames with a collection','collection_frames',0), @('Seconds between two, median','seconds_between_median',1), @('Length of a whole frame with a collection, median ms','collection_frame_ms_median',0), @('Heap growth seen between frames, mean KB a frame (estimate)','heap_growth_kb_per_frame_mean',0),
    @('Heap growth between collections, median MB/s (estimate)','heap_growth_mb_per_s_median',2), @('Heap just before a collection, median MB','heap_before_collection_mb_median',0), @('KMC update without the test host, mean microseconds','kmc_us_mean',0), @('KMC update without the test host, median microseconds','kmc_us_median',0), @('Custody check of the test, mean microseconds','custody_us_mean',0), @('Custody check of the test, median microseconds','custody_us_median',0)
foreach ($series in @('foot','On foot'), @('mounted','Mounted'), @('fight','Fight in real time')) {
    $six = @($entries | Where-Object { $_.workload -ceq $series[0] }); Say; Say "## $($series[1])"; Say; Say ('| | ' + (@($six | ForEach-Object { $_.label }) -join ' | ') + ' | A | B |'); Say ('|---|' + '---|' * 8)
    foreach ($t in $table) { $v = @($six | ForEach-Object { ,$_.numbers[$t[1]] }); Say ("| $($t[0]) | " + (@($v | ForEach-Object { Show $_ $t[2] }) -join ' | ') + " | $(Show (Middle $v[0], $v[2], $v[4]) $t[2]) | $(Show (Middle $v[1], $v[3], $v[5]) $t[2]) |") } }
Say; Say '## Idle controls, one launch each'; Say; Say '| | A1 | B1 |'; Say '|---|---|---|'; $two = @($entries | Where-Object { $_.workload -ceq 'idle' }); foreach ($t in $table) { Say "| $($t[0]) | $(Show $two[0].numbers[$t[1]] $t[2]) | $(Show $two[1].numbers[$t[1]] $t[2]) |" }
Say; Say '## Published and corrected count of frames over 33.3 ms'; Say; Say '| Run | Meant by the summary | In the first list | Corrected | Listed, but not over | Over, but not listed | Longest: summary, first list, corrected (ms) |'; Say ('|---|' + '---|' * 6)
foreach ($c in $check) { Say "| $($c.workload) $($c.label) | $($c.summary_over33) | $($c.listed_over33) | $($c.corrected_over33) | $($c.listed_but_not_over) | $($c.over_but_not_listed) | $(Show $c.summary_longest_ms 3), $(Show $c.listed_longest_ms 1), $(Show $c.corrected_longest_ms 4) |" }
$sum = { param($name) ($check | Measure-Object -Property $name -Sum).Sum }; Say "| All | $(& $sum 'summary_over33') | $(& $sum 'listed_over33') | $(& $sum 'corrected_over33') | $(& $sum 'listed_but_not_over') | $(& $sum 'over_but_not_listed') | |"

# The stretch around a collection, with and without a second stop: medians over the collections that have such a frame.
Say; Say '## Around the collections of the 18 runs'; Say; Say 'Median of each frame, counted from the one with the collection; milliseconds.'; Say; Say '| Frame | With a second stop: length | not measured | custody | KMC update | Without: length | not measured | custody | KMC update |'; Say ('|---|' + '---|' * 8)
$here = @($around | Where-Object { $_.workload -cne 'idle' })
$at8 = @{}; foreach ($line in $here) { $key = "$($line.offset) $($line.second_stop_followed)"; if (-not $at8.ContainsKey($key)) { $at8[$key] = New-Object Collections.ArrayList }; [void]$at8[$key].Add($line) }
foreach ($at in -2..5) { $cells = @(foreach ($followed in $true, $false) { $some = $at8["$at $followed"].ToArray(); Show (Middle @($some | ForEach-Object { $_.ms })) 1; Show (Middle @($some | ForEach-Object { $_.unmeasured_ms })) 1; Show (Middle @($some | ForEach-Object { $_.custody_us / 1000 })) 2; Show (Middle @($some | ForEach-Object { $_.kmc_us / 1000 })) 2 }); Say ("| $at | " + ($cells -join ' | ') + ' |') }
$stops = @($here | Where-Object { $_.is_second_stop }); Say; Say "$($stops.Count) second stops after $(@($here | Where-Object { $_.offset -eq 0 }).Count) collections: $(@($stops | Where-Object { $_.offset -eq 2 }).Count) two frames after it, $(@($stops | Where-Object { $_.offset -eq 3 }).Count) three frames after it."
Say "In them: length $(Show ($stops | Measure-Object ms -Minimum).Minimum 1) to $(Show ($stops | Measure-Object ms -Maximum).Maximum 1) ms, all measured parts together $(Show ($stops | Measure-Object measured_ms -Minimum).Minimum 2) to $(Show ($stops | Measure-Object measured_ms -Maximum).Maximum 2) ms, KMC update $(Show (($stops | Measure-Object kmc_us -Minimum).Minimum / 1000) 2) to $(Show (($stops | Measure-Object kmc_us -Maximum).Maximum / 1000) 2) ms, heap change $(Show ($stops | Measure-Object heap_change_kb -Minimum).Minimum 0) to $(Show ($stops | Measure-Object heap_change_kb -Maximum).Maximum 0) KB."

# A collection starts at a request for memory, so its stop lies inside whatever asked for it.
Say; Say '## Where the collections began'; Say; Say 'The measured part that holds more than 100 ms of the frame with the collection; the test parts are no part of ordinary play.'; Say; Say '| Series | Side | Collections | custody check of the test | trace of the test | KMC update | KMC hooks outside the update | not measured |'; Say ('|---|---|' + '---|' * 6)
$began = @($around | Where-Object { $_.offset -eq 0 } | ForEach-Object { [pscustomobject]@{ key = $_.workload + ' ' + $_.label.Substring(0, 1); part = $(if ($_.custody_us -gt 100000) { 'custody' } elseif ($_.trace_us -gt 100000) { 'trace' } elseif ($_.kmc_us -gt 100000) { 'kmc' } elseif ($_.measured_ms -gt 100) { 'hooks' } else { 'none' }) } })
foreach ($series in 'foot','mounted','fight','idle') { foreach ($side in 'A','B') { $some = @($began | Where-Object { $_.key -ceq "$series $side" }); Say ("| $series | $side | $($some.Count) | " + (@(foreach ($part in 'custody','trace','kmc','hooks','none') { @($some | Where-Object { $_.part -ceq $part }).Count }) -join ' | ') + ' |') } }

# The observer's own check in the frames from 33.3 to 50 ms and in the others that hold no collection. Nothing is subtracted.
Say; Say '## The custody check in frames from 33.3 to 50 ms without a collection'; Say; Say 'Medians in milliseconds; the other frames are those up to 33.3 ms without a collection.'; Say; Say '| Run | Such frames | custody there | custody elsewhere | KMC update there | KMC update elsewhere | not measured there | not measured elsewhere | most of them within 2 s |'; Say ('|---|' + '---|' * 8)
foreach ($e in $entries) { $r = $e.record; $mid = $r.Within(33.3, 50, $false); $rest = $r.Within(0, 33.3, $false)
    Say ("| $($e.workload) $($e.label) | $($mid.Length) | " + (@(foreach ($part in 'custody','kmc','unmeasured') { foreach ($some in $mid, $rest) { Show $r.MedianMs($some, $part) $(if ($part -ceq 'unmeasured') { 1 } else { 2 }) } }) -join ' | ') + " | $($r.Densest($mid, 2)) |") }
$blind = @($entries | ForEach-Object { $_.record.Blind() }) | Measure-Object -Minimum -Maximum
Say; Say "After a collection the heap reading hardly rises (less than 16 KB a frame) for $($blind.Minimum) to $($blind.Maximum) frames, the idle controls included. What is made in them is missing from the two estimates of heap growth."

# ---- the rows of the case list that these numbers belong to
function Of([string]$Series, [string]$Side, [string]$Name, [int]$Digits) { return Show (Middle @($entries | Where-Object { $_.workload -ceq $Series -and $_.side -ceq $Side } | ForEach-Object { $_.numbers[$Name] })) $Digits }
function Each([string]$Series, [string]$Side, [string]$Name) { return @($entries | Where-Object { $_.workload -ceq $Series -and $_.side -ceq $Side } | ForEach-Object { Show $_.numbers[$Name] 0 }) -join ', ' }
function Side([string]$Series, [string]$Side) { return "median frame $(Of $Series $Side 'median_ms' 2) ms, p95 $(Of $Series $Side 'p95_ms' 2), p99 $(Of $Series $Side 'p99_ms' 2); frames over 33.3 ms in each run: $(Each $Series $Side 'over33'); over 50: $(Each $Series $Side 'over50'); over 100: $(Each $Series $Side 'over100'); with a collection: $(Each $Series $Side 'collection_frames'); second stops: $(Each $Series $Side 'second_stops'); heap growth seen $(Of $Series $Side 'heap_growth_kb_per_frame_mean' 0) KB a frame (estimate); KMC update without the test host $(Of $Series $Side 'kmc_us_mean' 0) microseconds" }
$cases = @(foreach ($case in @('C02','idle'), @('C03','foot'), @('C04','mounted'), @('C05','fight')) { $of = @($entries | Where-Object { $_.workload -ceq $case[1] })
    $counts = @($of | ForEach-Object { "$($_.units) units; buffs $($_.buffs)" } | Select-Object -Unique); if ($counts.Count -ne 1) { throw "The runs of $($case[1]) had different units or buffs." }
    [ordered]@{ id = $case[0]; workload = $case[1]; runs = $of.Count; a = Side $case[1] 'A'; b = Side $case[1] 'B'; units_and_buffs = "$($counts[0]), the same in all $($of.Count) runs; the matcher does not look at them" } })

[void](New-Item -ItemType Directory -Path $Output)
Write-KmcRecordCsv $runs (Join-Path $Output 'runs.csv'); Write-KmcRecordCsv $long (Join-Path $Output 'long-frames.csv'); Write-KmcRecordCsv $around (Join-Path $Output 'around-collections.csv'); Write-KmcRecordCsv $check (Join-Path $Output 'reconciliation.csv'); Write-KmcRecordCsv $sources (Join-Path $Output 'sources.csv'); Write-KmcRecordCsv $cases (Join-Path $Output 'cases.csv'); Write-KmcRecordText $text.ToString() (Join-Path $Output 'TABLES.md')
"$($long.Count) frames over 33.3 ms ($(@($long | Where-Object { $_.workload -cne 'idle' }).Count) in the 18 runs), written to $Output"
