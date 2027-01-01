# The record of a comparison of recorded windows (scripts/runtime/FrameRecord.ps1, Write-FrameRecord.ps1). Offline and without a build: made-up frame files whose two clocks differ on
# purpose, series that must be refused, and the two published records, of which the first one is known to contradict itself. Reads no private evidence and says nothing about speed.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/FrameRecord.ps1'); . (Join-Path $PSScriptRoot 'runtime/FrameRecordTables.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Value, [string]$Label) { if ($Value) { $script:pass++; Write-Output "PASS $Label" } else { $script:fail++; Write-Output "FAIL $Label" } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
function Refused([string]$What, [string]$Text, [scriptblock]$Body) { $said = Reason $Body; Check ([string]$said -clike "*$Text*") "$What is refused$(if ([string]$said -cnotlike "*$Text*") { " (said: $said)" })" }
$folder = Join-Path ([IO.Path]::GetTempPath()) ('kmc-frame-record-' + [guid]::NewGuid().ToString('N')); [void](New-Item -ItemType Directory -Path $folder)
try {
    # Frames as (ticks of the stopwatch, microseconds of Unity, a collection in it), ten million ticks a second.
    function New-File([string]$Path, [object[]]$Frames, [hashtable]$Id, [int]$State = 0) {
        $at = 5000000L; $gc = 3; $heap = 400000000L; $n = $Frames.Count; $outside = 'riderSync','riderPose','hookMove','hookAnimation','hookPointer','hookEngagement'; $within = 8050 + 10000 + 50 * ($script:KmcFrameSpans.Count - $outside.Count - 4)
        $spans = (@(foreach ($s in $script:KmcFrameSpans) { switch -CaseSensitive ($s) { 'update' { "1,$within,10000" } 'host' { '1,8050,4000' } 'custody' { '1,4000,4000' } 'riderPose' { '1,500,500' } default { '1,50,50' } } }) -join ',')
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
    function Part([string]$Name, [long]$Ticks, [long]$Alone = -1, [string]$Second = '') { $lines = [IO.File]::ReadAllLines((Join-Path $folder 'limits.csv')); $at = [Array]::IndexOf(($script:KmcFrameColumns -split ','), $Name + '_in'); $c = $lines[2 + 7] -split ','; $c[$at] = [string]$Ticks; $c[$at + 1] = [string]$(if ($Alone -ge 0) { $Alone } else { $Ticks }); if ($Second) { $at = [Array]::IndexOf(($script:KmcFrameColumns -split ','), $Second + '_in'); $c[$at] = [string]$Ticks; $c[$at + 1] = [string]$Ticks }; $lines[2 + 7] = $c -join ','; $to = Join-Path $folder 'part.csv'; [IO.File]::WriteAllText($to, (($lines -join "`n") + "`n")); return Get-KmcFrameRecord ([KmcFrameFile]::Read($to, $script:KmcFrameColumns, $script:KmcFrameBound)) }
    Refused 'a frame shorter than its parts together' 'but its parts take' { Part 'hookAnimation' 999000 }
    Check ((Part 'hookAnimation' 970000).LongParts((Part 'hookAnimation' 970000).Rows[7]) -ceq '') 'a part of 97 ms is no long part'
    Refused 'a part that is longer with what it calls than all parts together' 'longer than all measured parts together' { Part 'update' 200000 100 }
    $whole = @($frames | ForEach-Object { ,@($_[0], $_[1], $_[2]) }); $whole[7] = @(2300000, 230000, 1); $null = New-File (Join-Path $folder 'limits.csv') $whole $id; $held = Part 'hookMove' 2000000
    $both = Part 'hookMove' 1050000 -1 'hookPointer'; Check ($both.LongParts($both.Rows[7]) -ceq 'hookMove+hookPointer') 'two parts of 105 ms in one frame are both named'
    Check ($held.LongParts($held.Rows[7]) -ceq 'hookMove' -and $held.LongParts($held.Rows[6]) -ceq '' -and $held.PartUs($held.Rows[7], 'hookAnimation') -eq 5) 'the part that held more than 100 ms by itself is named, and nothing is laid to a part that did not'
    $null = New-File (Join-Path $folder 'limits.csv') $frames $id
    Check ($r.Rows[0].KmcUs -eq 1000 + 5 * ($script:KmcFrameSpans.Count - 10)) 'the KMC update is the update without the host of the test'
    $line = Get-KmcRecordLine $entry $r.Rows[11]; Check ($line.ms -eq 120 -and $line.unity_ms -eq 110 -and $line.over100 -and $line.frames_since_collection -eq 4 -and $null -eq $line.rider_off_mm) 'one line of the list'
    $near = @(Get-KmcRecordAround $entry @{ 7009L = @('command:start') }); Check ((@($near | ForEach-Object { $_.offset }) -join ',') -ceq '-2,-1,0,1,2,3,4' -and (@($near | Where-Object { $_.is_second_stop } | ForEach-Object { $_.offset }) -join ',') -ceq '2,4' -and $near[4].trace -ceq 'command:start') 'the frames around a collection end with the window, and both stops after one collection are told'
    Check ([KmcFrameRecord]::Line(@(1.5, $true, $null, 'a,b', 'say "x"', 33.3001, 7L)) -ceq '1.5,1,,"a,b","say ""x""",33.3001,7') 'numbers and text of a CSV'
    $one = Join-Path $folder 'one.csv'; Write-KmcRecordCsv @([ordered]@{ a = 1; b = 2 }) $one; Refused 'writing over an older file' 'exists' { Write-KmcRecordCsv @([ordered]@{ a = 1 }) $one }
    Refused 'a table whose lines differ' 'different fields' { Write-KmcRecordCsv @([ordered]@{ a = 1 }, [ordered]@{ b = 1 }) (Join-Path $folder 'two.csv') }

    $close = Get-KmcFrameRecord (New-File (Join-Path $folder 'close.csv') (@(,@(300000, 30000, 0)) + @(1..3 | ForEach-Object { ,@(400000, 40000, 0) }) + ,@(30000000, 3000000, 0) + @(1..2 | ForEach-Object { ,@(400000, 40000, 0) }) + ,@(30000000, 3000000, 0) + @(1..4 | ForEach-Object { ,@(400000, 40000, 0) })) $id); $mid = $close.Within(33.3, 50, $false)
    Check ($mid.Length -eq 9 -and $close.Densest($mid, 2) -eq 4 -and $close.Grouped($mid, 2) -eq 7) 'frames close together: the most in one stretch, and all that stand in a group of three'
    $chain = Get-KmcFrameRecord (New-File (Join-Path $folder 'chain.csv') (@(1..4 | ForEach-Object { ,@(400000, 40000, 0); ,@(8600000, 860000, 0) })) $id); $mid = $chain.Within(33.3, 50, $false); Check ($mid.Length -eq 4 -and $chain.Grouped($mid, 2) -eq 4 -and $chain.Densest($mid, 2) -eq 3) 'every frame of overlapping groups counts, wherever the count begins'
    # The heap reading after a collection: small rises, a large one, and a window that ends first.
    $quiet = New-File (Join-Path $folder 'quiet.csv') (@(1..8 | ForEach-Object { ,@(300000, 30000, [int]($_ -in 2, 7)) })) $id; $lines = [IO.File]::ReadAllLines((Join-Path $folder 'quiet.csv')); $heaps = 400000000, 400100000, 300000000, 300000000, 300010000, 300100000, 300200000, 290000000, 290000000; foreach ($i in 0..7) { $c = $lines[2 + $i] -split ','; $c[5] = [string]$heaps[$i]; $lines[2 + $i] = $c -join ',' }; $c = $lines[-1] -split ','; $c[4] = [string]$heaps[8]; $lines[-1] = $c -join ','; [IO.File]::WriteAllText((Join-Path $folder 'quiet.csv'), (($lines -join "`n") + "`n"))
    $q = (Get-KmcFrameRecord ([KmcFrameFile]::Read((Join-Path $folder 'quiet.csv'), $script:KmcFrameColumns, $script:KmcFrameBound))).Numbers(); Check ($q.quiet_heap_frames_least -eq 2 -and $q.quiet_heap_frames_most -eq 2 -and $q.quiet_heap_end_not_seen -eq 1) 'the quiet heap after a collection is told only where its end was seen'
    # Two collections in one frame are two collections in one frame.
    $double = New-File (Join-Path $folder 'double.csv') $frames $id; $lines = [IO.File]::ReadAllLines((Join-Path $folder 'double.csv')); foreach ($i in 8..11) { $c = $lines[2 + $i] -split ','; $c[4] = '5'; $lines[2 + $i] = $c -join ',' }; $c = $lines[-1] -split ','; $c[3] = '5'; $lines[-1] = $c -join ','; [IO.File]::WriteAllText((Join-Path $folder 'double.csv'), (($lines -join "`n") + "`n"))
    $double = [KmcFrameFile]::Read((Join-Path $folder 'double.csv'), $script:KmcFrameColumns, $script:KmcFrameBound); $d = (Get-KmcFrameRecord $double).Numbers(); Check ($d.collections -eq 2 -and $d.collection_frames -eq 1 -and (Measure-KmcFrames $double).collections -eq 2) 'two collections in one frame are counted as two, in one frame'
    # A counter that never moves while the heap shrinks: nothing is called free of a collection.
    $lines = [IO.File]::ReadAllLines((Join-Path $folder 'limits.csv')); foreach ($i in 0..11) { $c = $lines[2 + $i] -split ','; $c[4] = '3'; $lines[2 + $i] = $c -join ',' }; $c = $lines[-1] -split ','; $c[3] = '3'; $lines[-1] = $c -join ','; [IO.File]::WriteAllText((Join-Path $folder 'blind.csv'), (($lines -join "`n") + "`n"))
    $blind = Get-KmcFrameRecord ([KmcFrameFile]::Read((Join-Path $folder 'blind.csv'), $script:KmcFrameColumns, $script:KmcFrameBound)); $b = $blind.Numbers(); Check (-not $blind.Known -and $null -eq $b.collections -and $null -eq $b.collection_frames -and $null -eq $b.second_stops -and $blind.Within(0, 1000, $false).Length -eq 0) 'where collections are unknown, no frame is called free of one'

    # ---- a series of six
    $planText = 'a made-up plan'; $planHash = Get-KmcPlanHash $planText
    $judged = @(foreach ($i in 0..5) { $side = @('A','B')[$i % 2]; $run = "cav08-plan-frames-foot-0$i"; [void](New-Item -ItemType Directory -Path (Join-Path $folder $run)); $path = Join-Path $folder "$run/cavalier-frames.csv"
        $f = New-File $path ($frames + ,@((300000 + $i), 30000, 0)) @{ run = $run; token = "t$i"; commit = "c$side"; dll = "d$side"; mvid = "m$side"; plan = $planHash; workload = 'walk' }
        [pscustomobject]@{ label = $side + ([Math]::Floor($i / 2) + 1); run = $run; commit = "c$side"; dll = "d$side"; mvid = "m$side"; frameFile = (Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant(); units = 7; buffs = @('rider:0'); numbers = (Measure-KmcFrames $f) } })
    function Series([string]$What, [string]$Text, [scriptblock]$Change, [string]$Workload = 'foot') { $six = @($judged | ForEach-Object { $o = $_ | Select-Object *; $o.numbers = $_.numbers | Select-Object *; $o }); $six = @(& $Change $six); $judge = [pscustomobject]@{ runs = $six }
        if ($Text) { Refused "a series with $What" $Text { Read-KmcRecordSeries $Workload $judge $folder } } else { $got = @(Read-KmcRecordSeries $Workload $judge $folder); Check ($got.Count -eq 6 -and $got[5].label -ceq 'B3' -and $got[5].numbers.over33 -eq 8) $What } }
    Series 'a whole series is taken, and its numbers are those of the reader' '' { param($s) $s }
    Series 'five runs' 'holds the runs A1,B1,A2,B2,A3, not' { param($s) $s[0..4] }
    Series 'two runs changed over' 'holds the runs' { param($s) $s[1], $s[0], $s[2], $s[3], $s[4], $s[5] }
    Series 'one run twice' 'twice' { param($s) $s[2].run = $s[0].run; $s[2].frameFile = $s[0].frameFile; $s }
    Series 'another frame file than the judged one' 'not the one that was judged' { param($s) $s[3].frameFile = 'f' * 64; $s }
    foreach ($key in 'commit','dll','mvid') { Series "another $key than its file" "belongs to another $key" ([scriptblock]::Create("param(`$s) `$s[4].$key = 'x'; `$s")) }
    Series 'a run told under the name of another' 'belongs to another run' { param($s) Copy-Item -LiteralPath (Join-Path $folder 'cav08-plan-frames-foot-05') -Destination (Join-Path $folder 'cav08-plan-frames-foot-09') -Recurse; $s[5].run = 'cav08-plan-frames-foot-09'; $s }
    Series 'a run that is missing' 'has no frame file' { param($s) $s[5].run = 'cav08-plan-frames-foot-07'; $s }
    Series 'another count than the reader''s' 'the reader has' { param($s) $s[0].numbers.'gt33.3_per_min' += 1; $s }
    Series 'another longest frame than the reader''s' 'the reader has' { param($s) $s[0].numbers.max_ms = 110; $s }
    Series 'runs of another workload' 'not of mounted' { param($s) $s } 'mounted'
    Series 'no such name' 'There is no series' { param($s) $s } 'swim'
    function Spoiled([string]$What, [string]$Text, [hashtable]$Id, [int]$State = 0, [int]$RidingFrom = -1) { $names = $script:KmcFrameColumns; $most = $script:KmcFrameBound; $plan = $planHash; Series $What $Text { param($s) $to = Join-Path $folder 'cav08-plan-frames-foot-08'; if (Test-Path -LiteralPath $to) { Remove-Item -LiteralPath $to -Recurse }; [void](New-Item -ItemType Directory -Path $to); $mine = @{ run = 'cav08-plan-frames-foot-08'; token = 't8'; commit = 'cB'; dll = 'dB'; mvid = 'mB'; plan = $plan; workload = 'walk' }; foreach ($k in $Id.Keys) { $mine[$k] = $Id[$k] }
            $at = Join-Path $to 'cavalier-frames.csv'; $f = New-File $at ($frames + ,@(300008, 30000, 0)) $mine; if ($RidingFrom -ge 0) { $lines = [IO.File]::ReadAllLines($at); foreach ($i in $RidingFrom..11) { $c = $lines[2 + $i] -split ','; $c[6] = '32'; $lines[2 + $i] = $c -join ',' }; [IO.File]::WriteAllText($at, (($lines -join "`n") + "`n")); $f = [KmcFrameFile]::Read($at, $names, $most) }
            $s[5].run = 'cav08-plan-frames-foot-08'; $s[5].numbers = Measure-KmcFrames $f; $s[5].frameFile = (Get-FileHash -LiteralPath $at).Hash.ToLowerInvariant(); $s }.GetNewClosure() }
    Spoiled 'another plan on one side' 'another plan than the first run' @{ plan = 'q' }
    Spoiled 'the transaction of another run' 'the transaction of another run' @{ token = 't3' }
    Spoiled 'a walk that was mounted for part of it' 'mounted for part of it' @{} 0 6

    # ---- the whole record, its launch log, and the evidence of one run
    $four = @(Read-KmcRecordSeries 'foot' ([pscustomobject]@{ runs = $judged }) $folder)
    function Copied { return @($four | ForEach-Object { $_ | Select-Object * }) }
    Check ($null -eq (Reason { Assert-KmcRecordWhole (Copied) })) 'a record of two builds is taken'
    Refused 'an idle pair of other builds' 'another build than side A' { $r6 = Copied; $r6[4].dll = 'x'; Assert-KmcRecordWhole $r6 }
    Refused 'one transaction in two series' 'twice' { $r6 = Copied; $r6[4].token = $r6[0].token; Assert-KmcRecordWhole $r6 }
    function Idle { $r6 = Copied; $r6[4].workload = 'idle'; $r6[5].workload = 'idle'; return $r6 }; Check ($null -eq (Reason { Assert-KmcRecordIdle (Idle) 'cav08-plan-frames-foot-04','cav08-plan-frames-foot-05' })) 'the idle controls of the record are taken'
    Refused 'another launch of the same build as an idle control' 'The idle controls are' { $r6 = Idle; $r6[5].run = 'cav08-plan-frames-foot-06'; Assert-KmcRecordIdle $r6 'cav08-plan-frames-foot-04','cav08-plan-frames-foot-05' }
    function Logged { return @($four | ForEach-Object { [pscustomobject]@{ 'Scenario' = 'on foot'; 'Label' = $_.label; 'Unique approved run ID' = $_.run; 'Instrumented SHA' = $_.commit; 'DLL SHA256' = $_.dll; 'MVID' = $_.mvid; 'Plan hash' = $_.plan } }) }
    Check ($null -eq (Reason { Assert-KmcRecordLaunches $four (Logged) })) 'a launch log of exactly these runs is taken'
    Refused 'a log with an unrelated launch in place of one' 'does not name exactly' { $l = Logged; $l[2].'Unique approved run ID' = 'other'; Assert-KmcRecordLaunches $four $l }
    Refused 'a log that names one run twice' 'does not name exactly' { $l = Logged; $l[2].'Unique approved run ID' = $l[1].'Unique approved run ID'; Assert-KmcRecordLaunches $four $l }
    Refused 'a log with another build' 'another dll' { $l = Logged; $l[2].'DLL SHA256' = 'x'; Assert-KmcRecordLaunches $four $l }
    Refused 'a log with two launches of one side changed over' 'The launch log has' { $l = Logged; $l[0].'Unique approved run ID', $l[2].'Unique approved run ID' = $l[2].'Unique approved run ID', $l[0].'Unique approved run ID'; Assert-KmcRecordLaunches $four $l }
    Refused 'a log with a run under another series' 'The launch log has' { $l = Logged; $l[3].Scenario = 'mounted'; Assert-KmcRecordLaunches $four $l }
    function Save([string]$Name, $Value) { [IO.File]::WriteAllText((Join-Path $folder "$Name"), (ConvertTo-Json -Depth 12 -InputObject $Value)) }
    function HashOf([string]$Name) { return (Get-FileHash -LiteralPath (Join-Path $folder $Name) -Algorithm SHA256).Hash.ToLowerInvariant() }
    function New-Evidence($E) {
        $same = @{ runId = $E.run; scenario = 'cavalier-plan'; branch = 'b'; commit = $E.commit; productVersion = '1'; dllSha256 = $E.dll; dllMvid = $E.mvid; transactionToken = $E.token }
        Save "$($E.run)/runtime-request.json" ($same + @{ cavalierPlan = @{ name = 'frames-foot'; sha256 = $E.plan; text = $planText } }); Save "$($E.run)/runtime-artifacts.json" @{ runId = $E.run; artifacts = @(@{ relativePath = 'cavalier-frames.csv'; sha256 = $E.frameFile }) }
        Save "$($E.run)/runtime-game-result.json" ($same + @{ status = 'PASS'; cavalierIsolatedCold = @{ combatFixture = @{ plan = @{ identity = @{ name = 'frames-foot'; sha256 = $E.plan }; steps = @(@{ id = 'window'; result = @{ file = @{ sha256 = $E.frameFile }; conditions = @{ units = 7; buffs = @('rider:0') } } }); events = @(@{ f = 7001; k = 'command'; step = 'window' }) } } } }); Seal $E $same }
    function Seal($E, $Same = $null) { if ($null -eq $Same) { $Same = @{}; $q = ConvertFrom-Json ([IO.File]::ReadAllText((Join-Path $folder "$($E.run)/runtime-request.json"))); foreach ($k in 'runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken') { $Same[$k] = $q.$k } }
        Save "$($E.run)/runtime-result.json" ($Same + @{ status = 'PASS'; errors = @(); modsRestored = $true; saveProtectionPassed = $true; gameResultSha256 = (HashOf "$($E.run)/runtime-game-result.json"); startedAtUtc = '2026-12-31T03:17:13Z'; completedAtUtc = '2026-12-31T03:21:43Z' })
        Save "$($E.run)/cavalier-frames-finished.json" ([ordered]@{ schemaVersion = 1; runId = $E.run; transactionToken = $E.token; resultSha256 = (HashOf "$($E.run)/runtime-result.json"); gameResultSha256 = (HashOf "$($E.run)/runtime-game-result.json"); artifactsSha256 = (HashOf "$($E.run)/runtime-artifacts.json"); completedAtUtc = 'x' }) }
    foreach ($e in $four[0], $four[2]) { New-Evidence $e }; $mine = $four[0]; $at = Join-Path $folder $mine.run; $other = Join-Path $folder $four[2].run
    $read = Read-KmcRecordEvidence $mine $at; Check ($read.events.Count -eq 1 -and $read.hash.game_result -ceq (HashOf "$($mine.run)/runtime-game-result.json") -and $read.verdict.status -ceq 'PASS') 'the evidence of a run that belongs together is taken'
    function Evidence([string]$What, [string]$Text, [scriptblock]$Change) { New-Evidence $mine; & $Change; Refused "evidence with $What" $Text { Read-KmcRecordEvidence $mine $at } }
    Evidence 'the game result of another run' 'belongs to another' { Copy-Item -LiteralPath (Join-Path $other 'runtime-game-result.json') -Destination $at -Force }
    Evidence 'a game result changed after the verdict' 'another game result' { $p = Join-Path $at 'runtime-game-result.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p) + ' ') }
    Evidence 'the verdict of another run' 'belongs to another' { Copy-Item -LiteralPath (Join-Path $other 'runtime-result.json') -Destination $at -Force }
    Evidence 'the receipt of another run' 'belongs to another' { Copy-Item -LiteralPath (Join-Path $other 'cavalier-frames-finished.json') -Destination $at -Force }
    Evidence 'the list of artifacts of another run' 'belongs to another' { Copy-Item -LiteralPath (Join-Path $other 'runtime-artifacts.json') -Destination $at -Force }
    Evidence 'the request of another run' 'belongs to another' { Copy-Item -LiteralPath (Join-Path $other 'runtime-request.json') -Destination $at -Force }
    Evidence 'no receipt' 'has no cavalier-frames-finished.json' { Remove-Item -LiteralPath (Join-Path $at 'cavalier-frames-finished.json') }
    Evidence 'a game result that names other frames' 'does not name these frames' { $p = Join-Path $at 'runtime-game-result.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace($mine.frameFile, ('e' * 64))); Seal $mine }
    Evidence 'another number of units than was judged' 'other units or buffs' { $p = Join-Path $at 'runtime-game-result.json'; $t = [IO.File]::ReadAllText($p); $to = [regex]::Replace($t, '"units":\s*7', '"units":8'); if ($to -ceq $t) { throw 'nothing changed' }; [IO.File]::WriteAllText($p, $to); Seal $mine }
    Evidence 'other buffs than were judged' 'other units or buffs' { $p = Join-Path $at 'runtime-game-result.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace('rider:0', 'rider:1')); Seal $mine }
    Evidence 'a plan whose text is not the plan of its hash' 'belongs to another plan' { $p = Join-Path $at 'runtime-request.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace($planText, 'another plan')) }
    Evidence 'another plan name in the request' 'played another plan' { $p = Join-Path $at 'runtime-request.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace('"frames-foot"', '"frames-idle"')) }
    Evidence 'another plan played than asked for' 'played another plan' { $p = Join-Path $at 'runtime-game-result.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace('"frames-foot"', '"frames-idle"')); Seal $mine }
    Evidence 'a list that names other frames' 'does not name these frames' { $p = Join-Path $at 'runtime-artifacts.json'; [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace($mine.frameFile, ('e' * 64))); Seal $mine }

    # ---- the published records: every count, rate and longest frame of the summary against the list beside it
    function Contradictions([string]$At) {
        $culture = [Globalization.CultureInfo]::InvariantCulture; $lists = @{}; foreach ($line in Import-Csv -LiteralPath (Join-Path $At 'long-frames.csv')) { $key = $line.workload + $line.label; if (-not $lists.ContainsKey($key)) { $lists[$key] = New-Object Collections.ArrayList }; [void]$lists[$key].Add($line) }
        $counts = 0; $longest = 0; $other = 0; $all = 0; $listed = 0
        foreach ($run in Import-Csv -LiteralPath (Join-Path $At 'runs.csv')) { $all++; $mine = $lists[$run.workload + $run.label]; $listed += $mine.Count; $seconds = [double]::Parse($run.seconds, $culture); $ms = @($mine | ForEach-Object { [double]::Parse($_.ms, $culture) })
            if ([int][Math]::Round([double]::Parse($run.over33_per_min, $culture) * $seconds / 60) -ne $mine.Count) { $counts++ }; if ([Math]::Abs([double]::Parse($run.longest_ms, $culture) - ($ms | Measure-Object -Maximum).Maximum) -gt 0.05) { $longest++ }
            foreach ($limit in 50, 100) { if ([int][Math]::Round([double]::Parse($run."over${limit}_per_min", $culture) * $seconds / 60) -ne @($ms | Where-Object { $_ -gt $limit }).Count) { $other++ } } }
        return "$all runs, $listed frames, $counts counts, $longest longest, $other other" }
    # Every table of the corrected record against the others: each fact is taken from the list of frames and looked for wherever it is told. Gives every place that says otherwise.
    function Disagreements([string]$At) {
        $culture = [Globalization.CultureInfo]::InvariantCulture; function Num([string]$Text) { return [double]::Parse($Text, $culture) }
        $runs = @(Import-Csv -LiteralPath (Join-Path $At 'runs.csv')); $long = @(Import-Csv -LiteralPath (Join-Path $At 'long-frames.csv')); $near = @(Import-Csv -LiteralPath (Join-Path $At 'around-collections.csv')); $old = @(Import-Csv -LiteralPath (Join-Path $At 'reconciliation.csv')); $src = @(Import-Csv -LiteralPath (Join-Path $At 'sources.csv')); $cases = @(Import-Csv -LiteralPath (Join-Path $At 'cases.csv')); $page = [IO.File]::ReadAllLines((Join-Path $At 'TABLES.md'))
        $want = @(foreach ($w in 'foot','mounted','fight') { foreach ($l in 'A1','B1','A2','B2','A3','B3') { "$w $l" } }) + 'idle A1','idle B1'; if ((@($runs | ForEach-Object { $_.workload + ' ' + $_.label }) -join ',') -cne ($want -join ',')) { 'the runs'; return }
        if ((@($src | ForEach-Object { $_.workload + ' ' + $_.label }) -join ',') -cne ($want -join ',')) { 'the sources' }; if ((@($old | ForEach-Object { $_.workload + ' ' + $_.label }) -join ',') -cne (@($want[0..17]) -join ',')) { 'the reconciliation' }
        $byRun = @{}; foreach ($line in $long) { if (-not $byRun.ContainsKey($line.run)) { $byRun[$line.run] = New-Object Collections.ArrayList }; [void]$byRun[$line.run].Add($line) }; $nearOf = @{}; foreach ($line in $near) { if (-not $nearOf.ContainsKey($line.run)) { $nearOf[$line.run] = New-Object Collections.ArrayList }; [void]$nearOf[$line.run].Add($line) }
        $fields = @($long[0].PSObject.Properties.Name)
        for ($k = 0; $k -lt $runs.Count; $k++) { $run = $runs[$k]; $name = $want[$k]; $mine = @($byRun[$run.run]); $around = @($nearOf[$run.run]); $s = Num $run.seconds; $top = 0.0; $n50 = 0; $n100 = 0; $g33 = 0; $g50 = 0; $g100 = 0; $gc = 0; $stop = 0; $where = ''
            foreach ($f in $mine) { $ms = Num $f.ms; if ([Math]::Abs(([long]$f.end_ticks - [long]$f.start_ticks) / 10000.0 - $ms) -gt 1e-9 -or $ms -le 33.3) { "$name frame $($f.frame) length" }; if (($f.over50 -eq '1') -ne ($ms -gt 50) -or ($f.over100 -eq '1') -ne ($ms -gt 100)) { "$name frame $($f.frame) limits" }
                if ($ms -gt $top) { $top = $ms; $where = $f.frame }; $has = $f.collection -eq '1'; if ($has) { $g33++ }; if ($ms -gt 50) { $n50++; if ($has) { $g50++ } }; if ($ms -gt 100) { $n100++; if ($has) { $g100++ } elseif ($f.frames_since_collection -and [int]$f.frames_since_collection -le 4) { $stop++ } }
                if ([Math]::Abs((Num $f.measured_ms) + (Num $f.unmeasured_ms) - $ms) -gt 2e-6 -or (Num $f.unmeasured_ms) -lt 0) { "$name frame $($f.frame) parts" } }
            foreach ($pair in @('over33', $mine.Count), @('over50', $n50), @('over100', $n100), @('from33to50', ($mine.Count - $n50)), @('over33_with_collection', $g33), @('over50_with_collection', $g50), @('over100_with_collection', $g100), @('second_stops', $stop), @('longest_frame', $where)) { if ($run.($pair[0]) -cne [string]$pair[1]) { "$name $($pair[0])" } }
            if ((Num $run.longest_ms) -ne $top) { "$name longest_ms" }; foreach ($pair in @('over33', $mine.Count), @('over50', $n50), @('over100', $n100)) { if ([Math]::Abs((Num $run.($pair[0] + '_per_min')) - $pair[1] * 60 / $s) -gt 1e-5) { "$name $($pair[0]) a minute" } }
            # Around the collections: each of them once, the same lines as in the list, and the second stops at their distance.
            $at0 = @($around | Where-Object { $_.offset -eq '0' }); if ($at0.Count -ne [int]$run.collection_frames -or @($at0 | Where-Object { $_.collection -ne '1' -or $_.frame -cne $_.collection_frame }).Count) { "$name collections" }; $listed = @{}; foreach ($f in $mine) { $listed[$f.frame] = $f }
            foreach ($f in $around) { if ([long]$f.frame -ne [long]$f.collection_frame + [long]$f.offset) { "$name offset of $($f.frame)" }; if ((Num $f.ms) -gt 33.3) { if (-not $listed.ContainsKey($f.frame)) { "$name $($f.frame) is not listed" } else { foreach ($field in $fields) { if ($f.$field -cne $listed[$f.frame].$field) { "$name $($f.frame) $field" } } } } }
            $told = @($around | Where-Object { $_.is_second_stop -eq '1' }); if ($told.Count -ne $stop -or @($told | Where-Object { $_.offset -cne $_.frames_since_collection -or $_.second_stop_followed -ne '1' -or $_.over100 -ne '1' -or $_.collection -ne '0' }).Count) { "$name second stops around" }
            if ($src[$k].run -cne $run.run -or $src[$k].frame_file_sha256 -cne $run.frame_file_sha256 -or $src[$k].commit -cne $run.commit) { "$name source" }
            if ($k -lt 18) { $c = $old[$k]; if ($c.run -cne $run.run -or $c.corrected_over33 -cne $run.over33 -or (Num $c.corrected_longest_ms) -ne $top -or [int]$c.listed_over33 - [int]$c.listed_but_not_over + [int]$c.over_but_not_listed -ne [int]$c.corrected_over33) { "$name reconciliation" } } }
        # The check of the test in the frames from 33.3 to 50 ms, worked out again from the list.
        $mid = @{}; foreach ($name in $byRun.Keys) { $mid[$name] = @($byRun[$name] | Where-Object { $_.over50 -ne '1' -and $_.collection -ne '1' }) }; $half = { param($v) $v = @($v | Sort-Object); ($v[[int][Math]::Floor(($v.Count - 1) / 2)] + $v[[int][Math]::Floor($v.Count / 2)]) / 2 }
        $own = @(Import-Csv -LiteralPath (Join-Path $At 'custody.csv')); if ((@($own | ForEach-Object { $_.workload + ' ' + $_.label }) -join ',') -cne ($want -join ',')) { 'the custody runs'; return }
        for ($k = 0; $k -lt $own.Count; $k++) { $c = $own[$k]; $rows = $mid[$runs[$k].run]; $start = @($rows | ForEach-Object { [long]$_.start_ticks }); $most = 0; $in = @{}
            for ($i = 0; $i -lt $start.Count; $i++) { $j = $i; while ($j -lt $start.Count -and $start[$j] - $start[$i] -le 20000000) { $j++ }; $most = [Math]::Max($most, $j - $i); if ($j - $i -ge 3) { foreach ($x in $i..($j - 1)) { $in[$x] = 1 } } }
            if ($c.run -cne $runs[$k].run -or [int]$c.frames -ne $rows.Count -or [int]$c.most_within_2s -ne $most -or [int]$c.in_groups_within_2s -ne $in.Count) { "$($want[$k]) groups of middle frames" }
            foreach ($pair in @('custody_ms','custody_us',1000), @('kmc_ms','kmc_us',1000), @('unmeasured_ms','unmeasured_ms',1)) { if ([Math]::Abs((Num $c.($pair[0])) - (& $half @($rows | ForEach-Object { Num $_.($pair[1]) })) / $pair[2]) -gt 2e-6) { "$($want[$k]) $($pair[0]) of the middle frames" } } }
        # The page and the cases are written again from the other files and must be the published ones, line by line.
        $told = Get-KmcRecordTables $At $published; $new = $told.page.TrimEnd("`n").Split("`n"); for ($i = 0; $i -lt [Math]::Max($new.Length, $page.Length); $i++) { if ($i -ge $new.Length -or $i -ge $page.Length -or $new[$i] -cne $page[$i]) { "the page, line $($i + 1)" } }
        $written = Join-Path $folder 'cases-again.csv'; if (Test-Path -LiteralPath $written) { Remove-Item -LiteralPath $written }; Write-KmcRecordCsv $told.cases $written; $again = @(Import-Csv -LiteralPath $written); if ($again.Count -ne $cases.Count) { 'the cases' } else { for ($i = 0; $i -lt $cases.Count; $i++) { if ((@($cases[$i].PSObject.Properties | ForEach-Object { $_.Name + '=' + $_.Value }) -join '|').Replace("`r", '') -cne (@($again[$i].PSObject.Properties | ForEach-Object { $_.Name + '=' + $_.Value }) -join '|').Replace("`r", '')) { "case $($cases[$i].id)" } } }
        # The run by run table of the text.
        $index = [IO.File]::ReadAllLines((Join-Path $At 'INDEX.md')); $series = ''; $read = 0; foreach ($line in $index) { if ($line -cnotmatch '^\| (On foot|Mounted|Fight)(, (frames over 33\.3 ms|longest in ms): first list, corrected)? \|(.+)\|$') { continue }; if ($Matches[3]) { $series = $Matches[3] }; $w = @{ 'On foot' = 'foot'; 'Mounted' = 'mounted'; 'Fight' = 'fight' }[$Matches[1]]; $read++
            $of = @($old | Where-Object { $_.workload -ceq $w }); $want6 = @(foreach ($c in $of) { if ($series -clike 'frames*') { "$($c.listed_over33), **$($c.corrected_over33)**" } else { (Num $c.listed_longest_ms).ToString('0.0', $culture) + ', **' + ([Math]::Round([decimal]::Parse($c.corrected_longest_ms, $culture), 1, [MidpointRounding]::AwayFromZero)).ToString('0.0', $culture) + '**' } }) -join ' | '; if ($Matches[4].Trim() -cne $want6) { "the text, $series, $($Matches[1])" } }
        if ($read -ne 6) { "the text has $read of 6 lines run by run" }
        # Every other number that the text takes from the list: worked out here, and looked for in the words around it.
        $text = [IO.File]::ReadAllText((Join-Path $At 'INDEX.md')); $real = @($runs | Where-Object { $_.workload -cne 'idle' }); function Total([object[]]$Of, [string]$Field) { return [int](@($Of | ForEach-Object { [int]$_.$Field }) | Measure-Object -Sum).Sum }; function Three([string]$Workload, [string]$Side, [object[]]$Of, [string]$Field) { return @($Of | Where-Object { $_.workload -ceq $Workload -and $_.label[0] -ceq $Side } | ForEach-Object { $_.$Field }) -join ', ' }
        $held = @($near | Where-Object { $_.offset -eq '0' -and $_.workload -cne 'idle' }); $own100 = @($held | Where-Object { $_.parts_over_100ms -ceq 'custody' }).Count; $none = @($held | Where-Object { $_.parts_over_100ms -ceq '' }).Count; $thousand = { param($n) ([int]$n).ToString('N0', $culture) }
        $groups = @{}; foreach ($c in $own) { $groups["$($c.workload) $($c.label)"] = $c }; $b1 = $groups['mounted B1']; $b2 = $groups['mounted B2']; $seconds = @($near | Where-Object { $_.is_second_stop -eq '1' -and $_.workload -cne 'idle' })
        foreach ($say in "| $(& $thousand (Total $old 'listed_over33')) | **$(& $thousand (Total $real 'over33'))** |", "$(& $thousand (Total $old 'listed_over33')) frames were listed, $(& $thousand (Total $real 'over33')) are over the limit; $(Total $old 'listed_but_not_over') of those listed are not over it, and $(Total $old 'over_but_not_listed') that are over it were missing",
            "**$(Three 'mounted' 'A' $runs 'from33to50')** |", "**$(Three 'mounted' 'B' $runs 'from33to50')** |", "In B2, $($b2.most_within_2s) of $($b2.frames) lie within", "it is $($b2.in_groups_within_2s) of $($b2.frames) in B2, $($b1.in_groups_within_2s) of $($b1.frames) in B1", "Of the $(Total $real 'over100') frames over 100 ms, $(Total $real 'collection_frames') hold a collection. The other $(Total $real 'second_stops') come after one: $(@($seconds | Where-Object { $_.offset -eq '2' }).Count) two frames later, $(@($seconds | Where-Object { $_.offset -eq '3' }).Count) three frames later",
            "In $own100 of the $($held.Count) frames with a collection, the test's custody check alone", "In $none no measured part did") { if (-not $text.Contains($say)) { "the text does not say: $say" } }
        # Percentiles by nearest rank, where they lie among the listed frames.
        foreach ($run in $runs) { $v = @($byRun[$run.run] | ForEach-Object { Num $_.ms } | Sort-Object -Descending); foreach ($p in @('p95_ms', 0.95), @('p99_ms', 0.99)) { $place = [int]$run.frames - [int][Math]::Ceiling($p[1] * [int]$run.frames); if ($place -lt $v.Count) { if ([Math]::Abs($v[$place] - (Num $run.($p[0]))) -gt 1e-6) { "$($run.workload) $($run.label) $($p[0])" } } elseif ((Num $run.($p[0])) -gt 33.3) { "$($run.workload) $($run.label) $($p[0])" } } }
        # Each verdict as the first launch log has it; nothing restored is missing.
        $logged = @{}; foreach ($line in Import-Csv -LiteralPath (Join-Path $published 'launch-log.csv')) { $logged[$line.'Unique approved run ID'] = [string]$line.Result }
        foreach ($line in $src) { $told = $(if ($line.recovered_from_laptop) { "(kmtest: $($line.kmtest_verdict); RECOVERED FROM THE LAPTOP: $($line.recovered_from_laptop))" } else { "(kmtest: $($line.kmtest_verdict))" }); if (($line.workload -cne 'idle' -and -not $logged[$line.run].Contains($told)) -or ($line.workload -ceq 'idle' -and $line.kmtest_verdict -ceq 'pass')) { "$($line.workload) $($line.label) verdict" }; if ($line.runner_verdict -cne 'PASS' -or $line.mods_restored -ne '1' -or $line.saves_protected -ne '1') { "$($line.workload) $($line.label) restoration" } } }
    $published = Join-Path $PSScriptRoot '../docs/evidence/performance-172'
    $first = Contradictions $published; Check ($first -ceq '18 runs, 2143 frames, 15 counts, 16 longest, 2 other') "the first record stands as it was published, with its faults: $first"
    $mine = Join-Path $published 'corrected'; $found = @(Disagreements $mine); $all = @(Import-Csv -LiteralPath (Join-Path $mine 'long-frames.csv') | Where-Object { $_.workload -cne 'idle' }).Count
    Check ($found.Count -eq 0 -and $all -eq 2167) "the corrected record says the same everywhere, $all frames in the 18 runs$(if ($found.Count) { ': not ' + (@($found | Select-Object -First 6) -join '; ') })"
    # And the check finds a record that does not: one cell or line changed in a copy each time.
    $copy = Join-Path $folder 'corrected'
    function Changed([string]$What, [string]$Expected, [string]$File, [scriptblock]$Change) { if (Test-Path -LiteralPath $copy) { Remove-Item -LiteralPath $copy -Recurse }; Copy-Item -LiteralPath $mine -Destination $copy -Recurse; $path = Join-Path $copy $File
        if ($File -clike '*.csv') { $rows = @(Import-Csv -LiteralPath $path); $rows = @(& $Change $rows); Remove-Item -LiteralPath $path; Write-KmcRecordCsv $rows $path } else { [IO.File]::WriteAllText($path, (& $Change ([IO.File]::ReadAllText($path)))) }; $said = @(Disagreements $copy); Check (@($said | Where-Object { $_ -clike "*$Expected*" }).Count -gt 0) "a record with $What is found out$(if (-not $said.Count) { ' (nothing said)' })" }
    Changed 'no frames over 50 ms in one run' 'foot A1 over50' 'runs.csv' { param($r) $r[0].over50 = '0'; $r }
    Changed 'no frames over 100 ms in one run' 'foot A1 over100' 'runs.csv' { param($r) $r[0].over100 = '0'; $r }
    Changed 'a longest frame 0.04 ms off' 'longest_ms' 'runs.csv' { param($r) $r[0].longest_ms = '275.902'; $r }
    Changed 'another rate' 'a minute' 'runs.csv' { param($r) $r[0].over50_per_min = '7.2'; $r }
    Changed 'a second stop five frames after its collection' 'second_stops' 'long-frames.csv' { param($r) $x = @($r | Where-Object { $_.over100 -eq '1' -and $_.collection -eq '0' })[0]; $x.frames_since_collection = '5'; $r }
    Changed 'no idle controls' 'the runs' 'runs.csv' { param($r) $r | Where-Object { $_.workload -cne 'idle' } }
    Changed 'one frame left out of the list' 'over33' 'long-frames.csv' { param($r) $r | Select-Object -Skip 1 }
    Changed 'another frame near a collection' 'around' 'around-collections.csv' { param($r) @($r | Where-Object { $_.is_second_stop -eq '1' })[0].is_second_stop = '0'; $r }
    Changed 'another heap near a collection' 'heap_change_kb' 'around-collections.csv' { param($r) @($r | Where-Object { $_.offset -eq '0' })[0].heap_change_kb = '1'; $r }
    Changed 'another number in the reconciliation' 'reconciliation' 'reconciliation.csv' { param($r) $r[3].corrected_over33 = '1'; $r }
    foreach ($t in @('a median of a side', '| Frames over 33.3 ms | 267 | 21 | 17 | 15 | 33 | 15 | 33 |', '| 33 |', '| 99 |'), @('a time between collections', '| 20.3 |', '20.3', '99.9'), @('a length of a frame with a collection', '| 226.4 |', '226.4', '1.0')) { $was = $t[1]; $now = $was.Substring(0, $was.LastIndexOf($t[2])) + $t[3] + $was.Substring($was.LastIndexOf($t[2]) + $t[2].Length); Changed "$($t[0]) changed on the page" 'the page, line' 'TABLES.md' { param($x) $i = $x.IndexOf($was); if ($i -lt 0) { throw "The page has no $was." }; $x.Substring(0, $i) + $now + $x.Substring($i + $was.Length) }.GetNewClosure() }
    Changed 'another median in a case' 'case C04' 'cases.csv' { param($r) $r[2].a = $r[2].a.Replace('median frame ', 'median frame 9'); $r }
    Changed 'another median in the summary' 'the page, line' 'runs.csv' { param($r) $r[6].median_ms = '99'; $r }
    Changed 'another group of middle frames' 'groups of middle frames' 'custody.csv' { param($r) $r[7].in_groups_within_2s = '16'; $r }
    Changed 'another custody time' 'custody_ms of the middle frames' 'custody.csv' { param($r) $r[7].custody_ms = '5'; $r }
    Changed 'another number in the text' 'the text, longest in ms, Fight' 'INDEX.md' { param($t) $t.Replace('**399.0**', '**398.0**') }
    Changed 'another group in the text' 'does not say: it is 35 of 41' 'INDEX.md' { param($t) $t.Replace('35 of 41', '34 of 41') }
    Changed 'another count in the first table' 'does not say' 'INDEX.md' { param($t) $t.Replace('**32, 41, 18**', '**32, 14, 18**') }
    Changed 'the verdict of an idle control told for a ride' 'mounted A1 verdict' 'sources.csv' { param($r) $r[6].kmtest_verdict, $r[18].kmtest_verdict = $r[18].kmtest_verdict, $r[6].kmtest_verdict; $r }
    Changed 'mods that were not put back' 'foot B1 restoration' 'sources.csv' { param($r) $r[1].mods_restored = '0'; $r }
    Changed 'another percentile' 'p99_ms' 'runs.csv' { param($r) $r[0].p99_ms = '43'; $r }
    Changed 'another number in a case' 'case C04' 'cases.csv' { param($r) $r[2].a = $r[2].a.Replace('over 50: ', 'over 50: 1'); $r }
    Changed 'another number on the page' 'the page' 'TABLES.md' { param($t) $t.Replace('| Frames over 33.3 ms | 267 |', '| Frames over 33.3 ms | 266 |') }
    Changed 'another frame file in its sources' 'source' 'sources.csv' { param($r) $r[5].frame_file_sha256 = 'f' * 64; $r }
    $plain = Join-Path $folder 'words.csv'; [IO.File]::WriteAllText($plain, "a,b`n1,2`n"); $hash = Get-KmcPlanHash "a,b`n1,2`n"; Check ($null -eq (Reason { Assert-KmcRecordPublished $plain $hash })) 'a published file is known by its hash'; [IO.File]::WriteAllText($plain, "a,b`r`n1,2`r`n"); Check ($null -eq (Reason { Assert-KmcRecordPublished $plain $hash })) 'with either kind of line end'; [IO.File]::WriteAllText($plain, "a,b`n1,3`n"); Refused 'a first record with another word' 'not the file that was published' { Assert-KmcRecordPublished $plain $hash }
    $lines = @(Import-Csv -LiteralPath (Join-Path $published 'corrected/sources.csv')); Check (@($lines | Where-Object { $_.kmtest_verdict -ceq 'unknown' -and $_.recovered_from_laptop -ceq 'pass' -and $_.workload -ceq 'foot' }).Count -eq 6 -and @($lines | Where-Object { $_.kmtest_verdict -ceq 'pass' -and $_.recovered_from_laptop -ceq '' }).Count -eq 12 -and $lines.Count -eq 20) 'six verdicts stay unknown and recovered, twelve are direct passes, two are the idle controls'
}
finally { Remove-Item -LiteralPath $folder -Recurse -Force }
Write-Output "$script:pass passed, $script:fail failed"
if ($script:fail) { exit 1 }
