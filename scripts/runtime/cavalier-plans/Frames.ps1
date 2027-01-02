# The reader of one recorded window of frames (plan step record, Diagnostics/RuntimeAutomationHost.CavalierPlanRecord.cs), shared by the plans frames-*. It judges whether the
# recording is whole, belongs to its run and holds the workload its plan names; it never judges whether a build is fast. Numbers are for comparing whole runs.
if (-not ('KmcFrameFile' -as [type])) { Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'KmcFrameFile.cs'))) }
$script:KmcFrameSpans = 'update','host','custody','trace','controls','shield','companions','feats','cavalier','stockCheck','stockScan','persistence','pairs','turn','observer','saddles','riderSync','riderPose','hookMove','hookAnimation','hookPointer','hookEngagement'
$script:KmcFrameColumns = 'row,frame,start,delta_us,gc,heap,state,moving,moved_mm,residual_mm,orders,own,' + (@($script:KmcFrameSpans | ForEach-Object { $_ + '_n,' + $_ + '_in,' + $_ + '_ex' }) -join ',')
$script:KmcFrameBound = 40000
$script:KmcFrameState = @{ paused = 1; combat = 2; loading = 4; unfocused = 8; turns = 16; mounted = 32; scaled = 64; otherMode = 128; modWindow = 256 }

# The file at this path, only if it is the one of this request and of this step's result. The seconds are the plan's own.
function Read-KmcFrames([string]$Path, $Request, $Result, [string]$Workload, [double]$Seconds) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw 'The run has no frame file.' }
    $told = $Result.file; Assert-KmcNotReparsePoint $Path 'frame file'; Assert-KmcNotHardLink $Path 'frame file'
    if ($told.name -cne 'cavalier-frames.csv' -or (Split-Path -Leaf $Path) -cne $told.name -or $told.bytes -ne (Get-Item -LiteralPath $Path).Length -or
        [string]$told.sha256 -cne (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()) { throw 'The frame file is not the one its run wrote.' }
    # The game's own list of what it wrote names this file once, with the same bytes.
    $listPath = Join-Path (Split-Path -Parent $Path) 'runtime-artifacts.json'; if (-not (Test-Path -LiteralPath $listPath -PathType Leaf)) { throw 'The run has no list of its artifacts.' }
    # The same judgement as for every other native run: identity, exact fields, nothing twice, nothing that is not on the list of allowed artifacts, every length and hash.
    Assert-KmcReadOnlyArtifactManifest $Request (Get-FileHash -LiteralPath $listPath -Algorithm SHA256).Hash.ToLowerInvariant() -GameResult
    $list = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($listPath)); $listed = @($list.artifacts | Where-Object { $_.relativePath -ceq 'cavalier-frames.csv' -or $_.kind -ceq 'cavalier-frames' })
    if ($list.runId -cne $Request.runId -or $listed.Count -ne 1 -or $listed[0].relativePath -cne 'cavalier-frames.csv' -or $listed[0].kind -cne 'cavalier-frames' -or $listed[0].length -ne $told.bytes -or $listed[0].sha256 -cne $told.sha256) { throw 'The list of the run''s artifacts does not name this frame file.' }
    $file = [KmcFrameFile]::Read($Path, $script:KmcFrameColumns, $script:KmcFrameBound)
    $wanted = [ordered]@{ run = $Request.runId; token = $Request.transactionToken; commit = $Request.commit; dll = $Request.dllSha256; mvid = $Request.dllMvid; plan = $Request.cavalierPlan.sha256; workload = $Workload }
    if ((@($file.Identity.Keys | Sort-Object) -join ',') -cne (@(@($wanted.Keys) + 'frequency' + 'rows' | Sort-Object) -join ',')) { throw 'The frame file names its run otherwise.' }
    foreach ($key in $wanted.Keys) { if ([string]::IsNullOrWhiteSpace([string]$wanted[$key]) -or $file.Identity[$key] -cne [string]$wanted[$key]) { throw "The frame file belongs to another $key." } }
    if ($told.rows -ne $file.Rows) { throw 'The frame file does not hold the rows its run counted.' }
    $start = $file.Column('start'); $length = ($file.CloseAt - $start[0]) / $file.Frequency; $before = ($start[$file.Rows - 1] - $start[0]) / $file.Frequency
    if ($length -lt $Seconds) { throw "The window lasted $([Math]::Round($length, 1)) s, not $Seconds s." }
    if ($before -ge $Seconds) { throw 'The window went on after its end.' }
    # The update calls these in every frame, whatever happens. One that is missing would look like a build that saves its time.
    foreach ($span in 'update','host','custody','companions','cavalier','persistence','controls','saddles','shield','trace','pairs','observer','turn') { if ($file.Without($span + '_n')) { throw "The time of $span is missing in $($file.Without($span + '_n')) frame(s)." } }
    if ($file.Sum('update_n') -ne $file.Rows -or $file.Sum('host_n') -ne $file.Rows) { throw 'An update was counted twice.' }
    return $file
}

