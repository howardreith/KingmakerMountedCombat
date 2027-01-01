# The record of a comparison of recorded windows, from one list of frames per run (KmcFrameRecord.cs). Used by Write-FrameRecord.ps1. Starts no game.
# Compiled together, before Frames.ps1 would compile the first of them alone.
if (-not ('KmcFrameFile' -as [type])) { Add-Type -ReferencedAssemblies 'System.Core' -Path (Join-Path $PSScriptRoot 'cavalier-plans/KmcFrameFile.cs'), (Join-Path $PSScriptRoot 'KmcFrameRecord.cs') }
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
    $seen = @{}; $sides = @{}
    foreach ($run in $runs) {
        if ($seen.ContainsKey([string]$run.run)) { throw "$($run.run) is in the series twice." }; $seen[[string]$run.run] = 1
        $path = Join-Path (Join-Path $EvidenceRoot $run.run) 'cavalier-frames.csv'; if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "$($run.run) has no frame file." }
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant(); if ($hash -cne $run.frameFile) { throw "The frame file of $($run.run) is not the one that was judged." }
        $file = [KmcFrameFile]::Read($path, $script:KmcFrameColumns, $script:KmcFrameBound); $id = $file.Identity
        foreach ($key in 'run','commit','dll','mvid') { if ($id[$key] -cne [string]$run.$key) { throw "The frame file of $($run.run) belongs to another $key." } }
        $side = ([string]$run.label).Substring(0, 1); $build = $id['commit'] + ' ' + $id['dll'] + ' ' + $id['mvid']
        if (-not $sides.ContainsKey($side)) { $sides[$side] = $build } elseif ($sides[$side] -cne $build) { throw "$($run.run) has another build than the first run of its side." }
        $kind = if ($id['workload'] -cne 'walk') { $id['workload'] } elseif ($file.WithState($script:KmcFrameState.mounted) -eq $file.Rows) { 'mounted' } else { 'foot' }; if ($kind -cne $Workload) { throw "$($run.run) is a run of $kind, not of $Workload." }
        $record = Get-KmcFrameRecord $file; $numbers = $record.Numbers()
        # The reader that judged the run worked these out from the same file by itself.
        foreach ($pair in @('frames','frames'), @('seconds','seconds'), @('median_ms','median_ms'), @('p95_ms','p95_ms'), @('p99_ms','p99_ms'), @('max_ms','longest_ms'), @('gt33.3_per_min','over33_per_min'), @('gt50_per_min','over50_per_min'), @('gt100_per_min','over100_per_min'), @('gt50','over50'), @('gt50_with_gc','over50_with_collection'), @('collections','collection_frames'), @('product_us','kmc_us_mean'), @('custody_us','custody_us_mean'), @('heap_growth_kb_per_frame','heap_growth_kb_per_frame_mean')) {
            $there = $run.numbers.($pair[0]); $here = $numbers[$pair[1]]; if (($null -eq $there) -ne ($null -eq $here) -or [Math]::Abs([double]$there - [double]$here) -gt 1e-9 * [Math]::Max(1, [Math]::Abs([double]$here))) { throw "$($run.run): the reader has $there for $($pair[0]), the record $here." } }
        [pscustomobject]@{ workload = $Workload; label = [string]$run.label; side = $side; run = [string]$run.run; commit = $id['commit']; dll = $id['dll']; mvid = $id['mvid']; plan = $id['plan']; frameFile = $hash; units = $run.units; buffs = (@($run.buffs) -join ' '); record = $record; numbers = $numbers }
    }
    if ($sides['A'] -ceq $sides['B']) { throw "Both sides of the series $Workload have the same build." }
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
        collection = $(if ($Entry.record.Known) { $Row.Collection } else { $null }); frames_since_collection = $(if ($Row.SinceFrames -lt 0) { $null } else { $Row.SinceFrames }); ms_since_collection = $(if ($Row.SinceFrames -lt 0) { $null } else { $Row.SinceMs }); heap_change_kb = $Row.HeapChange / 1024.0
        measured_ms = $Row.MeasuredMs; unmeasured_ms = $Row.UnmeasuredMs; kmc_us = $Row.KmcUs; recorder_us = $Row.RecorderUs }
    foreach ($part in 'host','custody','trace','pairs','turn','riderSync','riderPose','hookMove','hookAnimation','hookPointer','hookEngagement') { $line[$part + '_us'] = $Entry.record.PartUs($Row, $part) }
    $line.walking = $Row.Moving; $line.moved_mm = $Row.MovedMm; $line.rider_off_mm = $(if ($Row.ResidualMm -lt 0) { $null } else { $Row.ResidualMm }); $line.orders = $Row.Orders; return $line
}

# The frames from two before each collection to five after it, as far as the window holds them, and whether a second stop followed. What the trace tells of a frame stands beside it.
function Get-KmcRecordAround($Entry, [hashtable]$Told) {
    $stops = @{}; foreach ($row in $Entry.record.SecondStops()) { $stops[$row.Index - $row.SinceFrames] = $row.Index }; $rows = $Entry.record.Rows; $n = 0
    foreach ($gc in $Entry.record.Collections()) { $n++
        foreach ($at in -2..5) { $i = $gc.Index + $at; if ($i -lt 0 -or $i -ge $rows.Length) { continue }
            $line = [ordered]@{ workload = $Entry.workload; label = $Entry.label; run = $Entry.run; collection_number = $n; collection_frame = $gc.Frame; second_stop_followed = $stops.ContainsKey($gc.Index); offset = $at; is_second_stop = ($stops.ContainsKey($gc.Index) -and $stops[$gc.Index] -eq $i) }
            $own = Get-KmcRecordLine $Entry $rows[$i]; foreach ($key in $own.Keys) { if (-not $line.Contains($key)) { $line[$key] = $own[$key] } }
            $line.trace = $(if ($Told -and $Told.ContainsKey($rows[$i].Frame)) { $Told[$rows[$i].Frame] -join ' ' } else { '' }); [pscustomobject]$line } }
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
