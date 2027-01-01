param($Run)
# A rider made small on a Bear, or in the plan barding-reducedboar on a Boar, of medium size (docs/missions/barding/SPRINT-08-COVERAGE.md): it has no saddle, and its armor must leave room for the rider all the same.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$looks = @{ light = 'Light/Leather'; medium = 'Medium/Mail'; heavy = 'Heavy/Plate' }
$suits = @{ light = '14a227093a21b7f73c8b5fe05329c937'; medium = '290dad4a3d51c1b1b7a1226f6fccf2ad'; heavy = '9ed54d2df18439da00c29efdca719e9a' }
# Written here apart from the product (BardingFits.cs): the animal, and the room a rider needs on it.
$beast = [string]$Run.plan.actors.rider.mount; $bear, $room = $(switch -CaseSensitive ($beast) { 'Bear' { 'a207eff7953731b44acf1a3fa4354c2d', 0.594 } 'Boar' { '3eb6ad60c8b9fe34fafa32e1f429ff5b', 0.6 } default { throw "Nobody wrote down the room on a $beast." } })
# One armor in the look of its class, on this animal and no other, lying on its coat; how large the Bear is, whether it has a saddle, and whether its back is open.
function Stands([string]$Id, [string]$Kind, [string]$Size, [bool]$Saddle, [bool]$Open) {
    $r = Bard $Id; $d = $r.drawn; One $d $looks[$Kind] $Id; Whom $d $Run.units.riderMount $bear $suits[$Kind] $Id; Lies $r $Id
    Same $Size $d.size "$Id, its size"; Same $Saddle $d.saddle.own "$Id, a saddle"; Same $Saddle $d.saddle.due "$Id, a saddle that is due"; $wide = $(if ($Open) { $room } else { 0.0 })
    if ([Math]::Abs([double]$d.open - $wide) -gt 0.006) { throw "$Id`: the opening on the back is $($d.open) wide, not $wide." }; foreach ($f in 'parts','renderers') { Same 1 $r.service.$f "$Id, armors in the whole game" }
}
# Both changed their size in one frame, as one pair, and every drawn frame of it was kept (RuntimeAutomationHost.ResizeBoundaries.cs): of its rows 0 is the frame, 2 and 3 are the sizes of rider and mount, 4 and 5 how large they are drawn, 6 whether its saddle is there, 7 and 8 the pair.
function Resized([string]$Id, [string[]]$From, [string[]]$To) {
    $r = Bard $Id; $rows = @($r.frames); if (Get-KmcPlanField $r 'fault') { throw "$Id was not watched to its end: $($r.fault)" }; if ($rows.Count -lt 66) { throw "$Id holds $($rows.Count) drawn frames." }
    Same "$($To -join ' on ')" "$($r.sizes.rider) on $($r.sizes.mount)" "$Id, the new sizes"; $pair = (Bard 'mount').pair; if (-not [string]$pair.id) { throw 'Nobody mounted.' }; if ($rows.Count -ge 900) { throw "$Id did not come to an end." }
    Same "$($From -join ' on ')" "$($rows[0][2]) on $($rows[0][3])" "$Id, the sizes before"; Same "$($To -join ' on ')" "$($rows[-1][2]) on $($rows[-1][3])" "$Id, the sizes at the end"
    foreach ($row in $rows) { if ([string]$row[7] -cne [string]$pair.id -or $row[8] -ne $pair.generation) { throw "$Id drew another pair or none in frame $($row[0])." } }
    # Both sizes and the saddle change in the frame of the change, and in no other; and no frame is missing.
    $at = Get-KmcPlanField $r 'changedAt'; if (-not (Test-KmcPlanInteger $at) -or $at -le $rows[0][0] -or $at -gt $rows[-1][0]) { throw "$Id does not show the frame of the change." }
    for ($i = 0; $i -lt $rows.Count; $i++) { $row = $rows[$i]; if ($i -and $row[0] -ne $rows[$i - 1][0] + 1) { throw "$Id missed the frames between $($rows[$i - 1][0]) and $($row[0])." }; $is = $(if ($row[0] -lt $at) { $From } else { $To })
        Same "$($is -join ' on ')" "$($row[2]) on $($row[3])" "$Id, the sizes in frame $($row[0])"; Same ($is[1] -ceq 'Large') $row[6] "$Id, the saddle in frame $($row[0])" }
    # These are all the frames of the step, as the trace counts them: twenty before the change, and at least forty-five after it.
    $step = Get-KmcPlanRow $Run $Id; if ($rows[0][0] - $step.f -notin 0, 1, 2 -or $step.done.f - $rows[-1][0] -notin 0, 1, 2) { throw "$Id went from frame $($step.f) to $($step.done.f), and its frames from $($rows[0][0]) to $($rows[-1][0])." }
    if (@($rows | Where-Object { $_[0] -lt $at }).Count -lt 20 -or @($rows | Where-Object { $_[0] -ge $at }).Count -le 45) { throw "$Id shows too little on one side of the change." }
    # And both bodies really grow or shrink: drawn at the old size before it, at the new one for the last forty-five frames, and in between each goes its way without a step back, both as far as one another (UnitEntityView).
    $drawn = @{ Small = 0.66; Medium = 1.0 }; $grown = @{ Medium = 1.0; Large = 1 / 0.66 }
    for ($i = 0; $i -lt $rows.Count; $i++) { $of = $(if ($rows[$i][0] -lt $at) { $From } elseif ($i -ge $rows.Count - 45) { $To } else { continue }); if (-not ([Math]::Abs([double]$rows[$i][4] - $drawn[$of[0]]) -le 0.015 -and [Math]::Abs([double]$rows[$i][5] - $grown[$of[1]]) -le 0.015)) { throw "$Id drew $($of -join ' on ') in frame $($rows[$i][0]) at $($rows[$i][4]) and $($rows[$i][5])." } }
    if ([Math]::Abs([double]$r.sizes.riderDrawn - $drawn[$From[0]]) -gt 0.015 -or [Math]::Abs([double]$r.sizes.mountDrawn - $grown[$From[1]]) -gt 0.015) { throw "$Id drew $($r.sizes.riderDrawn) and $($r.sizes.mountDrawn) before either body could move." }
    $was = 0.0, 0.0; foreach ($row in @($rows | Where-Object { $_[0] -ge $at })) {
        $way = @((([double]$row[4] - $drawn[$From[0]]) / ($drawn[$To[0]] - $drawn[$From[0]])), (([double]$row[5] - $grown[$From[1]]) / ($grown[$To[1]] - $grown[$From[1]])))
        foreach ($who in 0, 1) { if (-not ($way[$who] -ge $was[$who] - 0.01 -and $way[$who] -le 1.05)) { throw "$Id`: in frame $($row[0]) the $(('rider', 'animal')[$who]) is drawn at $($row[4 + $who]), which is not on its way." } }
        if (-not ([Math]::Abs($way[0] - $way[1]) -le 0.05)) { throw "$Id`: in frame $($row[0]) the rider and the animal are not equally far ($($row[4]) and $($row[5]))." }; $was = $way }
}
# The armor while they change: the watch goes from its own step to the look that ends it, it looked at the armor during the change itself, and what it saw then is held to what holds for a ride.
function Watched([string]$Begin, [string]$Change, [string]$End, [string]$What) {
    $f = @((Bard $End).first.frames); $b = Get-KmcPlanRow $Run $Begin; $e = Get-KmcPlanRow $Run $End; if (@($f[0])[0] -lt $b.f -or @($f[0])[0] -gt $b.done.f + 2 -or @($f[-1])[0] -gt $e.done.f -or ($f.Count -lt 900 -and @($f[-1])[0] -lt $e.f - 2)) { throw "$What`: the watch went from frame $($b.f) to $($e.done.f), and its frames from $(@($f[0])[0]) to $(@($f[-1])[0])." }
    Moves $End @('stands') $What; $rows = @((Bard $Change).frames); $at = (Bard $Change).changedAt; $still = @($rows[$rows.Count - 45])[0]
    $n = @(@(Get-KmcPlanField (Bard $End).always 'at') | Where-Object { $null -ne $_ -and $_ -ge $at -and $_ -lt $still }).Count; if ($n -lt 3) { throw "$What`: only $n looks at the armor fell into the change itself." }
}
Case "the back is closed over a $beast too small for a saddle while nobody sits there" {
    None (Bard 'bare').drawn 'bare'; Same 'Medium' (Bard 'bare').drawn.size "the $beast, its size"; Same $false (Bard 'bare').drawn.saddle.own "the bare $beast, a saddle"
    Stands 'alone-heavy' 'heavy' 'Medium' $false $false; Four 'alone-heavy'
}
Case 'a reduced rider without a saddle has room in all three kinds of armor' {
    # Nobody had ridden in this plate before: its open form is made while the rider gets on.
    if ((Bard 'before-mount').service.builds -ge (Bard 'ridden-heavy').service.builds) { throw 'The open plate was there before anybody rode, so the first frames say nothing.' }; Room-At-Once (Bard 'ridden-heavy') $room 'the first frames in the plate'
    foreach ($k in 'heavy','medium','light') { Stands "ridden-$k" $k 'Medium' $false $true; Four "ridden-$k"; Apart (Bard "ridden-$k") "ridden-$k" }
    None (Bard 'hide-heavy').drawn 'hide-heavy'; foreach ($id in 'show-heavy','watch-heavy') { Stands $id 'heavy' 'Medium' $false $true; Apart (Bard $id) $id }
    Sits (Bard 'show-heavy').seat (Bard 'hide-heavy').seat "the seat on the $beast" @((Bard 'ridden-heavy').seat, (Bard 'watch-heavy').seat); Same-Seat (Bard 'seat-heavy') (Bard 'seat-hidden') "the seat on the $beast"
}
Case "riding and striking leave that room, and the armor on the $beast" {
    foreach ($by in 'rider','riderMount') { if (-not @(Get-KmcPlanEvents $Run 'strike' 'attack' @{ by = $by; to = 't-foe' }).Count -and -not @(Get-KmcPlanEvents $Run 'own-strike' 'attack' @{ by = $by; to = 't-foe' }).Count) { throw "The $by did not strike." } }
    Stands 'after-heavy' 'heavy' 'Medium' $false $true; Apart (Bard 'after-heavy') 'after-heavy'; Moves 'after-heavy' @('moves','riderBlow','mountBlow') "the $beast under a reduced rider"
}
Case 'the room stays through a growth with its saddle and back again, and closes behind the rider' {
    Resized 'regrow' @('Small','Medium') @('Medium','Large'); Resized 'reduce-again' @('Medium','Large') @('Small','Medium')
    if (@((Bard 'reduce-again').frames)[0][0] -le @((Bard 'regrow').frames)[-1][0]) { throw 'The way back begins before the growth has ended.' }
    # The same armor all the way: had the back closed for a moment while the saddle went or came, another armor would have been put on in between.
    foreach ($id in 'grown-heavy','again-heavy') { foreach ($f in 'attachments','builds') { Same (Bard 'after-heavy').service.$f (Bard $id).service.$f "$id, $f since the fight" }; Same (Bard 'after-heavy').drawn.mesh (Bard $id).drawn.mesh "$id, the armor it wore in the fight" }
    Room-At-Once (Bard 'grown-heavy') $room 'the frames around the growth' -Riding -Across (Bard 'regrow'); Room-At-Once (Bard 'again-heavy') $room 'the frames around the way back' -Riding -Across (Bard 'reduce-again')
    Watched 'before-growth' 'regrow' 'grown-heavy' 'the armor in the growth'; Watched 'before-reduction' 'reduce-again' 'again-heavy' 'the armor on the way back'
    Stands 'grown-heavy' 'heavy' 'Large' $true $true; Stands 'again-heavy' 'heavy' 'Medium' $false $true
    foreach ($id in 'grown-heavy','again-heavy') { Four $id; Apart (Bard $id) $id }; if ($null -ne (Get-KmcPlanField (Bard 'foot-heavy') 'rider')) { throw "Somebody still sits on the $beast." }
    Stands 'foot-heavy' 'heavy' 'Medium' $false $false; Four 'foot-heavy'
}
Case 'taken off, nothing is left and nothing has piled up' {
    None (Bard 'draw-off').drawn 'draw-off'; $s = (Bard 'draw-off').service; foreach ($f in 'parts','renderers') { Same 0 $s.$f "draw-off, $f in the whole game" }; Same 0 $s.refusals 'armors refused'
    # The plate with a closed back, and each of the three with an open one.
    foreach ($f in 'fits','builds') { Same 4 $s.$f "armors made, $f" }; Same $s.fits $s.materials 'materials with no suit on'
}