# Whether these are exactly those names, each by itself.
function Test-KmcFrameNames([object[]]$Have, [object[]]$Want) { if (@($Have).Count -ne @($Want).Count) { return $false }; for ($i = 0; $i -lt @($Want).Count; $i++) { if (@($Have)[$i] -isnot [string] -or @($Have)[$i] -cne @($Want)[$i]) { return $false } }; return $true }

# Who was there: one actor, one line on the companion and one on the buffs for each of the party, whole and by name. Gives nothing when it is so.
function Get-KmcFrameActorsFault($Conditions, [string[]]$Party) {
    foreach ($field in 'actors','pets','buffs') {
        $lines = @(Get-KmcPlanField $Conditions $field); if ($lines.Count -ne $Party.Count -or @($Party | Where-Object { $name = $_; @($lines | Where-Object { ([string]$_ -split ':')[0] -ceq $name }).Count -ne 1 }).Count) { return "The $field do not tell of each of the party once." }
        foreach ($line in $lines) {
            $good = switch ($field) { 'actors' { [string]$line -cmatch '^[^:]+:[0-9a-f]{32}:[0-9]+\z' } 'pets' { [string]$line -cmatch '^[^:]+:([^:]+):[A-Z][a-z]+\z' -and ($Matches[1] -ceq 'none' -or $Party -ccontains $Matches[1]) }
                # Another mod may add something of its own behind the 32 digits of a blueprint.
                'buffs' { if ([string]$line -cnotmatch '^[^:]+:(0|[1-9][0-9]*):(.*)\z') { $false } else { $count = [int]$Matches[1]; $rest = $Matches[2]; if ($count -eq 0) { $rest -ceq '' } else { $ids = @($rest -split '\+'); $fits = $ids.Count -eq $count -and @($ids | Where-Object { $_ -cnotmatch '^[0-9a-f]{32}' }).Count -eq 0; for ($i = 1; $i -lt $ids.Count; $i++) { if ([string]::CompareOrdinal($ids[$i - 1], $ids[$i]) -gt 0) { $fits = $false } }; $fits } } } }
            if (-not $good) { return "The $field tell '$line'." }
        }
    }
}

# The mods as the game's loader listed them, in their order: each once, with its name and version, and Mounted Combat among them.
function Assert-KmcFrameMods([string]$Id, $Conditions) {
    $mods = @(Get-KmcPlanField $Conditions 'mods')
    # Read from the property itself: what a function hands back loses a list around one value.
    foreach ($mod in $mods) { foreach ($field in 'id','version') { $told = $(if ($null -ne $mod) { $mod.PSObject.Properties[$field] }); if ($null -eq $told -or $told.Value -isnot [string] -or [string]::IsNullOrWhiteSpace($told.Value)) { throw "$Id lists a mod without its name or version." } } }
    if (@($mods | Where-Object { $_.id -ceq 'KingmakerMountedCombat' }).Count -ne 1 -or @($mods | ForEach-Object { $_.id } | Sort-Object -Unique).Count -ne $mods.Count) { throw "$Id does not list Mounted Combat and every mod once." }
}

