# The record of a comparison of recorded windows, from one list of frames per run (KmcFrameRecord.cs). Used by Write-FrameRecord.ps1. Starts no game.
# Compiled together, before Frames.ps1 would compile the first of them alone.
if (-not ('KmcFrameFile' -as [type])) { Add-Type -ReferencedAssemblies 'System.Core' -Path (Join-Path $PSScriptRoot 'cavalier-plans/KmcFrameFile.cs'), (Join-Path $PSScriptRoot 'KmcFrameRecord.cs') }
. (Join-Path $PSScriptRoot 'CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'cavalier-plans/Frames.ps1')
if (-not ('KmcFrameRecord' -as [type])) { throw 'Frames.ps1 was loaded before FrameRecord.ps1: use a new PowerShell.' }
$script:KmcRecordLabels = @{ foot = 'A1,B1,A2,B2,A3,B3'; mounted = 'A1,B1,A2,B2,A3,B3'; fight = 'A1,B1,A2,B2,A3,B3'; idle = 'A1,B1' }
$script:KmcRecordInvariant = [Globalization.CultureInfo]::InvariantCulture
function ConvertFrom-KmcRecordNumber([string]$Text) { return [double]::Parse($Text, $script:KmcRecordInvariant) }

# One frame file as the record sees it.
function Get-KmcFrameRecord($File) { return New-Object KmcFrameRecord -ArgumentList $File, ([string[]]$script:KmcFrameSpans) }

# One series as Compare-CavalierFrames.ps1 judged it: all its runs in their order, each frame file with the very bytes that were judged. One entry per run.
function Read-KmcRecordSeries([string]$Workload, $Judged, [string]$EvidenceRoot) {
    if (-not $script:KmcRecordLabels.ContainsKey($Workload)) { throw "There is no series $Workload." }
    $runs = @($Judged.runs); $labels = @($runs | ForEach-Object { $_.label }) -join ','; if ($labels -cne $script:KmcRecordLabels[$Workload]) { throw "The series $Workload holds the runs $labels, not $($script:KmcRecordLabels[$Workload])." }
    $seen = @{}; $sides = @{}; $tokens = @{}; $like = $null
    foreach ($run in $runs) {
        if ($seen.ContainsKey([string]$run.run)) { throw "$($run.run) is in the series twice." }; $seen[[string]$run.run] = 1
        $path = Join-Path (Join-Path $EvidenceRoot $run.run) 'cavalier-frames.csv'; if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "$($run.run) has no frame file." }
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant(); if ($hash -cne $run.frameFile) { throw "The frame file of $($run.run) is not the one that was judged." }
        $file = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound); $id = $file.Identity
        foreach ($key in 'run','commit','dll','mvid') { if ($id[$key] -cne [string]$run.$key) { throw "The frame file of $($run.run) belongs to another $key." } }
        if ($tokens.ContainsKey($id['token'])) { throw "$($run.run) has the transaction of another run." }; $tokens[$id['token']] = 1
        if ($null -eq $like) { $like = $id }; foreach ($key in 'plan','frequency') { if ($id[$key] -cne $like[$key]) { throw "$($run.run) has another $key than the first run of its series." } }
        $side = ([string]$run.label).Substring(0, 1); $build = $id['commit'] + ' ' + $id['dll'] + ' ' + $id['mvid']
        if (-not $sides.ContainsKey($side)) { $sides[$side] = $build } elseif ($sides[$side] -cne $build) { throw "$($run.run) has another build than the first run of its side." }
        $riding = $file.WithState($script:KmcFrameState.mounted); $kind = if ($id['workload'] -cne 'walk') { $id['workload'] } elseif ($riding -eq $file.Rows) { 'mounted' } elseif ($riding) { 'a party that was mounted for part of it' } else { 'foot' }; if ($kind -cne $Workload) { throw "$($run.run) is a run of $kind, not of $Workload." }
        $record = Get-KmcFrameRecord $file; $numbers = $record.Numbers()
        # The reader that judged the run worked these out from the same file by itself.
        foreach ($pair in @('frames','frames'), @('seconds','seconds'), @('median_ms','median_ms'), @('p95_ms','p95_ms'), @('p99_ms','p99_ms'), @('max_ms','longest_ms'), @('gt33.3_per_min','over33_per_min'), @('gt50_per_min','over50_per_min'), @('gt100_per_min','over100_per_min'), @('gt50','over50'), @('gt50_with_gc','over50_with_collection'), @('collections','collections'), @('product_us','kmc_us_mean'), @('custody_us','custody_us_mean'), @('heap_growth_kb_per_frame','heap_growth_kb_per_frame_mean')) {
            $there = $run.numbers.($pair[0]); $here = $numbers[$pair[1]]; if (($null -eq $there) -ne ($null -eq $here) -or [Math]::Abs([double]$there - [double]$here) -gt 1e-9 * [Math]::Max(1, [Math]::Abs([double]$here))) { throw "$($run.run): the reader has $there for $($pair[0]), the record $here." } }
        [pscustomobject]@{ workload = $Workload; label = [string]$run.label; side = $side; run = [string]$run.run; commit = $id['commit']; dll = $id['dll']; mvid = $id['mvid']; plan = $id['plan']; token = $id['token']; frameFile = $hash; units = $run.units; buffs = (@($run.buffs) -join ' '); record = $record; numbers = $numbers }
    }
    if ($sides['A'] -ceq $sides['B']) { throw "Both sides of the series $Workload have the same build." }
}

