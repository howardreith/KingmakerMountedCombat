param($Run)
# The rider's place for the rules on the Horse, after 24 mountings on one spot: it is taken once, as the pair is made. Where the Horse was swinging its back just then, the
# point stayed off for the whole ride, up to 34 cm in the recorded runs, and with it what the rider threatens and sees.
$looks = @(1..24 | ForEach-Object { (Get-KmcPlanRow $Run "look-$_").result.rules })
function Get-Spread([string]$What) { $values = @($looks | ForEach-Object { [double]$_.$What }); $m = $values | Measure-Object -Minimum -Maximum; return [Math]::Round($m.Maximum - $m.Minimum, 3) }
Case "every mounting puts the rider's point at one place on the Horse" {
    foreach ($look in $looks) {
        if ($null -eq $look -or @($look.rider).Count -ne 3 -or [string]$look.seen -cnotmatch '^[01]{1440}$') { throw 'A mounting was not measured.' }
        foreach ($axis in 0..2) { if ([Math]::Abs([double]$look.mount[$axis] - [double]$looks[0].mount[$axis]) -gt 0.02 -or [Math]::Abs([double]$look.mountAfter[$axis] - [double]$look.mount[$axis]) -gt 0.02) { throw 'Not exercised: the Horse did not stand on one spot.' } }
        if ([Math]::Abs([Math]::IEEERemainder([double]$look.heading - [double]$looks[0].heading, 360)) -gt 1) { throw 'Not exercised: the Horse turned between two mountings.' }
    }
    # The declared place: the Chest's rest (1.505 high, 0.468 ahead) and the Medium rider's 0.08 under it. The row is in metres of the world, on a Horse drawn once its size.
    foreach ($look in $looks) {
        if (-not ([Math]::Abs([double]$look.scale - 1) -le 0.001)) { throw 'Not exercised: the Horse is not drawn at its own size.' }
        foreach ($axis in 0..2) { $want = @(0, 1.425, 0.468)[$axis]; if (-not ([Math]::Abs([double]$look.rider[$axis] - $want) -le 0.01)) { throw "The rider's point is at $(@($look.rider | ForEach-Object { [Math]::Round([double]$_, 3) }) -join ', '), not at 0, 1.425, 0.468." } }
    }
    $spread = Get-Spread 'ahead'
    if (-not ($spread -le 0.01)) { throw "The rider's point lies up to $spread m apart along the Horse, at $(@($looks | ForEach-Object { [Math]::Round([double]$_.ahead, 3) }) -join ', ') m." }
}
Case 'so the rider threatens equally far and sees the same places after every mounting' {
    foreach ($look in $looks) { foreach ($way in 'threatAhead','threatBehind') { if (-not ([double]$look.$way -gt 0.6 -and [double]$look.$way -lt 5.9)) { throw "$way was not found: $($look.$way)." } } }
    $first = Get-Spread 'threatAhead'; $second = Get-Spread 'threatBehind'
    if (-not ($first -le 0.02 -and $second -le 0.02)) { throw "The rider threatens up to $first m farther ahead and $second m farther behind after one mounting than after another." }
    $maps = @($looks | ForEach-Object { [string]$_.seen } | Sort-Object -Unique); if ($maps.Count -ne 1) { throw "The rider saw $($maps.Count) different sets of places from one spot." }
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
}