# The whole judgement of one recorded run, but for the workload's own proof, which stands in the plan's assertions.
function Assert-KmcFrameWindow($Run, [string]$Workload, [bool]$Mounted) {
    $row = Get-KmcPlanRow $Run 'window'; $want = @($Run.plan.steps | Where-Object { $_.id -ceq 'window' })[0]; $r = $row.result
    if ($want.do -cne 'record' -or $want.workload -cne $Workload -or $r.workload -cne $Workload) { throw "The run recorded the workload $($r.workload), not $Workload." }
    if ($null -eq $Run.recorder -or $Run.recorder.released -ne $true -or $Run.recorder.complete -ne $true -or $null -ne $Run.recorder.fault) { throw 'The recorder did not end its window and take back its hooks.' }
    if ($r.warmup -lt $want.warmup) { throw 'The warm-up was cut short.' }
    if (-not (Test-KmcFrameNames @($r.party | Sort-Object) @($Run.party | Sort-Object))) { throw 'The recorded party is not the plan''s.' }
    $pair = @(if ($Mounted) { 'rider','riderMount' })
    if ($(if ($Mounted) { -not (Test-KmcFrameNames @($r.pair) $pair) } else { $null -ne $r.pair })) { throw "The mounted pair is '$(@($r.pair) -join ',')', not '$($pair -join ',')'." }
    if ($r.camera.drift -gt 0.05 -or $r.camera.turned -gt 0.5 -or $r.camera.zoomed -gt 0.1) { throw 'The camera moved during the window.' }
    foreach ($c in $r.conditions, $r.conditionsAfter) { $fault = Get-KmcFrameActorsFault $c @($Run.party); if ($fault) { throw $fault }; Assert-KmcFrameMods ([string]$Run.request.runId) $c }
    foreach ($field in Get-KmcFrameFixed $r.conditions) { if ((ConvertTo-Json $r.conditions.$field -Compress -Depth 6) -cne (ConvertTo-Json $r.conditionsAfter.$field -Compress -Depth 6)) { throw "The condition $field changed during the run." } }
    if ($Workload -cne 'fight' -and $r.camera.shaken -gt 0.05) { throw 'The view shook during the window.' }
    # The record step allows native commands in its window; only the workload's own may be there.
    $odd = @(Get-KmcPlanEvents $Run 'window' 'command' | Where-Object { @($Run.party) -ccontains [string]$_.unit } | Where-Object { $e = $_; $type = [string](Get-KmcPlanField $e 'type')
        if ($Workload -ceq 'walk') { $type -cne 'UnitMoveTo' } elseif ($Workload -ceq 'fight') { $type -cne 'UnitAttackOfOpportunity' -and ([string]$e.unit -cnotin 'rider','riderMount' -or $type -cne 'MountedPairAttackCommand') } else { $true } })
    if ($odd.Count) { throw "$($odd[0].unit) had the order '$(Get-KmcPlanField $odd[0] 'type')', which is no part of this workload." }
    $c = $r.conditions.cavalier
    if ($c.state -cne 'Registered' -or $c.rotation -lt 1 -or $null -ne $c.patches -or $c.privatelyPublished -ne $false) { throw "The Cavalier is $($c.state) with $($c.rotation) companions in rotation, not registered and withdrawn." }
    $file = Read-KmcFrames (Join-Path ([string]$Run.request.evidenceRoot) 'cavalier-frames.csv') $Run.request $r $Workload ([double]$want.seconds)
    # A blow may shake the view for a moment; a view that stays elsewhere draws another picture.
    if ($Workload -ceq 'fight' -and $r.camera.shaking -gt $file.Rows / 5) { throw "The view was away from its place in $($r.camera.shaking) frames." }
    $s = $script:KmcFrameState
    # Under the mod loader's window the picture and other mods behave differently. A recording from before the step closed it does not tell, and is refused.
    $over = $file.WithState($s.modWindow); $told = Get-KmcPlanField $r 'modWindow'
    if ((Get-KmcPlanField $told 'found') -isnot [bool] -or (Get-KmcPlanField $told 'open') -isnot [bool] -or $told.open -or $over) { throw "The mod loader's window was not closed for the whole window: open in $over recorded frame(s)." }
    foreach ($name in 'paused','loading','turns','scaled','otherMode') { if ($file.WithState($s[$name])) { throw "The game was $name in $($file.WithState($s[$name])) recorded frame(s)." } }
    $off = $file.WithState($s.unfocused); if ($off -ne 0 -and $off -ne $file.Rows) { throw 'The game window won or lost the focus during the window.' }
    if ($file.WithState($s.mounted) -ne $(if ($Mounted) { $file.Rows } else { 0 })) { throw 'The recorded frames say otherwise who rides.' }
    if ($Mounted) { $off = $file.Column('residual_mm') | Measure-Object -Maximum -Minimum; if ($off.Minimum -lt 0 -or $off.Maximum -gt 1500) { throw "The rider was up to $($off.Maximum) mm from their mount." } }
    $fought = $file.WithState($s.combat); if ($Workload -ceq 'fight') { if ($fought -ne $file.Rows) { throw "Only $fought of $($file.Rows) frames were in combat." } } elseif ($fought) { throw "$fought recorded frame(s) were in combat." }
    $wrong = $file.MotionFault(@($Run.party).Count); if ($wrong) { throw "The recorded movement is impossible at $wrong." }
    $sum = 0.0; foreach ($name in $Run.party) { $sum += 1000 * [double]@($r.moved.$name)[0] }; if ([Math]::Abs($sum - $file.Sum('moved_mm')) -gt $file.Rows * 0.5 + 1) { throw 'The way of each unit and the recorded way of the party differ.' }
    # Somebody stood at most as long as not everybody walked, and at least as long as nobody did.
    $most = $file.Walking(@($Run.party).Count)[1]; $least = $file.Walking(1)[1]
    foreach ($name in $Run.party) { $stood = [double]@($r.moved.$name)[1]; if ($stood -gt $most + 0.05 -or $stood -lt $least - 0.05) { throw "$name is told to have stood for $([Math]::Round($stood, 2)) s, which the recorded frames do not allow." } }
    $longest = 0.0; foreach ($name in $Run.party) { $longest += [double]@($r.moved.$name)[1] }; if ($longest -gt $file.Standing(@($Run.party).Count) + 0.25) { throw 'The longest stands of all are together longer than the recorded frames allow.' }
    return $file
}