# The whole record: the same two builds in every series, and no run or transaction twice.
function Assert-KmcRecordWhole([object[]]$Entries) {
    $builds = @{}; $seen = @{}
    foreach ($e in $Entries) {
        $build = $e.commit + ' ' + $e.dll + ' ' + $e.mvid; if (-not $builds.ContainsKey($e.side)) { $builds[$e.side] = $build } elseif ($builds[$e.side] -cne $build) { throw "$($e.run) has another build than side $($e.side) of the other series." }
        foreach ($key in ('run ' + $e.run), ('token ' + $e.token), ('file ' + $e.frameFile)) { if ($seen.ContainsKey($key)) { throw "$($e.run) is in the record twice." }; $seen[$key] = 1 }
    }
}

# The idle controls of the record are these two launches and no others of the same builds.
function Assert-KmcRecordIdle([object[]]$Entries, [string[]]$Runs) { $have = @($Entries | Where-Object { $_.workload -ceq 'idle' } | ForEach-Object { $_.run }) -join ','; if ($have -cne ($Runs -join ',')) { throw "The idle controls are $have, not $($Runs -join ',')." } }

# A file of the first record, in the very words in which it was published (line ends apart).
function Assert-KmcRecordPublished([string]$Path, [string]$Sha256) { if ((Get-KmcPlanHash (Read-KmcPlanText $Path)) -cne $Sha256) { throw "$(Split-Path -Leaf $Path) is not the file that was published." } }

# The launch log names exactly the measured runs, each once, under its own label and series and with this build and plan.
function Assert-KmcRecordLaunches([object[]]$Measured, [object[]]$Lines) {
    $named = @($Lines | ForEach-Object { [string]$_.'Unique approved run ID' } | Sort-Object); $want = @($Measured | ForEach-Object { $_.run } | Sort-Object)
    if (($named -join ',') -cne ($want -join ',')) { throw "The launch log does not name exactly the measured runs: $(@(Compare-Object $want $named | ForEach-Object { $_.InputObject }) -join ', ')." }
    foreach ($e in $Measured) { $line = @($Lines | Where-Object { $_.'Unique approved run ID' -ceq $e.run })[0]; $series = @{ foot = 'on foot'; mounted = 'mounted'; fight = 'real-time combat' }[$e.workload]; if ($line.Label -cne $e.label -or $line.Scenario -cnotlike "$series*") { throw "The launch log has $($e.run) as $($line.Scenario) $($line.Label)." }; foreach ($pair in @('Instrumented SHA','commit'), @('DLL SHA256','dll'), @('MVID','mvid'), @('Plan hash','plan')) { if ($line.($pair[0]) -cne $e.($pair[1])) { throw "The launch log names another $($pair[1]) for $($e.run)." } } }
}

