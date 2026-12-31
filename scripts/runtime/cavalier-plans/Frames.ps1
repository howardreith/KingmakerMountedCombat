# The reader of one recorded window of frames (plan step record, Diagnostics/RuntimeAutomationHost.CavalierPlanRecord.cs), shared by the plans frames-*. It judges whether the
# recording is whole, belongs to its run and holds the workload its plan names; it never judges whether a build is fast. Numbers are for comparing whole runs.
if (-not ('KmcFrameFile' -as [type])) { Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'KmcFrameFile.cs'))) }
$script:KmcFrameSpans = 'update','host','custody','trace','controls','shield','companions','feats','cavalier','stockCheck','stockScan','persistence','pairs','turn','observer','saddles','riderSync','riderPose','hookMove','hookAnimation','hookPointer','hookEngagement'
$script:KmcFrameColumns = 'row,frame,start,delta_us,gc,heap,state,moving,moved_mm,residual_mm,orders,own,' + (@($script:KmcFrameSpans | ForEach-Object { $_ + '_n,' + $_ + '_in,' + $_ + '_ex' }) -join ',')
$script:KmcFrameBound = 40000
$script:KmcFrameState = @{ paused = 1; combat = 2; loading = 4; unfocused = 8; turns = 16; mounted = 32; scaled = 64; otherMode = 128 }

# The file at this path, only if it is the one of this request and of this step's result. The seconds are the plan's own.
function Read-KmcFrames([string]$Path, $Request, $Result, [string]$Workload, [double]$Seconds) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw 'The run has no frame file.' }
    $told = $Result.file
    if ($told.name -cne 'cavalier-frames.csv' -or (Split-Path -Leaf $Path) -cne $told.name -or $told.bytes -ne (Get-Item -LiteralPath $Path).Length -or
        [string]$told.sha256 -cne (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'The frame file is not the one its run wrote.' }
    $file = [KmcFrameFile]::Read($Path, $script:KmcFrameColumns, $script:KmcFrameBound)
    $wanted = [ordered]@{ run = $Request.runId; token = $Request.transactionToken; commit = $Request.commit; dll = $Request.dllSha256; mvid = $Request.dllMvid; plan = $Request.cavalierPlan.sha256; workload = $Workload }
    if ((@($file.Identity.Keys | Sort-Object) -join ',') -cne (@(@($wanted.Keys) + 'frequency' + 'rows' | Sort-Object) -join ',')) { throw 'The frame file names its run otherwise.' }
    foreach ($key in $wanted.Keys) { if ([string]::IsNullOrWhiteSpace([string]$wanted[$key]) -or $file.Identity[$key] -cne [string]$wanted[$key]) { throw "The frame file belongs to another $key." } }
    if ($told.rows -ne $file.Rows) { throw 'The frame file does not hold the rows its run counted.' }
    $start = $file.Column('start'); $length = ($file.CloseAt - $start[0]) / $file.Frequency; $before = ($start[$file.Rows - 1] - $start[0]) / $file.Frequency
    if ($length -lt $Seconds) { throw "The window lasted $([Math]::Round($length, 1)) s, not $Seconds s." }
    if ($before -ge $Seconds) { throw 'The window went on after its end.' }
    foreach ($span in 'update','host','companions','cavalier') { if ($file.Without($span + '_n')) { throw "The time of $span is missing in $($file.Without($span + '_n')) frame(s)." } }
    if ($file.Sum('update_n') -ne $file.Rows -or $file.Sum('host_n') -ne $file.Rows) { throw 'An update was counted twice.' }
    return $file
}