# Everybody of the party walked for the whole window: orders taken, ground covered, and nobody stuck.
function Assert-KmcFrameWalk($Run, $File, [bool]$Mounted) {
    $r = (Get-KmcPlanRow $Run 'window').result; $want = @($Run.plan.steps | Where-Object { $_.id -ceq 'window' })[0]; $party = @($Run.party).Count
    if ([double]@($r.route)[2] -lt 11.5) { throw 'The route is too short.' }
    # The mount walks for its rider. Which of the two is selected is the mod's choice; everybody else has to be, and nobody of another party.
    $movers = @($Run.party | Where-Object { -not $Mounted -or $_ -cne 'rider' }); $legs = @($r.legs)
    $missing = @($Run.party | Where-Object { @($r.selected) -cnotcontains $_ }); if ($Mounted -and $missing.Count -eq 1 -and $missing[0] -cin 'rider','riderMount') { $missing = @() }
    if ($missing.Count -or @($r.selected | Where-Object { @($Run.party) -cnotcontains $_ }).Count) { throw "Selected were $(@($r.selected) -join ', ')." }
    # Every walk command of the run's own orders, and the one unit that carries it out.
    $known = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
    foreach ($leg in $legs) {
        # The native move's own start event comes only near its goal, so the taken command itself is the proof, and how far from its place in the formation it left the unit.
        $took = @(Get-KmcPlanField $leg 'took'); $late = @($movers | Where-Object { $took -cnotcontains $_ }); if ($late.Count) { throw "$($late -join ', ') did not take the order at frame $($leg.f)." }
        if ($took.Count -ne $movers.Count) { throw "The order at frame $($leg.f) moved others than the party's walkers." }
        $ids = @($leg.commands); $by = @(Get-KmcPlanField $leg 'by'); if ($ids.Count -ne $took.Count) { throw "The order at frame $($leg.f) does not tell its commands." }; if ($by.Count -ne $took.Count) { throw "The order at frame $($leg.f) does not tell who carries its commands out." }
        for ($i = 0; $i -lt $took.Count; $i++) {
            if ([string]$by[$i] -cne [string]$took[$i]) { throw "At frame $($leg.f) the command of $($took[$i]) was carried out by '$($by[$i])'." }
            if ($known.ContainsKey([string]$ids[$i])) { throw "The command $($ids[$i]) at frame $($leg.f) is told twice." }; $known[[string]$ids[$i]] = [string]$took[$i]
        }
        $far = @($leg.short); if ($far.Count -ne $took.Count) { throw "The order at frame $($leg.f) does not tell where everybody stopped." }
        if ($leg.others -ne 0) { throw "After the order at frame $($leg.f) somebody walked by another order." }
        $aside = @($leg.aside | Where-Object { $_ -lt 0 -or $_ -gt 1 }); if (@($leg.aside).Count -ne $took.Count -or $aside.Count) { throw "The order at frame $($leg.f) sent somebody to another place than the formation's." }
        for ($i = 0; $i -lt $far.Count; $i++) { if ($far[$i] -gt 4) { throw "$($took[$i]) stopped $([Math]::Round($far[$i], 1)) m from the place given at frame $($leg.f)." } }
        if ($leg.gap -gt 9) { throw "At frame $($leg.f) somebody stopped $([Math]::Round($leg.gap, 1)) m from the goal." }
    }
    $frame = $File.Column('frame'); $fault = $File.OrderFault([long[]]@($legs | ForEach-Object { $_.f })); if ($fault) { throw "The recorded orders are not the ones the run tells of: $fault." }
    $given = @($legs | Where-Object { $_.f -ge $frame[0] -and $_.f -le $frame[$File.Rows - 1] }).Count
    if ($given -lt 3 -or $given -gt $want.seconds / 2) { throw "The window holds $given new orders." }
    # The recorder looks once in each frame; a move that came and went between two looks still stands in the trace.
    # A command of the run's own orders belongs to its one unit, whoever is told to have had it and in whichever step it ends. Other orders of the party are judged in the window.
    foreach ($e in @($Run.events | Where-Object { $_.k -ceq 'command' })) {
        $id = [string](Get-KmcPlanField $e 'command'); $unit = [string](Get-KmcPlanField $e 'unit')
        if ($known.ContainsKey($id)) { if ($known[$id] -cne $unit) { throw "'$unit' walked at frame $($e.f) by the command of $($known[$id])." } } elseif ($e.step -ceq 'window' -and @($Run.party) -ccontains $unit) { throw "$unit walked by another order at frame $($e.f)." }
    }
    foreach ($name in $Run.party) {
        $far, $stood = @($r.moved.$name); if ($far -lt $want.seconds) { throw "$name covered only $([Math]::Round($far)) m." }
        if ($stood -gt 8) { throw "$name stood still for $([Math]::Round($stood, 1)) s." }
    }
    # All but one have to be on their way most of the time; a stand of the party is one of everybody.
    $walk = @($File.Walking($party - 1)[0], $File.Walking(1)[1])
    if ($walk[0] -lt 0.6 -or $walk[1] -gt 5) { throw "The party walked $([Math]::Round(100 * $walk[0])) % of the window and stood for up to $([Math]::Round($walk[1], 1)) s." }
    "    $($legs.Count) orders, $given of them in the window; walking $([Math]::Round(100 * $walk[0])) %, longest stand $([Math]::Round($walk[1], 1)) s, route $([Math]::Round(@($r.route)[2], 1)) m"
}

