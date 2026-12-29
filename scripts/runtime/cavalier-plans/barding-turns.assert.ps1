param($Run)
# The same three fights: a bare Horse, one in a breastplate, and one in a breastplate whose own initiative comes first.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../TurnWalkChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$fights = 'bare','breast','mount'; $bare = (Bard 'bare').after; $worn = (Bard 'breast').after
# What the ride cost the mount: the game counts a move action in seconds, so metres over that cost is the pace the ride really had.
function Pace([string]$Step) {
    $m = 0.0; foreach ($part in @(@((Get-KmcPlanRow $Run $Step).result.walks)[0])) { $m += [double]@($part)[0] }
    $cost = [double]@((Get-KmcPlanState $Run $Step 'riderMount').actions)[1] - [double]@((Get-KmcPlanState $Run $Step 'riderMount' -Before).actions)[1]
    if ($cost -le 0) { throw "$Step cost the mount nothing." }; return $m / $cost
}
function Span([string]$Fight, [string]$Kind, $Of) { foreach ($step in "hit-$Fight","own-$Fight","stop-$Fight") { Get-KmcPlanEvents $Run $step $Kind $Of } }
Case 'the ride in a turn is slowed as the sheet says' {
    Same ([int]$bare.speed - 15) $worn.speed 'the sheet'; $pace = @{}; foreach ($f in $fights) { [void](Assert-TurnWalk "walk-$f" 3); $pace[$f] = Pace "walk-$f" }
    foreach ($f in 'breast','mount') { if ([Math]::Abs($pace[$f] / $pace.bare - [double]$worn.speed / [double]$bare.speed) -gt 0.08) { throw "The pace went from $($pace.bare) to $($pace[$f]) in the $f fight." } }
    "    $([Math]::Round($pace.bare, 2)) and $([Math]::Round($pace.breast, 2)) m a second of the move action"
}
Case 'rider and mount attack as well in the suit as without' {
    foreach ($by in 'rider','riderMount') {
        $was = $null
        foreach ($f in $fights) {
            $rolls = @(Span $f 'roll' @{ by = $by; to = "t-$f" }); if ($rolls.Count -lt 1) { throw "The $by made no attack in the $f fight." }
            $best = ($rolls | ForEach-Object { [int]$_.bonus } | Measure-Object -Maximum).Maximum; if ($null -eq $was) { $was = $best }; Same $was $best "the $by's attack bonus in the $f fight"
        }
    }
}
Case 'a blow at the ridden mount is defended once' {
    foreach ($f in $fights) {
        $d = @(Get-KmcPlanEvents $Run "blow-$f" 'defense' @{ mount = 'riderMount' }); if ($d.Count -ne 1 -or $d[0].attempted -ne $true -or $d[0].negated -ne $true) { throw "The defense in the $f fight: $(ConvertTo-Json @($d) -Compress -Depth 4)." }
        $roll = @(Get-KmcPlanEvents $Run "blow-$f" 'roll' @{ to = 'riderMount' })[0]; $n = $(if ($roll.flatFooted) { 'flatFooted' } else { 'ac' }); Same $(if ($f -ceq 'bare') { $bare.$n } else { $worn.$n }) $roll.ac "the armor class met in the $f fight"
    }
}
Case 'a suit gives and takes no action, whoever comes first' {
    foreach ($unit in 'rider','riderMount') {
        foreach ($step in 'turn','again','next') { $all = @($fights | ForEach-Object { (Get-KmcPlanState $Run "$step-$_" $unit).actions -join '/' }); if (@($all | Select-Object -Unique).Count -ne 1) { throw "The $unit's actions at $step`: $($all -join ', ')." } }
        foreach ($step in 'walk','hit') { $all = @($fights | ForEach-Object { @((Get-KmcPlanState $Run "$step-$_" $unit).actions)[0] }); if (@($all | Select-Object -Unique).Count -ne 1) { throw "The $unit's standard action after $step`: $($all -join ', ')." } }
    }
    Same (Numbers $worn) (Numbers (Bard 'worn').after) 'the suit after both fights'; Same (Numbers $bare) (Numbers (Bard 'off').after) 'the bare Horse'
}
