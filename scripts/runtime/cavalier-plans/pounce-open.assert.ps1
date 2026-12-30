param($Run)
# Pounce in real time where something else of the charge meets it (scripts/runtime/MountedPounceChecks.ps1).
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
Case 'an opening charge brings the whole Pounce although the mount''s own initiative has not come up' {
    $r = (Get-KmcPlanRow $Run 'opening').result; Assert-KmcPlanEqual $r.opening $true 'opened outside combat'; Assert-KmcPlanEqual (Get-KmcPlanField $r.start 'initiative') $false 'the mount''s initiative when it moved'
    Assert-PounceCharge $Run 'opening' $PounceSmilodon $true $true
}
Case 'the bull rush waits for the last claw and comes once' {
    Assert-PounceCharge $Run 'rush' $PounceSmilodon $true $true
    $m = @(Get-KmcPlanEvents $Run 'rush' 'maneuver' | Where-Object { $_.by -ceq 'rider' }); $last = (Get-PounceSwings $Run 'rush' 'riderMount')[-1]
    if ($m.Count -ne 1 -or $m[0].type -cne 'BullRush' -or $m[0].to -cne 't-rush' -or $m[0].success -ne $true) { throw 'Not one bull rush.' }
    if ($m[0].n -le $last.n) { throw 'The bull rush came before the last blow of the mount.' }
    $at = @((Get-KmcPlanState $Run 'seen-rush' 't-rush').at); $pushed = [Math]::Sqrt([Math]::Pow([double]$at[0] - $m[0].before.'t-rush'[0], 2) + [Math]::Pow([double]$at[2] - $m[0].before.'t-rush'[1], 2)); if ($pushed -le 1.2) { throw "The target moved $pushed m." }
}
Case 'a staggered Smilodon bites once' { Assert-PounceCharge $Run 'staggered' 'Bite' $false $true; $p = Get-PouncePlan $Run 'staggered'; Assert-KmcPlanEqual $p.feature $true 'the feature'; Assert-KmcPlanEqual $p.staggered $true 'staggered' }
Case 'Stop after two blows ends the Pounce: nothing is made up for and nothing is given back' {
    Assert-KmcPlanEqual (Get-PouncePlan $Run 'stopped').count 5 'planned blows'
    if (@($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -cin 'stopped','rest-2' -and $_.by -ceq 'riderMount' -and -not $_.opportunity }).Count -ge 5) { throw 'The lost blows were made up for.' }
    $act = @(Get-KmcPlanEvents $Run 'stopped' 'command' @{ phase = 'act' } | Where-Object { $_.command -eq (Get-KmcPlanRow $Run 'stopped').result.alsoOrder })[0]; $state = Get-KmcPlanState $Run 'stopped' 'riderMount'
    if ([Math]::Abs([double]$state.actions[0] - [Math]::Max(0.0, [double]@($act.paid)[0] - ([double]$state.t - [double]$act.t))) -gt 0.2) { throw "After Stop the mount has $($state.actions[0]) s to wait of the $(@($act.paid)[0]) s it paid at $($act.t)." }
}
Case 'when both have Pounce each makes its own full attack and pays once' {
    Assert-PounceCharge $Run 'both' $PounceSmilodon $true $true 3; if (@(Assert-KmcPlanChargePaid $Run 'both' | Where-Object { $_.full -ne $true -or $_.count -ne 3 }).Count) { throw 'The rider''s own Pounce is not his full attack.' }
}