# The conditions that a run may not change and that every compared run shares. The number of units and buffs is told beside them.
function Get-KmcFrameFixed($Conditions) { return @(Get-KmcPlanNames $Conditions | Where-Object { $_ -cnotin 'units','buffs' }) }

# The launcher's verdict, bound to this request and to these very bytes of the game's result, with everything put back. Gives the launch's start and end.
function Assert-KmcFrameVerdict($Request, $Game, $Verdict, [string]$GameSha256) {
    foreach ($name in 'runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken') {
        $want = [string]$Request.$name; if ([string]::IsNullOrWhiteSpace($want) -or [string](Get-KmcPlanField $Verdict $name) -cne $want -or [string](Get-KmcPlanField $Game $name) -cne $want) { throw "The verdict or the game's result belongs to another $name." }
    }
    if ((Get-KmcPlanField $Verdict 'status') -cne 'PASS' -or (Get-KmcPlanField $Game 'status') -cne 'PASS' -or $null -eq $Verdict.PSObject.Properties['errors'] -or @($Verdict.errors).Count) { throw 'The run did not pass.' }
    if ((Get-KmcPlanField $Verdict 'modsRestored') -ne $true -or (Get-KmcPlanField $Verdict 'saveProtectionPassed') -ne $true) { throw 'The run does not prove that everything was put back.' }
    if ([string](Get-KmcPlanField $Verdict 'gameResultSha256') -cne $GameSha256) { throw 'The verdict was given on another game result.' }
    $started = [DateTimeOffset]::MinValue; $ended = [DateTimeOffset]::MinValue; $style = [Globalization.DateTimeStyles]::RoundtripKind; $plain = [Globalization.CultureInfo]::InvariantCulture
    if (-not [DateTimeOffset]::TryParse([string]$Verdict.startedAtUtc, $plain, $style, [ref]$started) -or -not [DateTimeOffset]::TryParse([string]$Verdict.completedAtUtc, $plain, $style, [ref]$ended) -or $ended -le $started) { throw 'The launch has no usable times.' }
    return $started, $ended
}

# The launcher writes its verdict before its own final readers have judged the run. This receipt comes after them, as the last thing of a run that passed everything.
function Assert-KmcFrameReceipt($Receipt, $Request, [string]$VerdictSha256, [string]$GameSha256, [string]$ArtifactsSha256) {
    if ((@(Get-KmcPlanNames $Receipt) -join ',') -cne 'schemaVersion,runId,transactionToken,resultSha256,gameResultSha256,artifactsSha256,completedAtUtc' -or $Receipt.schemaVersion -ne 1) { throw 'This is no receipt of a finished run.' }
    if ($Receipt.runId -cne $Request.runId -or $Receipt.transactionToken -cne $Request.transactionToken -or $Receipt.resultSha256 -cne $VerdictSha256 -or $Receipt.gameResultSha256 -cne $GameSha256 -or $Receipt.artifactsSha256 -cne $ArtifactsSha256) { throw 'The receipt belongs to another run or result.' }
}

# The game and the loader a run was played with, from the game's own result.
function Get-KmcFramePlatform($Game) {
    $all = [ordered]@{}; foreach ($name in 'gameVersion','gameAssemblySha256','gameAssemblyMvid','ummVersion','ummSha256','harmony12Version','harmony12Sha256') { $value = [string](Get-KmcPlanField $Game $name); if ([string]::IsNullOrWhiteSpace($value)) { throw "The game's result does not tell its $name." }; $all[$name] = $value }
    return [pscustomobject]$all
}

