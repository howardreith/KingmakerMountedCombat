param($Run)
# Q06, Tactician of the Lion (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Who was in reach comes from the places recorded with the cast. Whether a unit holds the
# feat itself, and which instance of it, was asked of the native facts by the plan's waits; which share gave it and for how long stands in the states. The
# ally trained beforehand is the foundation's owner: the ordinary control may keep nothing, and the fixture compares it.
$share = 'CavalierTacticianShareShakeItOff'; $pool = 'CavalierTacticianResource'; $everybody = 'rider','main','owner','ownerMount','riderMount'; $reach = 9.144 + 0.5
# The feat's own instance on that unit at that step, 0 for none.
function Asked([string]$Step, [string]$Unit, [bool]$Present) {
    $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]; $row = Get-KmcPlanRow $Run $Step; $it = Get-KmcPlanField $row.result 'instance'
    if ($want.for -cne 'fact' -or $want.unit -cne $Unit -or $want.fact -cne '6337b37f2a7c11b4ab0831d6780bce2a' -or $want.present -ne $Present -or $null -eq (Get-KmcPlanField $row 'done') -or [double]$row.done.t - [double]$row.t -gt 1 -or $null -eq $it -or ([int]$it -ne 0) -ne $Present) { throw "$Step did not find at once that $Unit $(if ($Present) { 'has' } else { 'lacks' }) the feat." }; return [int]$it
}
function Same([string]$Unit, [string[]]$Steps, [string]$What) { $all = @($Steps | ForEach-Object { Asked $_ $Unit $true } | Select-Object -Unique); Assert-KmcPlanEqual $all.Count 1 "instances of the feat, $What" }
function Held([string]$Step, [string]$Unit, [string]$By) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Unit) $share $By).Count }
function Apart([string]$Step, [string]$One, [string]$Other) { $a = @((Get-KmcPlanState $Run $Step $One).at); $b = @((Get-KmcPlanState $Run $Step $Other).at); return [Math]::Sqrt([Math]::Pow($a[0] - $b[0], 2) + [Math]::Pow($a[2] - $b[2], 2)) }
# One cast: one use, and one share for each ally in reach and sight except himself, each for its whole rounds.
function Shared([string]$Step, [string]$By, [int]$Rounds, [int]$Uses) {
    $row = Get-KmcPlanRow $Run $Step; $field = @($row.result.field); Assert-KmcPlanEqual $row.result.action 'Standard' "$Step action"; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $Step $By -Before) $pool) $Uses "$Step uses before"; Assert-KmcPlanEqual (Get-KmcPlanPool (Get-KmcPlanState $Run $Step $By) $pool) ($Uses - 1) "$Step uses after"
    $live = @(Get-KmcPlanNames $Run.units | Where-Object { @($Run.party) -ccontains $_ }); if (@($live | Where-Object { $name = $_; @($field | Where-Object { $_[0] -ceq $name }).Count -ne 1 }).Count) { throw "$Step does not record where every ally stood." }
    $due = @($field | Where-Object { $_[0] -cne $By -and $_[3] -and $_[4] -and $_[5] -and [double]$_[1] -le 9.144 + [double]$_[2] } | ForEach-Object { [string]$_[0] } | Sort-Object); $all = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${share}:*" })
    Assert-KmcPlanEqual (@($all | ForEach-Object { [string]$_.unit } | Sort-Object) -join ',') ($due -join ',') "who was given the share of $Step"; foreach ($one in $all) { Assert-KmcPlanEqual $one.caster $By "the caster of $Step"; Assert-KmcPlanGiven $one (6 * $Rounds) "The share of $Step on $($one.unit)" }
    $away = @{}; foreach ($at in $field) { $away[[string]$at[0]] = [double]$at[1] }; return [pscustomobject]@{ given = $all; due = $due; away = $away }
}
function Of($Cast, [string]$Unit) { $one = @($Cast.given | Where-Object { $_.unit -ceq $Unit }); Assert-KmcPlanEqual $one.Count 1 "shares of $Unit"; return $one[0] }
Case 'Q06 his share costs one use and reaches every ally within 30 feet, the trained one at the edge and untrained horses, for 5 rounds, and not the one beyond' {
    $c = Shared 'share' 'rider' 5 2; foreach ($unit in 'owner','ownerMount','riderMount') { if ($c.due -cnotcontains $unit) { throw "$unit was not in reach." } }; if ($c.due -ccontains 'main') { throw 'The main character was in reach.' }; Assert-KmcPlanTrue ($c.away.owner -gt 7.6 -and $c.away.owner -le $reach -and $c.away.main -gt $reach -and $c.away.main -lt 13) "They stood $($c.away.owner) m and $($c.away.main) m away."
    [void](Asked 'owner-before' 'owner' $true); [void](Asked 'main-before' 'main' $false); foreach ($row in @('pet','ownerMount'), @('mount','riderMount')) { [void](Asked "$($row[0])-before" $row[1] $false); [void](Asked "$($row[0])-shared" $row[1] $true) }; Assert-KmcPlanEqual @($Run.actors.rider.sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq '6337b37f2a7c11b4ab0831d6780bce2a' }).Count 1 'his own feat'
}
Case 'Q06 who leaves the 30 feet keeps the share, and who comes in afterwards has nothing of it' {
    $c = Shared 'share' 'rider' 5 2; [void](Asked 'main-late' 'main' $false); $left = Apart 'both' 'rider' 'owner'; $came = Apart 'both' 'rider' 'main'; Assert-KmcPlanTrue ($left -gt $reach + 0.1 -and $came -lt $reach - 0.1 -and (Get-KmcPlanRow $Run 'main-enters').events -le (Get-KmcPlanRow $Run 'main-late').events) "They stood $left m and $came m from him afterwards."
    Assert-KmcPlanRunning (Get-KmcPlanState $Run 'both' 'owner') (Of $c 'owner') 'The share of the one who left'; Assert-KmcPlanEqual (Held 'both' 'main' 'rider') 0 'his share on the late ally'; Assert-KmcPlanEqual (Held 'both' 'main' 'second') 1 'the second share on him'
}
Case 'Q06 a second cavalier''s share of the same feat stands beside the first, and his one use spent he cannot share again' {
    $c = Shared 'share' 'rider' 5 2; $d = Shared 'share-second' 'second' 3 1; foreach ($row in @('pet','ownerMount'), @('mount','riderMount')) { $s = Get-KmcPlanState $Run 'both' $row[1]; Assert-KmcPlanRunning $s (Of $c $row[1]) "The first share of $($row[1])"; Assert-KmcPlanRunning $s (Of $d $row[1]) "The second share of $($row[1])"; Same $row[1] @("$($row[0])-shared","$($row[0])-both") "$($row[1]) under both shares" }
    [void](Asked 'main-second' 'main' $true); Assert-KmcPlanSpent $Run 'share-spent' $pool
}
Case 'Q06 when the shorter share ends a horse keeps the feat by the other one and the late ally loses it' {
    $c = Shared 'share' 'rider' 5 2; $d = Shared 'share-second' 'second' 3 1; foreach ($unit in 'ownerMount','riderMount','main','rider') { Assert-KmcPlanEnded $Run (Of $d $unit) 18 "The second share of $unit" }
    foreach ($row in @('pet','ownerMount'), @('mount','riderMount')) { Assert-KmcPlanRunning (Get-KmcPlanState $Run 'after-second' $row[1]) (Of $c $row[1]) "The first share of $($row[1])"; Assert-KmcPlanEqual (Held 'after-second' $row[1] 'second') 0 "the second share of $($row[1])"; [void](Asked "$($row[0])-keeps" $row[1] $true) }; [void](Asked 'main-loses' 'main' $false)
}
Case 'Q06 when the last share ends the horses lose the feat, and the trained ally and the cavalier keep their own' {
    $c = Shared 'share' 'rider' 5 2; foreach ($unit in 'ownerMount','riderMount','owner') { Assert-KmcPlanEnded $Run (Of $c $unit) 30 "The first share of $unit" }; foreach ($unit in $everybody) { Assert-KmcPlanEqual (Held 'after-both' $unit '') 0 "shares of $unit" }
    [void](Asked 'pet-loses' 'ownerMount' $false); [void](Asked 'mount-loses' 'riderMount' $false); Same 'owner' @('owner-before','owner-shared','owner-keeps','owner-still') 'the trained ally before, under and after the shares'; Same 'rider' @('rider-before','rider-keeps','rider-still') 'the cavalier before and after the shares'
}
Case 'Q06 retrained as a Gendarme of the Lion the second has no share command and no Tactician' {
    $sheet = (Get-KmcPlanRow $Run 'retrain').result.sheet; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Lion' 'order'
    if (@(@($sheet.features) + @($sheet.abilities) + @($sheet.resources) | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' }).Count) { throw 'He holds something of Tactician.' }; $r = (Get-KmcPlanRow $Run 'share-gendarme').result; Assert-KmcPlanEqual $r.held $false 'the share command'; Assert-KmcPlanEqual $r.acted $false 'the share'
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
        if ($one.Count -ne 1 -or $one[0].id -cne $expected -or $one[0].master -cne $rider -or $one[0].inState -ne $true -or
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