# The whole judgement of one recorded run, but for the workload's own proof, which stands in the plan's assertions.
function Assert-KmcFrameWindow($Run, [string]$Workload, [bool]$Mounted) {
    $row = Get-KmcPlanRow $Run 'window'; $want = @($Run.plan.steps | Where-Object { $_.id -ceq 'window' })[0]; $r = $row.result
    if ($want.do -cne 'record' -or $want.workload -cne $Workload -or $r.workload -cne $Workload) { throw "The run recorded the workload $($r.workload), not $Workload." }
    if ($null -eq $Run.recorder -or $Run.recorder.released -ne $true -or $Run.recorder.complete -ne $true -or $null -ne $Run.recorder.fault) { throw 'The recorder did not end its window and take back its hooks.' }
    if ($r.warmup -lt $want.warmup) { throw 'The warm-up was cut short.' }
    if ((@($r.party | Sort-Object) -join ',') -cne (@($Run.party | Sort-Object) -join ',')) { throw 'The recorded party is not the plan''s.' }
    $pair = if ($Mounted) { 'rider,riderMount' } else { '' }
    if ((@($r.pair | Where-Object { $_ }) -join ',') -cne $pair) { throw "The mounted pair is '$(@($r.pair) -join ',')', not '$pair'." }
    if ($r.camera.drift -gt 0.05 -or $r.camera.turned -gt 0.5) { throw 'The camera moved during the window.' }
    foreach ($field in Get-KmcFrameFixed $r.conditions) { if ((ConvertTo-Json $r.conditions.$field -Compress -Depth 6) -cne (ConvertTo-Json $r.conditionsAfter.$field -Compress -Depth 6)) { throw "The condition $field changed during the run." } }
    $c = $r.conditions.cavalier
    if ($c.state -cne 'Registered' -or $c.rotation -lt 1 -or $null -ne $c.patches -or $c.privatelyPublished -ne $false) { throw "The Cavalier is $($c.state) with $($c.rotation) companions in rotation, not registered and withdrawn." }
    $file = Read-KmcFrames (Join-Path ([string]$Run.request.evidenceRoot) 'cavalier-frames.csv') $Run.request $r $Workload ([double]$want.seconds)
    $s = $script:KmcFrameState
    foreach ($name in 'paused','loading','turns','scaled','otherMode') { if ($file.WithState($s[$name])) { throw "The game was $name in $($file.WithState($s[$name])) recorded frame(s)." } }
    $off = $file.WithState($s.unfocused); if ($off -ne 0 -and $off -ne $file.Rows) { throw 'The game window won or lost the focus during the window.' }
    if ($file.WithState($s.mounted) -ne $(if ($Mounted) { $file.Rows } else { 0 })) { throw 'The recorded frames say otherwise who rides.' }
    $fought = $file.WithState($s.combat); if ($Workload -ceq 'fight') { if ($fought -ne $file.Rows) { throw "Only $fought of $($file.Rows) frames were in combat." } } elseif ($fought) { throw "$fought recorded frame(s) were in combat." }
    return $file
}

# Everybody of the party walked for the whole window: orders taken, ground covered, and nobody stuck.
function Assert-KmcFrameWalk($Run, $File, [bool]$Mounted) {
    $r = (Get-KmcPlanRow $Run 'window').result; $want = @($Run.plan.steps | Where-Object { $_.id -ceq 'window' })[0]; $party = @($Run.party).Count
    if ([double]@($r.route)[2] -lt 11.5) { throw 'The route is too short.' }
    $walkers = $party - [int]$Mounted; $legs = @($r.legs)
    if (@($r.selected).Count -lt $walkers) { throw "Only $(@($r.selected).Count) of $party were selected." }
    foreach ($leg in $legs) {
        if ($null -eq (Get-KmcPlanField $leg 'took') -or $leg.took -lt $walkers) { throw "An order at frame $($leg.f) was taken by $(Get-KmcPlanField $leg 'took') of $walkers." }
        if ($leg.gap -gt 9) { throw "At frame $($leg.f) somebody stopped $([Math]::Round($leg.gap, 1)) m from the goal." }
    }
    $orders = $File.Column('orders'); $given = $orders[$File.Rows - 1] - $orders[0]
    if ($given -lt 3 -or $given -gt $want.seconds / 2) { throw "The window holds $given new orders." }
    foreach ($name in $Run.party) { $far = @($r.moved.$name)[0]; if ($far -lt $want.seconds) { throw "$name covered only $([Math]::Round($far)) m." } }
    $walk = $File.Walking($walkers - 1)
    if ($walk[0] -lt 0.6 -or $walk[1] -gt 5) { throw "The party walked $([Math]::Round(100 * $walk[0])) % of the window and stood for up to $([Math]::Round($walk[1], 1)) s." }
    if ($Mounted) { $off = ($File.Column('residual_mm') | Measure-Object -Maximum -Minimum); if ($off.Minimum -lt 0 -or $off.Maximum -gt 1500) { throw "The rider was up to $($off.Maximum) mm from their mount." } }
    "    $($legs.Count) orders, $given of them in the window; walking $([Math]::Round(100 * $walk[0])) %, longest stand $([Math]::Round($walk[1], 1)) s, route $([Math]::Round(@($r.route)[2], 1)) m"
}