# The side of a run of frames-stack, and its mods as the game's loader listed them, in their order: Mounted Combat by itself (alone), or among the machine's others (full).
function Get-KmcStackSide([string]$Id) { if ($Id -cmatch '^cav08-plan-frames-stack-') { return 'alone' }; if ($Id -cmatch '^cav07-plan-frames-stack-') { return 'full' }; throw "$Id belongs to no side of the comparison with other mods." }
function Assert-KmcFrameStack([string]$Id, $Conditions) {
    Assert-KmcFrameMods $Id $Conditions; $mods = @($Conditions.mods)
    if ((Get-KmcStackSide $Id) -ceq 'alone') { if ($mods.Count -ne 1) { throw "$Id was to run without another mod, but had $($mods.Count - 1)." } }
    elseif ($mods.Count -lt 2) { throw "$Id was to run beside the machine's mods, but had none." }
    "    $(@($mods | ForEach-Object { $_.id + ' ' + $_.version }) -join ', ')"
}
# The mods of a run are all that were switched on: the loader's own list tells of a mod that did not start, which the list of the running ones leaves out.
function Assert-KmcFrameLoaded($Request, $Conditions) {
    $id = [string]$Request.runId; $mods = @($Conditions.mods)
    # Read as the game listed it among its artifacts, with its bytes and its run, and complete: one that met an error may leave mods out.
    $inventory = Read-KmcChunk7ManifestArtifact $Request (Read-KmcJson (Join-Path $Request.evidenceRoot 'runtime-artifacts.json')) 'runtime-loader-inventory.json' 'runtime-loader-inventory'
    if ($inventory.status -isnot [string] -or $inventory.status -cne 'PASS' -or @($inventory.errors).Count) { throw "The loader's list of $id is not complete." }
    $told = $(if ($null -ne $inventory.observations) { $inventory.observations.PSObject.Properties['modEntries'] }); $entries = @(if ($null -ne $told) { $told.Value }); if (-not $entries.Count) { throw "The loader's list of $id names no mod." }
    foreach ($entry in $entries) { $field = @{}; foreach ($name in 'id','enabled','active') { $told = $(if ($null -ne $entry) { $entry.PSObject.Properties[$name] }); $field[$name] = $(if ($null -ne $told) { ,$told.Value }) }
        if ($field.id -isnot [string] -or [string]::IsNullOrWhiteSpace($field.id) -or $field.enabled -isnot [bool] -or $field.active -isnot [bool]) { throw "The loader's list of $id holds a malformed mod." } }
    $off = @($entries | Where-Object { $_.enabled -and -not $_.active }); if ($off.Count) { throw "$id ran without $(@($off | ForEach-Object { $_.id }) -join ', '), which was switched on." }
    $odd = @($entries | Where-Object { $_.active -and -not $_.enabled }); if ($odd.Count) { throw "$id ran with $(@($odd | ForEach-Object { $_.id }) -join ', '), which was switched off." }
    if (-not (Test-KmcFrameNames @($mods | ForEach-Object { $_.id }) @($entries | Where-Object { $_.active } | ForEach-Object { $_.id }))) { throw "$id tells of other mods than the loader's list." }
}

# Where each walker of a party was sent, at both ends of the way. A mount goes to the place of its selected rider. Which of the two was selected is the mod's choice and may differ.
function Get-KmcFrameGoals($Result) {
    $pair = @($Result.pair | Where-Object { $_ }); $all = [ordered]@{}
    foreach ($end in 0, 1) { foreach ($unit in @(@($Result.party) | Where-Object { -not $pair.Count -or $_ -cne $pair[0] } | Sort-Object)) {
        $slot = $(if ($pair.Count -and $unit -ceq $pair[1] -and @($Result.selected) -ccontains $pair[0]) { $pair[0] } else { $unit }); $all["$unit $end"] = Get-KmcPlanField @($Result.places)[$end] $slot } }
    return $all
}

