param($Run)
# Leaving reach with a seated rider (src/KingmakerMountedCombat/Domain/MountedLeavingPolicy.cs) on the pair's own turns.
function Asked([string[]]$Steps, [string[]]$By) { return @($Steps | ForEach-Object { Get-KmcPlanEvents $Run $_ 'aoo' } | Where-Object { [string]$_.unit -cin $By }) }
# The hostile threatened the rider and the mount before the order and neither of them after it, and it kept its place.
function Left([string]$Step) {
    $result = (Get-KmcPlanRow $Run $Step).result
    if ($result.engagedBefore[0] -ne $true -or $result.engagedBefore[1] -ne $true) { throw "The hostile did not threaten both before $Step." }
    if ($result.engagedAfter[0] -ne $false -or $result.engagedAfter[1] -ne $false) { throw "The pair did not leave the hostile's reach in $Step." }
    # A hostile that still waits for its first turn threatens but may not react: no request would then say nothing.
    $foe = $result.foeBefore
    if ([string]$foe.unit -cne 't-foe' -or [string]$result.foeAfter.unit -cne 't-foe') { throw "The states in $Step are not the hostile's." }
    if ($foe.waits -ne $false -or [int]$foe.actions[3] -lt 1) { throw "The hostile could not have reacted before $Step." }
    $from = $foe.at; $to = $result.foeAfter.at
    foreach ($axis in 0..2) { if ([Math]::Abs([double]$from[$axis] - [double]$to[$axis]) -gt 0.05) { throw "The hostile moved in $Step." } }
    return $result
}
Case 'S1 the mounted five-foot step is one step and provokes for neither the mount nor its rider' {
    $result = Left 'step'; Assert-KmcPlanEqual $result.stepping $true 'the step mode'; Assert-KmcPlanEqual ([int]$result.orders) 1 'orders of the step'
    $metres = [double]$result.stepped[0]
    # 1.3 m were ordered; the game ends a path on its own grid and up to 0.5 m from the point.
    if ($metres -lt 0.9 -or $metres -gt 1.75) { throw "The step covered $metres m." }
    if ([Math]::Abs([double]$result.stepped[1] - [double]$result.stepped[2]) -gt 0.001 -or [double]$result.stepped[1] -le 0) { throw 'The pair also moved otherwise than by its step.' }
    Assert-KmcPlanEqual @(Asked @('step','end-step') @('t-foe')).Count 0 'opportunity attacks against the step'
}
Case 'S2 the ordinary ride away from the same foe provokes' {
    $result = Left 'ride'; Assert-KmcPlanEqual $result.stepping $false 'the step mode'
    $asked = @(Asked @('ride','end-ride') @('t-foe')); $against = @($asked | ForEach-Object { [string]$_.to })
    if (@($against | Where-Object { $_ -ceq 'riderMount' }).Count -ne 1 -or @($against | Where-Object { $_ -ceq 'rider' }).Count -gt 1 -or @($against | Where-Object { $_ -cnotin 'rider','riderMount' }).Count) { throw "The ride met opportunity attacks against: $($against -join ', ')." }
}
Case 'S3 the foe stands still, so neither rider nor mount gets an attack of opportunity for leaving reach' {
    Assert-KmcPlanEqual @(Asked @('step','end-step','ride','end-ride') @('rider','riderMount')).Count 0 'opportunity attacks of the pair'
}