# The conditions that a run may not change and that every compared run shares. The number of units and buffs is told beside them.
function Get-KmcFrameFixed($Conditions) { return @(Get-KmcPlanNames $Conditions | Where-Object { $_ -cnotin 'units','buffs' }) }

# Whether these runs can be compared: launched one after another as A B A B ..., the same plan, party, place, view and settings, one build on each side and none twice.
# Each entry has file (KmcFrameFile), run (the executed plan) and row (its step window). What a run may differ in without a refusal is told by the caller: units and buffs.
function Assert-KmcFramesMatched([object[]]$Entries) {
    if ($Entries.Count -lt 2 -or $Entries.Count % 2) { throw 'A comparison needs the same number of runs on both sides.' }
    $first = $Entries[0]; $seen = @{}; $last = 0L
    for ($i = 0; $i -lt $Entries.Count; $i++) {
        $e = $Entries[$i]; $id = $e.file.Identity; $side = $Entries[$i % 2].file.Identity
        foreach ($key in 'run','token') { if ($seen.ContainsKey($id[$key])) { throw "$($id.run) is in the comparison twice." }; $seen[$id[$key]] = 1 }
        foreach ($key in 'commit','dll','mvid') { if ($id[$key] -cne $side[$key]) { throw "$($id.run) has another $key than the first run of its side." } }
        foreach ($key in 'plan','workload','frequency') { if ($id[$key] -cne $first.file.Identity[$key]) { throw "$($id.run) has another $key than the first run." } }
        $begin = $e.file.Column('start')[0]; if ($begin -le $last) { throw "$($id.run) was not recorded after the run before it, or the computer was started again between them." }; $last = $e.file.CloseAt
        $a = $first.row.result; $b = $e.row.result
        foreach ($field in Get-KmcFrameFixed $a.conditions) { if ((ConvertTo-Json $b.conditions.$field -Compress -Depth 6) -cne (ConvertTo-Json $a.conditions.$field -Compress -Depth 6)) { throw "$($id.run) ran under another $field." } }
        foreach ($field in 'party','pair') { if ((@($b.$field) -join ',') -cne (@($a.$field) -join ',')) { throw "$($id.run) had another $field." } }
        if ($e.file.WithState($script:KmcFrameState.unfocused) -ne 0 -ne ($first.file.WithState($script:KmcFrameState.unfocused) -ne 0)) { throw "$($id.run) had the game window in another state." }
        $points = @(,@(@($a.camera.at), @($b.camera.at))); if ($null -ne (Get-KmcPlanField $a 'route')) { $points += ,@(@($a.route)[0], @($b.route)[0]); $points += ,@(@($a.route)[1], @($b.route)[1]) }
        foreach ($pair in $points) { foreach ($k in 0..2) { if ([Math]::Abs([double]@($pair[0])[$k] - [double]@($pair[1])[$k]) -gt 0.1) { throw "$($id.run) had another route or view." } } }
        if ([Math]::Abs($a.camera.turn - $b.camera.turn) -gt 0.5 -or [Math]::Abs($a.camera.zoom - $b.camera.zoom) -gt 0.1) { throw "$($id.run) had another route or view." }
    }
    foreach ($key in 'commit','dll','mvid') { if ($Entries[0].file.Identity[$key] -ceq $Entries[1].file.Identity[$key]) { throw "Both sides have the same $key." } }
}