# Whether these runs can be compared: launched one after another as A B A B ..., the same plan, party, place, view and settings, one build on each side and none twice.
# With Stack it is another question: one and the same build, by itself and beside the machine's mods, in pairs whose order turns round each time (alone full, full alone, alone full).
# Each entry has file (KmcFrameFile), row (its step window), platform (Get-KmcFramePlatform), and when its launch started and ended by the launcher's clock: the stopwatch of a frame file begins anew in every game. What a run may differ in without a refusal is told by the caller: units and buffs.
function Assert-KmcFramesMatched([object[]]$Entries, [switch]$Stack) {
    if ($Entries.Count -lt 2 -or $Entries.Count % 2) { throw 'A comparison needs the same number of runs on both sides.' }
    if (-not $Stack) { foreach ($e in $Entries) { if ($e.file.Identity.run -clike '*-frames-stack-*') { throw "$($e.file.Identity.run) belongs to the comparison beside other mods and to no other." } } }
    $first = $Entries[0]; $seen = @{}; $last = [DateTimeOffset]::MinValue; $listed = @{}
    if ($Stack) {
        # The measured runs are these six; a fourth of a side is a trial before them and never a number.
        $named = @($Entries | ForEach-Object { $_.file.Identity.run } | Sort-Object) -join ','; foreach ($e in $Entries) { [void](Get-KmcStackSide $e.file.Identity.run) }
        $order = @($Entries | ForEach-Object { Get-KmcStackSide $_.file.Identity.run }); $turned = @{ alone = 'full'; full = 'alone' }
        for ($i = 0; $i -lt $order.Count; $i++) { $want = $(if ($i -eq 0) { $order[0] } elseif ($i % 2) { $turned[$order[$i - 1]] } else { $order[$i - 1] }); if ($order[$i] -cne $want) { throw "The sides were not launched in turning pairs: $($order -join ', ')." } }
        $six = @(foreach ($side in 'cav07','cav08') { foreach ($k in 1..3) { "$side-plan-frames-stack-0$k" } }) -join ','; if ($named -cne $six) { throw "This comparison is of the runs 01 to 03 of both sides, once each, not of $named." }
    }
    for ($i = 0; $i -lt $Entries.Count; $i++) {
        $e = $Entries[$i]; $id = $e.file.Identity; $side = $Entries[$(if ($Stack) { 0 } else { $i % 2 })].file.Identity
        foreach ($key in 'run','token') { if ($seen.ContainsKey($id[$key])) { throw "$($id.run) is in the comparison twice." }; $seen[$id[$key]] = 1 }
        foreach ($key in 'commit','dll','mvid') { if ($id[$key] -cne $side[$key]) { throw "$($id.run) has another $key than the first run of its side." } }
        foreach ($key in 'plan','workload','frequency') { if ($id[$key] -cne $first.file.Identity[$key]) { throw "$($id.run) has another $key than the first run." } }
        if ($e.started -isnot [DateTimeOffset] -or $e.ended -isnot [DateTimeOffset] -or $e.ended -le $e.started -or $e.started -lt $last) { throw "$($id.run) was not launched after the end of the run before it." }; $last = $e.ended
        $a = $first.row.result; $b = $e.row.result
        foreach ($name in Get-KmcPlanNames $first.platform) { if ($e.platform.$name -cne $first.platform.$name) { throw "$($id.run) was played with another $name." } }
        if ($Stack) {
            [void](Assert-KmcFrameStack $id.run $b.conditions); $mine = Get-KmcStackSide $id.run; $list = ConvertTo-Json @($b.conditions.mods) -Compress; if (-not $listed.ContainsKey($mine)) { $listed[$mine] = $list }
            if ($listed[$mine] -cne $list) { throw "$($id.run) ran beside other mods, or in another order, than the first run of its side." }
            $own = @($b.conditions.mods | Where-Object { $_.id -ceq 'KingmakerMountedCombat' })[0].version; if ($own -cne @($a.conditions.mods | Where-Object { $_.id -ceq 'KingmakerMountedCombat' })[0].version) { throw "$($id.run) ran another Mounted Combat." }
        }
        foreach ($field in Get-KmcFrameFixed $a.conditions | Where-Object { -not $Stack -or $_ -cne 'mods' }) { if ((ConvertTo-Json $b.conditions.$field -Compress -Depth 6) -cne (ConvertTo-Json $a.conditions.$field -Compress -Depth 6)) { throw "$($id.run) ran under another $field." } }
        foreach ($field in 'party','pair') { if ((@($b.$field) -join ',') -cne (@($a.$field) -join ',')) { throw "$($id.run) had another $field." } }
        if ($e.file.WithState($script:KmcFrameState.unfocused) -ne 0 -ne ($first.file.WithState($script:KmcFrameState.unfocused) -ne 0)) { throw "$($id.run) had the game window in another state." }
        if (($null -eq $a.arena) -ne ($null -eq $b.arena)) { throw "$($id.run) had another route or view." }
        $points = @(@(@($a.camera.at), @($b.camera.at)), @(@($a.camera.lens), @($b.camera.lens))); if ($null -ne $a.arena) { $points += ,@(@($a.arena)[0], @($b.arena)[0]); $points += ,@(@($a.arena)[1], @($b.arena)[1]) }; if ($null -ne (Get-KmcPlanField $a 'route')) { $points += ,@(@($a.route)[0], @($b.route)[0]); $points += ,@(@($a.route)[1], @($b.route)[1])
            $here = Get-KmcFrameGoals $a; $there = Get-KmcFrameGoals $b; if ((@($here.Keys) -join ',') -cne (@($there.Keys) -join ',')) { throw "$($id.run) had another route or view." }
            foreach ($unit in $here.Keys) { if (@($here[$unit]).Count -ne 3 -or @($there[$unit]).Count -ne 3) { throw "$($id.run) or the first run does not tell where $unit was sent." }; $points += ,@(@($here[$unit]), @($there[$unit])) } }
        foreach ($pair in $points) { foreach ($k in 0..2) { if ([Math]::Abs([double]@($pair[0])[$k] - [double]@($pair[1])[$k]) -gt 0.1) { throw "$($id.run) had another route or view." } } }
        if ([Math]::Abs($a.camera.turn - $b.camera.turn) -gt 0.5 -or [Math]::Abs($a.camera.zoom - $b.camera.zoom) -gt 0.1) { throw "$($id.run) had another route or view." }
    }
    if (-not $Stack) { foreach ($key in 'commit','dll','mvid') { if ($Entries[0].file.Identity[$key] -ceq $Entries[1].file.Identity[$key]) { throw "Both sides have the same $key." } } }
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
    $row.heap_growth_kb_per_frame = $grown / 1KB / $File.Rows
    $row.own_us = $File.Sum('own') * 1e6 / $File.Frequency / $File.Rows
    # The mod's update without the plan engine that drives the run.
    $row.product_us = ($File.Sum('update_in') - $File.Sum('host_in')) * 1e6 / $File.Frequency / $File.Rows
    foreach ($span in $script:KmcFrameSpans) { $row[$span + '_calls'] = $File.Sum($span + '_n') / $File.Rows; $row[$span + '_us'] = $File.Sum($span + '_in') * 1e6 / $File.Frequency / $File.Rows; $row[$span + '_own_us'] = $File.Sum($span + '_ex') * 1e6 / $File.Frequency / $File.Rows }
    return [pscustomobject]$row
}

