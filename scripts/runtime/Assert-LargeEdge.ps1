param($Run, [double]$AnimalRadius)
# The strikes of a rider made Large on a Huge animal at the edge of reach (cavalier-plans/horse-rear-large, mammoth-rear-large). An order is taken up to 0.05 m beyond the
# reach, measured from the animal; the enemy is put 0.045 m beyond it straight behind (PlanBehind), so a strike without a step is the question. The animal then faces that enemy,
# and the next order finds it straight ahead at the same distance. $AnimalRadius is the radius of the Huge animal. Which way it stands is read from the look before each strike, not taken for granted.
function Get-EdgeNumber($Value, [string]$What) {
    if (-not (Test-KmcPlanNumber $Value) -or [double]::IsNaN([double]$Value) -or [double]::IsInfinity([double]$Value)) { throw "$What is no number." }
    return [double]$Value
}
function Get-EdgeApart($A, $B, [string]$What) {
    foreach ($p in $A, $B) { if (@($p).Count -ne 3) { throw "$What has no place." } }
    $x = (Get-EdgeNumber @($A)[0] $What) - (Get-EdgeNumber @($B)[0] $What); $z = (Get-EdgeNumber @($A)[2] $What) - (Get-EdgeNumber @($B)[2] $What)
    return [Math]::Sqrt($x * $x + $z * $z)
}
# $Way is 'behind' or 'ahead', $Placed the step that put the enemy where it stands.
function Assert-LargeStrike([string]$Way, [string]$Mode, [string]$Foe, [string]$Placed) {
    $step = "hit-$(if ($Way -ceq 'behind') { 'rear' } else { 'front' })-$Mode"; $look = (Get-KmcPlanRow $Run ($step -creplace '^hit', 'look')).result.rules; $row = (Get-KmcPlanRow $Run $step).result
    $was = @{}; $is = @{}; foreach ($unit in 'rider','riderMount',$Foe) { $was[$unit] = Get-KmcPlanState $Run $step $unit -Before; $is[$unit] = Get-KmcPlanState $Run $step $unit }
    foreach ($now in $was, $is) { if ([string]$now.rider.size -cne 'Large' -or [string]$now.riderMount.size -cne 'Huge') { throw "Not exercised: $step has a rider $($now.rider.size) on an animal $($now.riderMount.size)." } }
    # The enemy stands where it was put, and the distance is that of the one placement.
    $put = (Get-KmcPlanRow $Run $Placed).result.to; $apart = Get-EdgeApart $was[$Foe].at $was.riderMount.at $step
    if ((Get-EdgeApart $put $was[$Foe].at $step) -gt 0.003) { throw "Not exercised: in $step the enemy no longer stands where $Placed put it." }
    if ((Get-EdgeApart $look.mount $was.riderMount.at $step) -gt 0.003) { throw "Not exercised: in $step the animal went on after the look." }
    # The reach is the radius of both bodies with the weapon; the enemy stands beyond it, by less than the 0.05 m an order still allows.
    $beyond = $apart - $AnimalRadius - (Get-EdgeNumber $Run.units.$Foe.body "$Foe body") - (Get-EdgeNumber $look.range "$step range")
    if ($beyond -lt 0.041 -or $beyond -gt 0.049) { throw "Not exercised: in $step the enemy is $([Math]::Round($beyond, 3)) m beyond the reach." }
    $x = [double]$was[$Foe].at[0] - [double]$look.mount[0]; $z = [double]$was[$Foe].at[2] - [double]$look.mount[2]; $line = $(if ($Way -ceq 'behind') { 180 } else { 0 })
    $off = [Math]::Abs([Math]::IEEERemainder([Math]::Atan2($x, $z) * 180 / [Math]::PI - (Get-EdgeNumber $look.heading "$step heading") - $line, 360))
    if (-not ($off -le 3)) { throw "Not exercised: in $step the enemy stands $([Math]::Round($off, 1)) degrees off the line $Way." }
    # One strike of the rider's own order, from where the pair stands, and nothing walked or paid for walking.
    if ($row.attacks -ne 1 -or $row.acted -ne $true) { throw "$step made $($row.attacks) attacks." }
    $strikes = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider'; to = $Foe }); if ($strikes.Count -ne 1) { throw "$step holds $($strikes.Count) strikes of the rider at this enemy." }
    if (@($Run.events | Where-Object { $_.step -ceq $step -and $_.k -ceq 'command' -and [string]$_.unit -cin 'rider','riderMount' -and [string]$_.type -clike '*Move*' }).Count) { throw "The pair was sent walking in $step." }
    $moved = Get-EdgeApart $was.riderMount.at $is.riderMount.at $step; if ($moved -gt 0.002) { throw "The animal went $([Math]::Round($moved, 3)) m in $step." }
    foreach ($unit in 'rider','riderMount') { foreach ($now in $was, $is) { $paid = Get-EdgeNumber @($now[$unit].actions)[1] "$step move action of $unit"; if ($paid -ne 0) { throw "$step cost $unit a move action: $paid s." } } }
    Write-Output "$step enemy $([Math]::Round($apart, 3)) m $Way, $([Math]::Round($beyond, 3)) m beyond the reach, rule point $([Math]::Round((Get-EdgeNumber $look.ahead "$step point"), 3)) m ahead, no step"
}
Case 'a Large rider strikes an enemy at the edge of reach behind in real time' { Assert-LargeStrike 'behind' 'rt' 't-rt' 'rear-rt' }
Case 'the same enemy in front in real time' { Assert-LargeStrike 'ahead' 'rt' 't-rt' 'rear-rt' }
Case 'an enemy behind in a turn, without movement spent' { Assert-LargeStrike 'behind' 'tb' 't-tb' 'rear-tb' }
Case 'the same enemy in front in the next turn' {
    Assert-LargeStrike 'ahead' 'tb' 't-tb' 'rear-tb'
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $Run.finish.mounted -ne 0) { throw 'The plan did not end on foot.' }
}
