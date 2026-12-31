# Two sizes changed in one frame under a seated rider (step inject with "with"; RuntimeAutomationHost.ResizeBoundaries.cs, PlanTogether): every drawn frame from
# twenty before the change to forty-five after both bodies and the saddle have settled.
# One row: 0 frame, 1 seconds since the last, 2 and 3 the sizes of rider and mount, 4 and 5 their drawn sizes, 6 saddle worn, 7 and 8 the pair, then in world metres
# along the animal's heading 9 the middle of the hip joints, 10 the top of the back under them, 11 the rider's place for the rules, and 12 how far left knee, right
# knee, left foot and right foot lie to the right of the back.
# The seat crosses between saddle and bare back in a quarter of a second, 0.34 m at most: 1.4 m/s. The animal's own model loses or gains a third of its height, the
# most of it in the first moments. The limits below are those speeds and 2 cm; a frame longer than a tenth of a second measures nothing on the way: from the change until
# half a second after it none is accepted. Before that, and later, something (most likely the test's own measuring of the whole skin) now and then holds a frame up for a quarter of a second
# (0.14 to 0.24 s, on both machines). There it is accepted up to 0.3 s if nothing moved in it: the limits are then those of no time at all, and 5 cm for a
# body that still grows.
function Get-KmcFar($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$B[0] - [double]$A[0], 2) + [Math]::Pow([double]$B[1] - [double]$A[1], 2) + [Math]::Pow([double]$B[2] - [double]$A[2], 2)) }
function Assert-KmcTogether($Run, [string]$Step, [string[]]$From, [string[]]$To, [bool]$Dressed, $Pair, [double]$Ahead) {
    $r = (Get-KmcPlanRow $Run $Step).result; $rows = @(Get-KmcPlanField $r 'frames'); $drawn = @{ Small = 0.66; Medium = 1.0 }; $grown = @{ Medium = 1.0; Large = 1 / 0.66 }
    if (Get-KmcPlanField $r 'fault') { throw "$Step was not watched to its end: $($r.fault)" }
    if ($rows.Count -lt 66 -or $rows.Count -ge 900 -or @($rows | Where-Object { @($_).Count -ne 13 -or @($_[9]).Count -ne 3 -or @($_[10]).Count -ne 3 -or @($_[11]).Count -ne 3 -or @($_[12]).Count -ne 4 }).Count) { throw "$Step holds $($rows.Count) drawn frames, or rows that are not whole." }
    $said = Get-KmcPlanField $r 'sizes'
    if ($null -eq $said -or [string]$said.rider -cne $To[0] -or [string]$said.mount -cne $To[1]) { throw "$Step did not change both sizes." }
    # Both sizes are the new ones while both bodies are still drawn at the old: neither effect had a head start.
    if (-not ([Math]::Abs([double]$said.riderDrawn - $drawn[$From[0]]) -le 0.005) -or -not ([Math]::Abs([double]$said.mountDrawn - $grown[$From[1]]) -le 0.005)) { throw "$Step changed the sizes when the bodies were already drawn $($said.riderDrawn) and $($said.mountDrawn)." }
    $change = -1; $saddle = -1; $between = 0; $since = 0.0; $held = 0
    # The place the rules use hangs on the animal: over the ground it lies as far ahead as at rest, times the animal's drawn size, in every frame and at any frame rate. Allowed
    # is what the animal's size changes in one frame or two, and a centimetre.
    $rest = @($rows[0..9] | ForEach-Object { [double]$_[11][2] / [double]$_[5] } | Sort-Object)[5]
    if (-not ([Math]::Abs($rest - $Ahead) -le 0.015)) { throw "$Step begins with the place for the rules $([Math]::Round($rest, 3)) m ahead at the animal's own size, not $Ahead m." }
    for ($i = 0; $i -lt $rows.Count; $i++) {
        $now = $rows[$i]; $new = [string]$now[2] -ceq $To[0]
        if ([string]$now[2] -cne $(if ($new) { $To[0] } else { $From[0] }) -or [string]$now[3] -cne $(if ($new) { $To[1] } else { $From[1] })) { throw "$Step drew one body with its new size and the other with its old one (frame $($now[0])): $($now[2]) on $($now[3])." }
        if ([string]$now[7] -cne [string]$Pair.id -or $now[8] -ne $Pair.generation -or [string]::IsNullOrEmpty([string]$now[7])) { throw "$Step drew another pair or none in frame $($now[0])." }
        if (-not ([double]$now[12][0] -lt 0 -and [double]$now[12][1] -gt 0 -and [double]$now[12][2] -lt 0 -and [double]$now[12][3] -gt 0)) { throw "$Step drew a leg across the back in frame $($now[0]): $(@($now[12]) -join ', ')." }
        $aside = [double]$now[11][0]; $off = [double]$now[11][2] - $rest * [double]$now[5]
        if (-not ([Math]::Abs($aside) -le 0.02 -and [Math]::Abs($off) -le 0.02)) { throw "$Step has the rider's place for the rules $([Math]::Round([double]$now[11][2], 3)) m ahead and $([Math]::Round($aside, 3)) m aside in frame $($now[0]), where the animal's drawn size puts it $([Math]::Round($rest * [double]$now[5], 3)) m ahead." }
        if ($i -eq 0) { if ($new) { throw "$Step begins after the change." }; if ($now[6] -ne (-not $Dressed)) { throw "$Step begins with the wrong saddle." }; continue }
        $was = $rows[$i - 1]; $dt = [double]$now[1]
        if ($now[0] -ne $was[0] + 1) { throw "$Step missed the frames between $($was[0]) and $($now[0])." }
        $long = $dt -gt 0.1; if (-not ($dt -gt 0 -and $dt -le 0.3) -or ($long -and $new -and ($change -lt 0 -or $since -lt 0.5))) { throw "$Step has a frame of $dt s ($($now[0])): nothing can be said of it." }
        if ($new) { $since += $dt }; if ($long) { $held++ }; $time = $(if ($long) { 0.0 } else { $dt })
        if ($new -and [string]$was[2] -cne $To[0]) { $change = $i } elseif (-not $new -and $change -ge 0) { throw "$Step went back to the old sizes in frame $($now[0])." }
        if ($now[6] -ne $was[6]) { if ($saddle -ge 0) { throw "$Step changed the saddle twice, in frames $($rows[$saddle][0]) and $($now[0])." }; $saddle = $i }
        $over = ([double]$now[9][1] - [double]$now[10][1]) - ([double]$was[9][1] - [double]$was[10][1])
        if (-not ([Math]::Abs($over) -le 0.02 + 1.6 * $time)) { throw "$Step let the rider jump $([Math]::Round($over, 3)) m over the back within one frame of $dt s ($($now[0]))." }
        foreach ($part in @(9, 'hips'), @(11, 'place for the rules')) { $far = Get-KmcFar $was[$part[0]] $now[$part[0]]; if (-not ($far -le $(if ($long) { 0.05 } else { 0.02 + 5 * $dt }))) { throw "$Step moved the rider's $($part[1]) $([Math]::Round($far, 3)) m within one frame of $dt s ($($now[0]))." } }
        for ($k = 0; $k -lt 4; $k++) { $far = [Math]::Abs([double]$now[12][$k] - [double]$was[12][$k]); if (-not ($far -le 0.03 + 3 * $time)) { throw "$Step threw a leg $([Math]::Round($far, 3)) m aside within one frame ($($now[0]))." } }
    }
    if ($change -lt 10 -or $rows[$change][0] -ne $r.changedAt) { throw "$Step does not show the frame of the change with ten before it." }
    # The case the seat was mended for: the saddle is gone, or there, in the very frame of the change.
    if ($saddle -ne $change) { throw "$Step changed the saddle $(if ($saddle -lt 0) { 'never' } else { "$($rows[$saddle][0] - $rows[$change][0]) frames after the sizes" }): the case was not exercised." }
    if ($rows.Count - $change -lt 45) { throw "$Step ends $($rows.Count - $change) frames after the change." }
    $last = $rows[-1]
    if ($last[6] -ne $Dressed -or -not ([Math]::Abs([double]$last[4] - $drawn[$To[0]]) -le 0.015) -or -not ([Math]::Abs([double]$last[5] - $grown[$To[1]]) -le 0.015)) { throw "$Step ends with bodies drawn $($last[4]) and $($last[5])." }
    # The way itself: the rider crosses it, and is seen on it.
    $high = [double]$rows[$change - 1][9][1] - [double]$rows[$change - 1][10][1]; $low = [double]$last[9][1] - [double]$last[10][1]
    if (-not (($Dressed -and $low - $high -gt 0.15) -or (-not $Dressed -and $high - $low -gt 0.15))) { throw "$Step moved the seat from $([Math]::Round($high, 3)) to $([Math]::Round($low, 3)) m over the back." }
    foreach ($now in $rows) { $share = ([double]$now[9][1] - [double]$now[10][1] - $low) / ($high - $low); if ($share -gt 0.1 -and $share -lt 0.9) { $between++ } }
    if ($between -lt 4) { throw "$Step shows the rider only $between frames between the two seats." }
    $most = 0.0; for ($i = 1; $i -lt $rows.Count; $i++) { $most = [Math]::Max($most, [Math]::Abs(([double]$rows[$i][9][1] - [double]$rows[$i][10][1]) - ([double]$rows[$i - 1][9][1] - [double]$rows[$i - 1][10][1]))) }
    Write-Host "$Step`: $($rows.Count) drawn frames without a gap, seat $([Math]::Round($high, 3)) to $([Math]::Round($low, 3)) m over the back, $between frames on the way, longest step $([Math]::Round($most, 4)) m; $held long frame(s) at rest"
}
