# The record of a comparison of recorded windows (scripts/runtime/FrameRecord.ps1, Write-FrameRecord.ps1). Offline and without a build: made-up frame files whose two clocks differ on
# purpose, series that must be refused, and the two published records, of which the first one is known to contradict itself. Reads no private evidence and says nothing about speed.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/FrameRecord.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Value, [string]$Label) { if ($Value) { $script:pass++; Write-Output "PASS $Label" } else { $script:fail++; Write-Output "FAIL $Label" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
function Refused([string]$What, [string]$Text, [scriptblock]$Body) { $said = Reason $Body; Check ([string]$said -clike "*$Text*") "$What is refused$(if ([string]$said -cnotlike "*$Text*") { " (said: $said)" })" }
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-frame-record-' + [guid]::NewGuid().ToString('N')); [void](New-Item -ItemType Directory -Path $folder)
try {
    # Frames as (ticks of the stopwatch, microseconds of Unity, a collection in it), ten million ticks a second.
    function New-File([string]$Path, [object[]]$Frames, [hashtable]$Id, [int]$State = 0) {
        $at = 5000000L; $gc = 3; $heap = 400000000L; $n = $Frames.Count; $spans = (@(foreach ($s in $script:KmcFrameSpans) { switch -CaseSensitive ($s) { 'update' { '1,30000,10000' } 'host' { '1,9000,4000' } 'custody' { '1,4000,4000' } 'riderPose' { '1,500,500' } default { '1,50,50' } } }) -join ',')
        $text = New-Object Text.StringBuilder; [void]$text.Append("# kmc-frames 1 $(@(foreach ($k in 'run','token','commit','dll','mvid','plan','workload') { "$k=$($Id[$k])" }) -join ' ') frequency=10000000 rows=$n`n$($script:KmcFrameColumns)`n")
        for ($i = 0; $i -lt $n; $i++) { $f = $Frames[$i]; [void]$text.Append("$i,$(7000 + $i),$at,$($f[1]),$gc,$heap,$State,0,0,-1,0,40,$spans`n"); $at += $f[0]; if ($f[2]) { $gc++; $heap = 300000000L } else { $heap += 102400 } }
        [void]$text.Append("close,$(7000 + $n),$at,$gc,$heap,$n`n"); [IO.File]::WriteAllText($Path, $text.ToString()); return [KmcFrameFile]::Read($Path, $script:KmcFrameColumns, $script:KmcFrameBound)
    }
    $id = @{ run = 'made-up'; token = 't'; commit = 'c'; dll = 'd'; mvid = 'm'; plan = 'p'; workload = 'walk' }

    # ---- one clock, one rule for the limits, and the last frame
    $frames = @(@(300000, 30000, 0), @(332999, 33400, 0), @(333000, 33400, 0), @(333001, 33200, 0), @(499999, 50100, 0), @(500000, 50100, 0), @(500001, 49900, 0), @(999999, 100100, 1), @(1000000, 100100, 0), @(1000001, 99900, 0), @(300000, 30000, 0), @(1200000, 110000, 0))
    $file = New-File (Join-Path $folder 'limits.csv') $frames $id; $r = Get-KmcFrameRecord $file; $m = $r.Numbers()
    Check ((@($r.Over(33.3) | ForEach-Object { $_.Frame }) -join ',') -ceq '7003,7004,7005,7006,7007,7008,7009,7011') 'over 33.3 ms: one tick below and the limit itself are not, one tick above is'
    Check ((@($r.Over(50) | ForEach-Object { $_.Frame }) -join ',') -ceq '7006,7007,7008,7009,7011') 'over 50 ms likewise'
    Check ((@($r.Over(100) | ForEach-Object { $_.Frame }) -join ',') -ceq '7009,7011') 'over 100 ms likewise'
    Check ($m.over33 -eq 8 -and $m.over50 -eq 5 -and $m.over100 -eq 2 -and $m.from33to50 -eq 3) 'the counts are those of the lists'
    Check ($m.longest_ms -eq 120 -and $m.longest_frame -eq 7011 -and $r.Rows[11].End -eq $file.CloseAt) 'the longest frame is the last one, up to the closing row'
    Check ([Math]::Abs($m.over33_per_min - 8 / ($m.seconds / 60)) -lt 1e-9 -and [Math]::Abs($m.seconds - ($file.CloseAt - 5000000) / 1e7) -lt 1e-12) 'the count a minute is the count over the whole window'
    Check ($r.Rows[3].Ms -eq 33.3001 -and $r.Rows[3].UnityMs -eq 33.2) 'the length keeps every tick, and Unity''s number stands apart'
    # The rule of the first list: Unity's number. It takes frames that are not over the limit, loses one that is, and has another longest frame.
    $old = @($r.Rows | Where-Object { $_.UnityMs -gt 33.3 } | ForEach-Object { [pscustomobject]@{ frame = [string]$_.Frame; ms = $_.UnityMs.ToString('0.0', [Globalization.CultureInfo]::InvariantCulture) } })
    $entry = [pscustomobject]@{ workload = 'foot'; label = 'A1'; run = 'made-up'; record = $r; numbers = $m }; $summary = [pscustomobject]@{ over33_per_min = $m.over33_per_min.ToString([Globalization.CultureInfo]::InvariantCulture); seconds = $m.seconds.ToString([Globalization.CultureInfo]::InvariantCulture); longest_ms = '120' }
    $c = Compare-KmcRecordPublished $entry $summary $old
    Check ($c.summary_over33 -eq 8 -and $c.listed_over33 -eq 9 -and $c.corrected_over33 -eq 8 -and $c.listed_but_not_over -eq 2 -and $c.over_but_not_listed -eq 1 -and $c.list_is_unity_clock) 'the fault of the first list is found again: 9 frames for 8, two wrong and one missing'
    Check ($c.listed_longest_ms -eq 110 -and $c.corrected_longest_ms -eq 120 -and $c.first_split_frame -eq 7001 -and $c.first_split_stopwatch_ms -eq 33.2999 -and $c.first_split_unity_ms -eq 33.4 -and -not $c.first_split_in_summary -and $c.first_split_in_old_list) 'with the first frame on which the clocks part'
    $right = @($r.Over(33.3) | ForEach-Object { [pscustomobject]@{ frame = [string]$_.Frame; ms = [KmcFrameRecord]::Line(@($_.Ms)) } }); $c = Compare-KmcRecordPublished $entry $summary $right
    Check ($c.listed_over33 -eq 8 -and $c.listed_but_not_over -eq 0 -and $c.over_but_not_listed -eq 0 -and $c.listed_longest_ms -eq $c.summary_longest_ms) 'the corrected list agrees with its summary'
    Refused 'a list that holds a frame twice' 'twice' { Compare-KmcRecordPublished $entry $summary ($right + $right[0]) }

    # ---- collections
    Check ($m.collection_frames -eq 1 -and $m.over50_with_collection -eq 1 -and $m.over100_with_collection -eq 0 -and $r.Rows[7].Collection -and $r.Rows[7].SinceFrames -eq -1) 'a collection belongs to the frame in which the counter rose'
    Check ($m.second_stops -eq 2 -and $r.Rows[9].SinceFrames -eq 2 -and $r.Rows[9].SinceMs -eq 100 -and $r.Rows[11].SinceFrames -eq 4) 'a stop over 100 ms up to four frames after it, and how long after'
    $end = Get-KmcFrameRecord (New-File (Join-Path $folder 'end.csv') @(@(300000, 30000, 1), @(300000, 30000, 0), @(300000, 30000, 0), @(300000, 30000, 0), @(300000, 30000, 0), @(1100000, 110000, 0), @(1300000, 130000, 1)) $id); $e = $end.Numbers()
    Check ($e.collection_frames -eq 2 -and $e.over100_with_collection -eq 1 -and $e.longest_frame -eq 7006 -and $end.Rows[6].HeapChange -lt 0) 'a collection in the last frame counts, by the closing row'
    Check ($e.second_stops -eq 0 -and $end.Rows[5].SinceFrames -eq 5) 'a stop five frames later is no second stop'
    Check ([Math]::Abs($e.seconds_between_median - 0.36) -lt 1e-9) 'the time between two collections runs from the end of one frame to the end of the other, on the stopwatch'
    Check ([Math]::Abs($r.Rows[0].MeasuredMs - (40 + 10000 + 4000 + 4000 + 500 + 50 * ($script:KmcFrameSpans.Count - 4)) / 10000) -lt 1e-9 -and [Math]::Abs($r.Rows[0].MeasuredMs + $r.Rows[0].UnmeasuredMs - 30) -lt 1e-9) 'a part inside another one is counted once, and the rest is told as not measured'
    Check ($r.Rows[0].KmcUs -eq 2100) 'the KMC update is the update without the host of the test'
    $line = Get-KmcRecordLine $entry $r.Rows[11]; Check ($line.ms -eq 120 -and $line.unity_ms -eq 110 -and $line.over100 -and $line.frames_since_collection -eq 4 -and $null -eq $line.rider_off_mm) 'one line of the list'
    $near = @(Get-KmcRecordAround $entry @{ 7009L = @('command:start') }); Check ((@($near | ForEach-Object { $_.offset }) -join ',') -ceq '-2,-1,0,1,2,3,4' -and @($near | Where-Object { $_.is_second_stop }).Count -eq 1 -and $near[4].trace -ceq 'command:start') 'the frames around a collection end with the window'
    Check ([KmcFrameRecord]::Line(@(1.5, $true, $null, 'a,b', 'say "x"', 33.3001, 7L)) -ceq '1.5,1,,"a,b","say ""x""",33.3001,7') 'numbers and text of a CSV'
    $one = Join-Path $folder 'one.csv'; Write-KmcRecordCsv @([ordered]@{ a = 1; b = 2 }) $one; Refused 'writing over an older file' 'exists' { Write-KmcRecordCsv @([ordered]@{ a = 1 }) $one }
    Refused 'a table whose lines differ' 'different fields' { Write-KmcRecordCsv @([ordered]@{ a = 1 }, [ordered]@{ b = 1 }) (Join-Path $folder 'two.csv') }

    # ---- a series of six
    $judged = @(foreach ($i in 0..5) { $side = @('A','B')[$i % 2]; $run = "run-$i"; [void](New-Item -ItemType Directory -Path (Join-Path $folder $run)); $path = Join-Path $folder "$run/cavalier-frames.csv"
        $f = New-File $path ($frames + ,@((300000 + $i), 30000, 0)) @{ run = $run; token = "t$i"; commit = "c$side"; dll = "d$side"; mvid = "m$side"; plan = 'p'; workload = 'walk' }
        [pscustomobject]@{ label = $side + ([Math]::Floor($i / 2) + 1); run = $run; commit = "c$side"; dll = "d$side"; mvid = "m$side"; frameFile = (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant(); units = 7; buffs = @('rider:0'); numbers = (Measure-KmcFrames $f) } })
    function Series([string]$What, [string]$Text, [scriptblock]$Change, [string]$Workload = 'foot') { $six = @($judged | ForEach-Object { $o = $_ | Select-Object *; $o.numbers = $_.numbers | Select-Object *; $o }); $six = @(& $Change $six); $judge = [pscustomobject]@{ runs = $six }
        if ($Text) { Refused "a series with $What" $Text { Read-KmcRecordSeries $Workload $judge $folder } } else { $got = @(Read-KmcRecordSeries $Workload $judge $folder); Check ($got.Count -eq 6 -and $got[5].label -ceq 'B3' -and $got[5].numbers.over33 -eq 8) $What } }
    Series 'a whole series is taken, and its numbers are those of the reader' '' { param($s) $s }
    Series 'five runs' 'holds the runs A1,B1,A2,B2,A3, not' { param($s) $s[0..4] }
    Series 'two runs changed over' 'holds the runs' { param($s) $s[1], $s[0], $s[2], $s[3], $s[4], $s[5] }
    Series 'one run twice' 'twice' { param($s) $s[2].run = $s[0].run; $s[2].frameFile = $s[0].frameFile; $s }
    Series 'another frame file than the judged one' 'not the one that was judged' { param($s) $s[3].frameFile = 'f' * 64; $s }
    foreach ($key in 'commit','dll','mvid') { Series "another $key than its file" "belongs to another $key" ([scriptblock]::Create("param(`$s) `$s[4].$key = 'x'; `$s")) }
    Series 'a run told under the name of another' 'belongs to another run' { param($s) Copy-Item -LiteralPath (Join-Path $folder 'run-5') -Destination (Join-Path $folder 'run-9') -Recurse; $s[5].run = 'run-9'; $s }
    Series 'a run that is missing' 'has no frame file' { param($s) $s[5].run = 'run-7'; $s }
    Series 'another count than the reader''s' 'the reader has' { param($s) $s[0].numbers.'gt33.3_per_min' += 1; $s }
    Series 'another longest frame than the reader''s' 'the reader has' { param($s) $s[0].numbers.max_ms = 110; $s }
    Series 'runs of another workload' 'not of mounted' { param($s) $s } 'mounted'
    Series 'no such name' 'There is no series' { param($s) $s } 'swim'

    # ---- the published records: every count, rate and longest frame of the summary against the list beside it
    function Contradictions([string]$At, [string]$Count) {
        $culture = [Globalization.CultureInfo]::InvariantCulture; $lists = @{}; foreach ($line in Import-Csv -LiteralPath (Join-Path $At 'long-frames.csv')) { $key = $line.workload + $line.label; if (-not $lists.ContainsKey($key)) { $lists[$key] = New-Object Collections.ArrayList }; [void]$lists[$key].Add($line) }
        $counts = 0; $longest = 0; $other = 0; $all = 0; $listed = 0
        foreach ($run in Import-Csv -LiteralPath (Join-Path $At 'runs.csv')) { if ($run.workload -ceq 'idle') { continue }; $all++; $mine = $lists[$run.workload + $run.label]; $listed += $mine.Count; $seconds = [double]::Parse($run.seconds, $culture); $ms = @($mine | ForEach-Object { [double]::Parse($_.ms, $culture) })
            if ([int][Math]::Round([double]::Parse($run.over33_per_min, $culture) * $seconds / 60) -ne $mine.Count) { $counts++ }; if ([Math]::Abs([double]::Parse($run.longest_ms, $culture) - ($ms | Measure-Object -Maximum).Maximum) -gt 0.05) { $longest++ }
            foreach ($limit in 50, 100) { if ([int][Math]::Round([double]::Parse($run."over${limit}_per_min", $culture) * $seconds / 60) -ne @($ms | Where-Object { $_ -gt $limit }).Count) { $other++ } }
            if ($Count) { if ($run.$Count -ne $mine.Count -or @($ms | Where-Object { $_ -le 33.3 }).Count -or $run.collection_frames -ne @($mine | Where-Object { $_.collection -eq '1' }).Count -or $run.second_stops -ne @($mine | Where-Object { $_.over100 -eq '1' -and $_.collection -eq '0' }).Count) { $other++ }
                for ($i = 0; $i -lt $mine.Count; $i++) { if ([Math]::Abs(([long]$mine[$i].end_ticks - [long]$mine[$i].start_ticks) / 10000.0 - $ms[$i]) -gt 1e-9) { $other++ } } } }
        return "$all runs, $listed frames, $counts counts, $longest longest, $other other" }
    $published = Join-Path $PSScriptRoot '../docs/evidence/performance-172'
    $first = Contradictions $published ''; Check ($first -clike '18 runs, 2143 frames, 15 counts, 16 longest, *') "the first record stands as it was published, with its faults: $first"
    $second = Contradictions (Join-Path $published 'corrected') 'over33'; Check ($second -ceq '18 runs, 2167 frames, 0 counts, 0 longest, 0 other') "the corrected record does not contradict itself: $second"
    $lines = @(Import-Csv -LiteralPath (Join-Path $published 'corrected/sources.csv')); Check (@($lines | Where-Object { $_.kmtest_verdict -ceq 'unknown' -and $_.recovered_from_laptop -ceq 'pass' -and $_.workload -ceq 'foot' }).Count -eq 6 -and @($lines | Where-Object { $_.kmtest_verdict -ceq 'pass' -and $_.recovered_from_laptop -ceq '' }).Count -eq 12 -and $lines.Count -eq 20) 'six verdicts stay unknown and recovered, twelve are direct passes, two are the idle controls'
}
finally { Remove-Item -LiteralPath $folder -Recurse -Force }
Write-Output "$script:pass passed, $script:fail failed"
if ($script:fail) { exit 1 }