# A new file, or none: an older one is never written over, whenever it came there.
function Write-KmcFrameText([string]$Path, [string]$Text) { $bytes = (New-Object Text.UTF8Encoding($false)).GetBytes($Text); $stream = [IO.File]::Open([IO.Path]::GetFullPath($Path), [IO.FileMode]::CreateNew); try { $stream.Write($bytes, 0, $bytes.Length) } finally { $stream.Dispose() } }

# Every frame over the limit, from the very intervals that Measure-KmcFrames counts. Unity's own number for the frame stands beside it under its own name: it comes from another clock,
# read at another moment, so it may lie on the other side of the limit, and nothing is ever chosen by it. Never over an older file.
function Export-KmcLongFrames($File, [string]$Path, [double]$Limit = 33.3) {
    $each = $File.Intervals(); $collected = $File.Collected(); $known = $File.Collections() -cne 'unknown'; $frame = $File.Column('frame'); $delta = $File.Column('delta_us'); $plain = [Globalization.CultureInfo]::InvariantCulture
    $text = New-Object Text.StringBuilder; [void]$text.Append("frame,stopwatch_ms,unity_ms,gc_changed`n")
    for ($i = 0; $i -lt $File.Rows; $i++) { if ($each[$i] -gt $Limit) { [void]$text.Append($frame[$i]).Append(',').Append($each[$i].ToString('0.0000', $plain)).Append(',').Append(($delta[$i] / 1000.0).ToString('0.000', $plain)).Append(',').Append($(if (!$known) { '' } elseif ($collected[$i]) { '1' } else { '0' })).Append("`n") } }
    Write-KmcFrameText $Path $text.ToString()
}

# The three columns that the mission's comparison tools read. A collection that cannot be known stays empty. Never over an older file.
function Export-KmcFrames($File, [string]$Path) {
    $each = $File.Intervals(); $collected = $File.Collected(); $known = $File.Collections() -cne 'unknown'; $frame = $File.Column('frame'); $text = New-Object Text.StringBuilder; [void]$text.Append("frame,frame_ms,gc_changed`n")
    for ($i = 0; $i -lt $File.Rows; $i++) { [void]$text.Append($frame[$i]).Append(',').Append($each[$i].ToString('0.0000', [Globalization.CultureInfo]::InvariantCulture)).Append(',').Append($(if (!$known) { '' } elseif ($collected[$i]) { '1' } else { '0' })).Append("`n") }
    Write-KmcFrameText $Path $text.ToString()
}