# ---- numbers

function Get-KmcFramePercentile([double[]]$Sorted, [double]$Share) { return $Sorted[[Math]::Max(0, [int][Math]::Ceiling($Share * $Sorted.Count) - 1)] }   # nearest rank

function Measure-KmcFrames($File) {
    $each = $File.Intervals(); $sorted = [double[]]$each.Clone(); [Array]::Sort($sorted); $minutes = ($each | Measure-Object -Sum).Sum / 60000; $collected = $File.Collected(); $gc = $File.Collections()
    $row = [ordered]@{ frames = $File.Rows; seconds = $minutes * 60; median_ms = ($sorted[[int][Math]::Floor(($sorted.Count - 1) / 2)] + $sorted[[int][Math]::Floor($sorted.Count / 2)]) / 2; p95_ms = Get-KmcFramePercentile $sorted 0.95; p99_ms = Get-KmcFramePercentile $sorted 0.99; max_ms = $sorted[-1] }
    foreach ($limit in 33.3, 50, 100) { $row["gt$($limit)_per_min"] = @($each | Where-Object { $_ -gt $limit }).Count / $minutes }
    $row.gc = $gc; $row.collections = $(if ($gc -ceq 'unknown') { $null } else { $File.CloseGc - $File.Column('gc')[0] })
    $long = 0; $both = 0; for ($i = 0; $i -lt $each.Count; $i++) { if ($each[$i] -gt 50) { $long++; if ($collected[$i]) { $both++ } } }
    $row.gt50 = $long; $row.gt50_with_gc = $(if ($gc -ceq 'unknown') { $null } else { $both })
    $heap = $File.Column('heap'); $grown = 0.0; for ($i = 0; $i -lt $File.Rows; $i++) { $next = if ($i -eq $File.Rows - 1) { $File.CloseHeap } else { $heap[$i + 1] }; if ($next -gt $heap[$i]) { $grown += $next - $heap[$i] } }
    $row.heap_growth_mb_per_min = $grown / 1MB / $minutes   # what the heap grew between frames, all of the game included: a floor of what was allocated
    $row.own_us = $File.Sum('own') * 1e6 / $File.Frequency / $File.Rows
    # The mod's update without the plan engine that drives the run.
    $row.product_us = ($File.Sum('update_in') - $File.Sum('host_in')) * 1e6 / $File.Frequency / $File.Rows
    foreach ($span in $script:KmcFrameSpans) { $row[$span + '_calls'] = $File.Sum($span + '_n') / $File.Rows; $row[$span + '_us'] = $File.Sum($span + '_in') * 1e6 / $File.Frequency / $File.Rows; $row[$span + '_own_us'] = $File.Sum($span + '_ex') * 1e6 / $File.Frequency / $File.Rows }
    return [pscustomobject]$row
}

# The three columns that the mission's comparison tools read. A collection that cannot be known stays empty. Never over an older file.
function Export-KmcFrames($File, [string]$Path) {
    $each = $File.Intervals(); $collected = $File.Collected(); $known = $File.Collections() -cne 'unknown'; $frame = $File.Column('frame'); $text = New-Object Text.StringBuilder; [void]$text.Append("frame,frame_ms,gc_changed`n")
    for ($i = 0; $i -lt $File.Rows; $i++) { [void]$text.Append($frame[$i]).Append(',').Append($each[$i].ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture)).Append(',').Append($(if (!$known) { '' } elseif ($collected[$i]) { '1' } else { '0' })).Append("`n") }
    $bytes = (New-Object Text.UTF8Encoding($false)).GetBytes($text.ToString()); $stream = [IO.File]::Open([IO.Path]::GetFullPath($Path), [IO.FileMode]::CreateNew); try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() }
}
