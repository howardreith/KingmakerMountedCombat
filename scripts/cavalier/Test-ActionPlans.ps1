# Dot-sourced by Test-CavalierPlan.ps1 after Test-BreadthPlans.ps1, whose helpers it uses: the two plans of the alpha's D1 played offline, then worlds
# where one cast, one toggle or one cooldown does something else (fault@step), and records altered in one way.
foreach ($name in 'actions-lion','actions-flame') {
    $breadth[$name] = New-KmcPlanSample $kmc "cav08-plan-$name-01"; Accept $breadth[$name] $name
    foreach ($variant in 'seed-1','seed-2','seed-3','saddle-short','slope','lane-45','lane-165','lane-285') { Accept (New-KmcPlanSample $kmc "cav08-plan-$name-01" $variant) "$name in the world '$variant'" }
}
# Every ability in both modes: it pays nothing, another action, a second action, or the mount pays beside its rider.
foreach ($cast in @('actions-lion','challenge-real','rider'), @('actions-lion','call-real','rider'), @('actions-lion','ward-real','second'), @('actions-lion','share-real','rider'), @('actions-lion','tactician-real','second'), @('actions-lion','king-real','rider'),
        @('actions-lion','turns-challenge','rider'), @('actions-lion','turns-call','rider'), @('actions-lion','turns-ward','second'), @('actions-lion','turns-share','rider'), @('actions-lion','turns-tactician','second'), @('actions-lion','turns-king','rider'),
        @('actions-flame','challenge-real','rider'), @('actions-flame','display-real','second'), @('actions-flame','blaze-real','rider'), @('actions-flame','glorious-real','rider'), @('actions-flame','knights-real','second'),
        @('actions-flame','turns-challenge','rider'), @('actions-flame','turns-blaze','rider'), @('actions-flame','turns-display','second'), @('actions-flame','turns-knights','second')) {
    Wide $cast[0] "spend-none@$($cast[1])" "$($cast[1]) paid 0" "$($cast[1]) costs nothing"
    Wide $cast[0] "spend-other@$($cast[1])" "$($cast[1]) changed another action, the move one of $($cast[2])" "$($cast[1]) costs a move action instead"
    Wide $cast[0] "spend-two@$($cast[1])" "$($cast[1]) changed another action, the move one of $($cast[2])" "$($cast[1]) costs a move action too"
}
Wide 'actions-flame' 'spend-none@turns-glorious' 'turns-glorious paid 0' 'the continuation costs nothing in turn-based combat'
Wide 'actions-flame' 'spend-two@triumph-real' 'triumph-real changed another action, the move one of second' 'Moment of Triumph costs the native movement of a free action'
Wide 'actions-lion' 'spend-mount@challenge-real' 'the standard one of riderMount' 'the mount pays beside its rider in real time'
Wide 'actions-lion' 'spend-mount@turns-call' 'the standard one of riderMount' 'the mount pays beside its rider in turn-based combat'
foreach ($toggle in 'trip-on','trip-off','rush-on','rush-off','agree-on','agree-off') { Wide 'actions-lion' "toggle-costs@$toggle" "$toggle was not free" "$toggle costs a swift action"; Wide 'actions-lion' "toggle-costs@turns-$toggle" "turns-$toggle was not free" "$toggle costs a swift action in turn-based combat" }
foreach ($toggle in 'daunting-on','daunting-off','turns-daunting-on','turns-daunting-off') { Wide 'actions-flame' "toggle-costs@$toggle" "$toggle was not free" "$toggle costs a swift action" }
Wide 'actions-lion' 'action-stuck@king-run' 'The action of king-real did not run with the clock' 'the swift action does not run down'
Wide 'actions-lion' 'action-early@ward-run' 'The action of ward-real did not run with the clock' 'the standard action is there again after a second'
Wide 'actions-lion' 'action-stuck@rider-four' 'the actions of rider at rider-four' 'the swift action is still spent in his next turn'
Alter 'actions-lion' 'is not one Standard action of rider' 'a call that acted as a swift action' { param($p) @($p.events | Where-Object { $_.step -ceq 'call-real' -and $_.k -ceq 'command' -and $_.phase -ceq 'act' })[0].action = 'Swift' }
Alter 'actions-lion' 'rush-on did not change its toggle' 'a toggle that was on already' { param($p) (Row $p 'rush-on').result.was = $true }
Alter 'actions-lion' 'turns-trip-on was not free for rider in a fight' 'a toggle outside combat' { param($p) (Seen $p 'turns-trip-on' 'rider' 'before').combat = $false }
Alter 'actions-lion' 'The action of king-real was not seen running down' 'a record without its last states' { param($p) foreach ($step in 'rested-three','seen-three') { $row = Row $p $step; $row.after = @($row.after | Where-Object { $_.unit -cne 'rider' }); if ($row.result.PSObject.Properties['units']) { $row.result.units = @($row.result.units | Where-Object { $_.unit -cne 'rider' }) } } ; (Row $p 'rested-three').before = @() }