# Everything that is published of a run besides its frames: request, game result, verdict, list of artifacts and receipt, each bound to the others and to these very frames.
function Read-KmcRecordEvidence($Entry, [string]$Folder) {
    function Json([string]$Name) { return ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $Folder $Name))) }
    $hash = [ordered]@{}; foreach ($pair in @('request','runtime-request.json'), @('game_result','runtime-game-result.json'), @('verdict','runtime-result.json'), @('artifact_list','runtime-artifacts.json'), @('receipt','cavalier-frames-finished.json')) {
        $path = Join-Path $Folder $pair[1]; if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "$($Entry.run) has no $($pair[1])." }; $hash[$pair[0]] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
    $request = Json 'runtime-request.json'; $game = Json 'runtime-game-result.json'; $verdict = Json 'runtime-result.json'; $list = Json 'runtime-artifacts.json'
    foreach ($pair in @('runId','run'), @('transactionToken','token'), @('commit','commit'), @('dllSha256','dll'), @('dllMvid','mvid')) { if ([string]$request.($pair[0]) -cne [string]$Entry.($pair[1])) { throw "The request of $($Entry.run) belongs to another $($pair[0])." } }
    if ([string]$request.cavalierPlan.sha256 -cne $Entry.plan -or (Get-KmcPlanHash ([string]$request.cavalierPlan.text)) -cne $Entry.plan) { throw "The request of $($Entry.run) belongs to another plan." }
    $played = $game.cavalierIsolatedCold.combatFixture.plan.identity; $name = [string]$request.cavalierPlan.name; if ($Entry.run -cnotmatch "^cav0[0-9]-plan-$([regex]::Escape($name))-[0-9]+\z" -or $played.name -cne $name -or $played.sha256 -cne $Entry.plan) { throw "The game of $($Entry.run) played another plan than its name and its request say." }
    [void](Assert-KmcFrameVerdict $request $game $verdict $hash.game_result); Assert-KmcFrameReceipt (Json 'cavalier-frames-finished.json') $request $hash.verdict $hash.game_result $hash.artifact_list
    $mine = @($list.artifacts | Where-Object { $_.relativePath -ceq 'cavalier-frames.csv' }); if ($list.runId -cne $Entry.run -or $mine.Count -ne 1 -or $mine[0].sha256 -cne $Entry.frameFile) { throw "The list of artifacts of $($Entry.run) does not name these frames." }
    $window = @($game.cavalierIsolatedCold.combatFixture.plan.steps | Where-Object { $_.id -ceq 'window' }); if ($window.Count -ne 1 -or $window[0].result.file.sha256 -cne $Entry.frameFile) { throw "The game result of $($Entry.run) does not name these frames." }
    $c = $window[0].result.conditions; if ($null -eq $c.units -or [string]$c.units -cne [string]$Entry.units -or (@($c.buffs) -join ' ') -cne $Entry.buffs) { throw "The game result of $($Entry.run) tells other units or buffs than the judged series." }
    return [pscustomobject]@{ hash = $hash; verdict = $verdict; events = @($game.cavalierIsolatedCold.combatFixture.plan.events) }
}

# One published line against the recording: how many long frames the summary means, how many its list holds, and which of them the stopwatch does not confirm.
function Compare-KmcRecordPublished($Entry, $Summary, [object[]]$Listed) {
    $limit = [KmcFrameRecord]::Limits[0]; $real = New-Object 'System.Collections.Generic.HashSet[long]'; foreach ($row in $Entry.record.Over($limit)) { [void]$real.Add($row.Frame) }
    $unity = New-Object 'System.Collections.Generic.HashSet[long]'; foreach ($row in $Entry.record.Rows) { if ($row.UnityMs -gt $limit) { [void]$unity.Add($row.Frame) } }
    $told = New-Object 'System.Collections.Generic.HashSet[long]'; $most = 0.0; foreach ($line in $Listed) { if (-not $told.Add([long]$line.frame)) { throw "$($Entry.run) lists frame $($line.frame) twice." }; $most = [Math]::Max($most, (ConvertFrom-KmcRecordNumber $line.ms)) }
    $split = @($Entry.record.Split($limit))[0]; $row = [ordered]@{ workload = $Entry.workload; label = $Entry.label; run = $Entry.run; summary_over33 = [int][Math]::Round((ConvertFrom-KmcRecordNumber $Summary.over33_per_min) * (ConvertFrom-KmcRecordNumber $Summary.seconds) / 60); listed_over33 = $told.Count; corrected_over33 = $real.Count
        listed_but_not_over = @($told | Where-Object { -not $real.Contains($_) }).Count; over_but_not_listed = @($real | Where-Object { -not $told.Contains($_) }).Count; list_is_unity_clock = $told.SetEquals($unity)
        summary_longest_ms = (ConvertFrom-KmcRecordNumber $Summary.longest_ms); listed_longest_ms = $most; corrected_longest_ms = $Entry.numbers.longest_ms }
    foreach ($pair in @('first_split_frame','Frame'), @('first_split_start_ticks','Start'), @('first_split_end_ticks','End'), @('first_split_stopwatch_ms','Ms'), @('first_split_unity_ms','UnityMs')) { $row[$pair[0]] = $(if ($null -eq $split) { $null } else { $split.($pair[1]) }) }
    $row.first_split_in_summary = $(if ($null -eq $split) { $null } else { $split.Ms -gt $limit }); $row.first_split_in_old_list = $(if ($null -eq $split) { $null } else { $told.Contains($split.Frame) }); return [pscustomobject]$row
}

