param($Run)
# Pounce in real time where something else of the charge meets it (scripts/runtime/MountedPounceChecks.ps1).
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
Case 'an opening charge brings the whole Pounce although the mount''s own initiative has not come up' {
    $r = (Get-KmcPlanRow $Run 'opening').result; Assert-KmcPlanEqual $r.opening $true 'opened outside combat'; Assert-KmcPlanEqual (Get-KmcPlanField $r.start 'initiative') $false 'the mount''s initiative when it moved'
    Assert-PounceCharge $Run 'opening' $PounceSmilodon $true $true
    # Still waiting for it when its strike began, and yet that strike paid like any other (the generic reader holds the payment).
    $own = Get-PounceEvent $Run 'opening' $r.alsoOrder 'start'; Assert-KmcPlanEqual $own.waiting $true 'the mount waits for its initiative at its strike'; Assert-KmcPlanEqual $own.free $true 'the exemption at the start'; Assert-KmcPlanEqual (Get-PounceEvent $Run 'opening' $r.alsoOrder 'act').free $false 'the exemption at the blow'
}
Case 'the bull rush waits for the last claw and comes once' {
    Assert-PounceCharge $Run 'rush' $PounceSmilodon $true $true
    $m = @(Get-KmcPlanEvents $Run 'rush' 'maneuver' | Where-Object { $_.by -ceq 'rider' }); $last = (Get-PounceSwings $Run 'rush' 'riderMount')[-1]
    if ($m.Count -ne 1 -or $m[0].type -cne 'BullRush' -or $m[0].to -cne 't-rush' -or $m[0].success -ne $true) { throw 'Not one bull rush.' }
    if ($m[0].n -le $last.n) { throw 'The bull rush came before the last blow of the mount.' }
    $at = @((Get-KmcPlanState $Run 'seen-rush' 't-rush').at); $pushed = [Math]::Sqrt([Math]::Pow([double]$at[0] - $m[0].before.'t-rush'[0], 2) + [Math]::Pow([double]$at[2] - $m[0].before.'t-rush'[1], 2)); if ($pushed -le 1.2) { throw "The target moved $pushed m." }
}
Case 'a staggered Smilodon bites once' { Assert-PounceCharge $Run 'staggered' 'Bite' $false $true; $p = Get-PouncePlan $Run 'staggered'; Assert-KmcPlanEqual $p.feature $true 'the feature'; Assert-KmcPlanEqual $p.staggered $true 'staggered' }
Case 'Stop after three blows ends the Pounce: nothing is made up for and nothing is given back' {
    Assert-KmcPlanEqual (Get-PouncePlan $Run 'stopped').count 5 'planned blows'; Assert-KmcPlanEqual @(Get-PounceSwings $Run 'stopped' 'riderMount').Count 3 'blows'; Assert-PounceQuiet $Run 'stopped' 'rested' 't-three'
}
Case 'when both have Pounce each makes its own full attack and pays once' {
    Assert-PounceCharge $Run 'both' $PounceSmilodon $true $true 3; Assert-KmcPlanEqual @(Assert-KmcPlanChargePaid $Run 'both').Count 3 'the blows his ability paid'
}
