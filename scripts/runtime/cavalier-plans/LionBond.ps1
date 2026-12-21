param($Run)
Case 'Q06 retrained as a Gendarme of the Lion the second has no share command and no Tactician' {
    $start = $Run.actors.second
    $choices = @($start.levels[0].choices | Where-Object { $_ -clike 'CavalierTacticianSelection=*' })
    if ($start.levels[0].nextLevel -ne 1 -or ($choices -join ',') -cne 'CavalierTacticianSelection=ShakeItOff') { throw 'Wrong initial Lion selection.' }
    foreach ($initial in $start.sheet,(Get-KmcPlanRow $Run 'retrain').result.before) {
        if ($initial.cavalier -ne 1 -or $initial.level -ne 1 -or $initial.archetypes.Count -or ($initial.orders -join ',') -cne 'Lion') { throw 'Wrong original Lion.' }
        foreach ($id in '7f5fd6c77bd7ac53d3446e43acb9f243','0067e86b72d5971a30deeedbd6229b4e','6337b37f2a7c11b4ab0831d6780bce2a','9f37dea49684ec447b506bb8cff9749b') {
            $held = @($initial.features | Where-Object { $_ -clike "*:${id}:*" })
            if ($held.Count -ne 1 -or $held[0] -cnotlike "*:${id}:1") { throw "Wrong initial Lion fact $id." }
        }
        if (@($initial.abilities | Where-Object { $_ -clike '*:f7b00160924a01a3b4abe63e91a3b2d4' }).Count -ne 1 -or
            @($initial.resources | Where-Object { $_ -cmatch ':6fcc16a6de4db5a16f804dfad3dcc7d8:[01]$' }).Count -ne 1) { throw 'Missing initial Lion Tactician ability or resource.' }
    }
    $sheet = (Get-KmcPlanRow $Run 'retrain').result.sheet; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Lion' 'order'
    if (@(@($sheet.features) + @($sheet.abilities) + @($sheet.resources) | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' -or $_ -cmatch '0067e86b72d5971a30deeedbd6229b4e|6337b37f2a7c11b4ab0831d6780bce2a|7f5fd6c77bd7ac53d3446e43acb9f243|f7b00160924a01a3b4abe63e91a3b2d4|6fcc16a6de4db5a16f804dfad3dcc7d8|0cf3203cafa7ddf3508d3142c745e265|27c39c34084ff94c462cee0fa057445f' }).Count) { throw 'He holds something of Tactician.' }; $r = (Get-KmcPlanRow $Run 'share-gendarme').result; Assert-KmcPlanEqual $r.held $false 'the share command'; Assert-KmcPlanEqual $r.acted $false 'the share'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'share-gendarme' 'buff+').Count 0 'shares given'
    $step = Get-KmcPlanRow $Run 'retrain'
    $record = $step.result
    $rider = [string]$Run.units.second.id
    $old, $new = $record.mount
    $trace = @($record.bondTrace)
    $phases = @('before','opened','filled','committed','next-frame','withdrawn','returned','settled','exit')
    if ($record.mount.Count -ne 2 -or !$old -or !$new -or $old -ceq $new -or $new -cne $Run.units.secondMount.id -or
        $record.publication.withdrawnExact -isnot [bool] -or !$record.publication.withdrawnExact -or
        $record.publication.autoLevelRestored -isnot [bool] -or !$record.publication.autoLevelRestored -or
        $trace.Count -gt 161 -or (@($trace.phase | Where-Object { $_ -cin $phases }) -join ',') -cne ($phases -join ',') -or
        $trace[0].phase -cne 'before' -or $trace[-1].phase -cne 'exit') { throw 'Incomplete Lion retraining trace.' }
    if (!(Test-KmcPlanInteger $step.f) -or !(Test-KmcPlanInteger $step.done.f)) { throw 'No Lion retraining interval.' }
    function CheckAnimal($animal, [string]$id, $number) {
        if ($animal.id -cne $id -or $animal.ref -ne $number -or $animal.type -cne '4016c7db400ab721ff125aef9e65e202' -or
            $animal.master -cne $rider -or $animal.inState -isnot [bool] -or !$animal.inState -or
            $animal.destroyed -isnot [bool] -or $animal.destroyed -or $animal.pendingDestroy -isnot [bool] -or $animal.pendingDestroy) {
            throw 'Incoherent Lion animal reference.'
        }
    }
    $last = $step.f
    foreach ($row in $trace) {
        if (!(Test-KmcPlanInteger $row.frame) -or $row.frame -lt $last -or $row.frame -gt $step.done.f -or $row.live.ref -ne $trace[0].live.ref -or
            $row.live.unit -cne $rider -or $row.old.id -cne $old -or $row.old.ref -ne $trace[0].old.ref -or
            (Get-KmcPlanField $row 'fault')) { throw 'Unbound Lion retraining sample.' }
        $last = $row.frame
        if ($row.phase -ceq 'committed') { $commitFrame = $row.frame }
        if ($row.phase -ceq 'next-frame' -and $row.frame -le $commitFrame) { throw 'No post-commit Lion frame.' }
        if ($row.phase -ceq 'withdrawn') { $withdrawn = $row.frame }
        if ($row.phase -ceq 'returned') {
            $returned = $row.target.ref
            if ($row.frame -lt $withdrawn + 2 -or $row.live.pet -cne $new -or !(Test-KmcPlanInteger $returned) -or
                $returned -le 0 -or $returned -eq $row.old.ref) { throw 'The Lion horse did not return after cleanup.' }
            CheckAnimal $row.target $new $returned
        }
        if ($row.phase -cnotin @('before','settled','exit')) { continue }
        $before = $row.phase -ceq 'before'
        $expected = if ($before) { $old } else { $new }
        $retired = if ($before) { $new } else { $old }
        $one = @($row.animals | Where-Object { !$_.destroyed -and !$_.pendingDestroy })
        $live = $row.live
        if ($row.ambiguous -isnot [bool] -or $row.mounted -isnot [bool] -or $row.controlSettled -isnot [bool] -or
            !(Test-KmcPlanInteger $row.linked) -or !(Test-KmcPlanInteger $row.currentSource) -or
            $row.animals -isnot [array] -or $live.sources -isnot [array] -or $live.claims -isnot [array] -or
            $one.Count -ne 1 -or $one[0].id -cne $expected -or $one[0].master -cne $rider -or $one[0].inState -ne $true -or
            $one[0].type -cne '4016c7db400ab721ff125aef9e65e202' -or $one[0].ref -ne $row.linked -or $live.pet -cne $expected -or
            $row.resolvedPet.ref -ne $row.linked -or $row.resolvedPet.id -cne $expected -or $row.resolvedPet.master -cne $rider -or
            $row.ambiguous -ne $false -or $live.sources.Count -ne 1 -or $live.sources[0].Count -ne 4 -or
            $live.sources[0][0] -ne $row.currentSource -or $live.sources[0][1] -cne 'b9cfcda10883b8e6a33f85f7ba829127' -or
            $live.sources[0][2] -cne $one[0].type -or $live.sources[0][3] -cne $expected -or $live.claims.Count -ne 1 -or
            ($live.claims[0] -join '/') -cne "cd7b831693c0f3947b019321c0510915/$expected" -or
            @($row.party | Where-Object { $_ -ceq $rider }).Count -ne 1 -or $rider -cnotin $row.partyOnly -or
            $expected -cin $row.partyOnly -or $retired -cin $row.partyWithPets -or
            @($row.partyWithPets | Where-Object { $_ -ceq $expected }).Count -ne 1 -or $row.mounted -ne $false -or
            $row.controlSettled -ne $true -or (@($live.controls | Sort-Object) -join ',') -cne '26151090ad4744ea96dbb7e0537a4a7f,f053faad986631688defa003cd7bda0e') {
            throw "Incoherent Lion bond at $($row.phase)."
        }
        if ($before) { $number = $row.old.ref; CheckAnimal $row.old $old $number } else { $number = $returned }
        CheckAnimal $one[0] $expected $number
        CheckAnimal $row.resolvedPet $expected $number
        if (!$before -and ($row.old.master -or $row.old.destroyed -isnot [bool] -or !$row.old.destroyed -or
            $row.old.inState -isnot [bool] -or $row.old.inState -or $row.old.controls.Count -or
            $row.old.ref -eq $row.linked -or $row.frame -lt $commitFrame + 2)) { throw 'The old Lion horse remains attached.' }
    }
    $pair = (Get-KmcPlanRow $Run 'mount-rebuilt').result.pair
    $move = Get-KmcPlanRow $Run 'ride-rebuilt'
    $ride = $move.result
    function Finite($n) { (Test-KmcPlanNumber $n) -and ![double]::IsInfinity($n) -and ![double]::IsNaN($n) }
    function Distance($a,$b) {
        foreach ($point in $a,$b) {
            if ($point -isnot [array] -or $point.Count -ne 3 -or @($point | Where-Object { !(Finite $_) }).Count) { throw 'Malformed Lion position.' }
        }
        [Math]::Sqrt([Math]::Pow($a[0]-$b[0],2) + [Math]::Pow($a[2]-$b[2],2))
    }
    foreach ($when in 'before','after') {
        foreach ($who in 'second','secondMount') {
            if (@($move.$when | Where-Object unit -ceq $who).Count -ne 1) { throw 'Missing unique mounted Lion state.' }
        }
    }
    $a = (Get-KmcPlanState $Run 'ride-rebuilt' 'second' -Before).at
    $b = (Get-KmcPlanState $Run 'ride-rebuilt' 'second').at
    $c = (Get-KmcPlanState $Run 'ride-rebuilt' 'secondMount' -Before).at
    $d = (Get-KmcPlanState $Run 'ride-rebuilt' 'secondMount').at
    $walked = 0.0; $onPath = 0
    foreach ($walk in $ride.walks) {
        if ($walk -isnot [array] -or !$walk.Count) { throw 'Missing Lion path.' }
        foreach ($part in $walk) {
            if ($part.Count -ne 5 -or !(Finite $part[0]) -or $part[0] -le 0 -or !(Finite $part[1]) -or $part[1] -lt 0 -or
                !(Test-KmcPlanInteger $part[3]) -or $part[3] -lt 1 -or !(Test-KmcPlanInteger $part[4]) -or
                $part[4] -lt 0 -or $part[4] -gt $part[3]) { throw 'Malformed Lion path.' }
            $walked += $part[0]; $onPath += $part[4]
        }
    }
    $down = (Get-KmcPlanRow $Run 'down-rebuilt').result.dismounted
    if ($pair.rider -cne $rider -or $pair.mount -cne $new -or !$pair.id -or $pair.generation -lt 1 -or
        !(Test-KmcPlanInteger $ride.orders) -or $ride.orders -lt 1 -or $ride.orders -gt 3 -or $ride.walks.Count -ne $ride.orders -or
        !(Finite $ride.gap) -or $ride.gap -lt 0 -or $ride.gap -ge 1 -or (Distance $d $ride.goal) -ge 1.01 -or
        (Distance $a $b) -lt 2 -or (Distance $c $d) -lt 2 -or (Distance $a $c) -gt 1.5 -or (Distance $b $d) -gt 1.5 -or
        $onPath -lt 1 -or $walked -lt 2 -or $down -isnot [bool] -or !$down) { throw 'No mounted movement on the replacement Lion horse.' }
}