# One line of frame for a CSV. The measured parts that run outside the update stand beside it; measured_ms counts every part once.
function Get-KmcRecordLine($Entry, $Row) {
    $line = [ordered]@{ workload = $Entry.workload; label = $Entry.label; run = $Entry.run; frame = $Row.Frame; start_ticks = $Row.Start; end_ticks = $Row.End; end_s = $Row.EndS; ms = $Row.Ms; unity_ms = $Row.UnityMs; over50 = $Row.Ms -gt 50; over100 = $Row.Ms -gt 100
        collection = $(if ($Entry.record.Known) { $Row.Collection } else { $null }); frames_since_collection = $(if ($Row.SinceFrames -lt 0) { $null } else { $Row.SinceFrames }); ms_since_collection = $(if ($Row.SinceFrames -lt 0) { $null } else { $Row.SinceMs }); heap_start_kb = $Row.HeapStart / 1024.0; heap_change_kb = $Row.HeapChange / 1024.0
        measured_ms = $Row.MeasuredMs; unmeasured_ms = $Row.UnmeasuredMs; kmc_us = $Row.KmcUs; recorder_us = $Row.RecorderUs }
    $line.parts_over_100ms = $Entry.record.LongParts($Row)
    foreach ($part in $script:KmcFrameSpans) { $line[$part + '_us'] = $Entry.record.PartUs($Row, $part) }
    $line.walking = $Row.Moving; $line.moved_mm = $Row.MovedMm; $line.rider_off_mm = $(if ($Row.ResidualMm -lt 0) { $null } else { $Row.ResidualMm }); $line.orders = $Row.Orders; return $line
}

# The frames from two before each collection to five after it, as far as the window holds them, and whether a second stop followed. What the trace tells of a frame stands beside it.
function Get-KmcRecordAround($Entry, [hashtable]$Told) {
    $stops = @{}; $after = @{}; foreach ($row in $Entry.record.SecondStops()) { $stops[$row.Index] = 1; $after[$row.Index - $row.SinceFrames] = 1 }; $rows = $Entry.record.Rows; $n = 0
    foreach ($gc in $Entry.record.Collections()) { $n++
        foreach ($at in -2..5) { $i = $gc.Index + $at; if ($i -lt 0 -or $i -ge $rows.Length) { continue }
            $line = [ordered]@{ workload = $Entry.workload; label = $Entry.label; run = $Entry.run; collection_number = $n; collection_frame = $gc.Frame; second_stop_followed = $after.ContainsKey($gc.Index); offset = $at; is_second_stop = ($stops.ContainsKey($i) -and $i - $rows[$i].SinceFrames -eq $gc.Index) }
            $own = Get-KmcRecordLine $Entry $rows[$i]; foreach ($key in $own.Keys) { if (-not $line.Contains($key)) { $line[$key] = $own[$key] } }
            $line.trace = $(if ($Told -and $Told.ContainsKey($rows[$i].Frame)) { $Told[$rows[$i].Frame] -join ' ' } else { '' }); [pscustomobject]$line } }
}

# The test's own check in the frames from 33.3 to 50 ms and in the shorter ones, all without a collection: medians of one run.
function Get-KmcRecordCustody($Entry) {
    $r = $Entry.record; $mid = $r.Within(33.3, 50, $false); $rest = $r.Within(0, 33.3, $false); $line = [ordered]@{ workload = $Entry.workload; label = $Entry.label; run = $Entry.run; frames = $mid.Length; shorter_frames = $rest.Length }
    foreach ($part in 'custody','kmc','unmeasured') { $line[$part + '_ms'] = $r.MedianMs($mid, $part); $line[$part + '_ms_shorter'] = $r.MedianMs($rest, $part) }; $line.most_within_2s = $r.Densest($mid, 2); $line.in_groups_within_2s = $r.Grouped($mid, 2); return $line
}

function Write-KmcRecordText([string]$Text, [string]$Path) { $bytes = (New-Object Text.UTF8Encoding($false)).GetBytes($Text); $stream = [IO.File]::Open([IO.Path]::GetFullPath($Path), [IO.FileMode]::CreateNew); try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() } }
# Objects or ordered tables with the same fields as one CSV, into a file that does not exist yet.
function Write-KmcRecordCsv([object[]]$Rows, [string]$Path) {
    $text = New-Object Text.StringBuilder; $names = $null
    foreach ($row in $Rows) { $table = $row; if ($row -isnot [Collections.IDictionary]) { $table = [ordered]@{}; foreach ($p in $row.PSObject.Properties) { $table[$p.Name] = $p.Value } }
        if ($null -eq $names) { $names = @($table.Keys); [void]$text.Append(($names -join ',')).Append("`n") } elseif ((@($table.Keys) -join ',') -cne ($names -join ',')) { throw 'The lines of one table have different fields.' }
        $values = New-Object object[] $table.Count; $table.Values.CopyTo($values, 0); [void]$text.Append([KmcFrameRecord]::Line($values)).Append("`n") }
    Write-KmcRecordText $text.ToString() $Path
}
