param($Run)
# Q06, Tactician of the Lion (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). Who was in reach comes from the places recorded with the cast. Whether a unit holds the
# feat itself was asked of the native facts by the plan's waits; which share gave it and for how long stands in the states.
$share = 'CavalierTacticianShareShakeItOff'; $pool = 'CavalierTacticianResource'; $everybody = 'rider','main','owner','ownerMount','riderMount'
function Asked([string]$Step, [string]$Unit, [bool]$Present) {
    $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]; $row = Get-KmcPlanRow $Run $Step
    if ($want.for -cne 'fact' -or $want.unit -cne $Unit -or $want.fact -cne '6337b37f2a7c11b4ab0831d6780bce2a' -or $want.present -ne $Present -or $null -eq (Get-KmcPlanField $row 'done') -or [double]$row.done.t - [double]$row.t -gt 1) { throw "$Step did not find at once that $Unit $(if ($Present) { 'has' } else { 'lacks' }) the feat." }
}
function Held([string]$Step, [string]$Unit, [string]$By) { return @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $Unit) $share $By).Count }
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
    $c = Shared 'share' 'rider' 5 2; foreach ($unit in 'main','ownerMount','riderMount') { if ($c.due -cnotcontains $unit) { throw "$unit was not in reach." } }; if ($c.due -ccontains 'owner') { throw 'The owner was in reach.' }; Assert-KmcPlanTrue ($c.away.main -gt 7.6 -and $c.away.main -le 9.644 -and $c.away.owner -gt 9.644 -and $c.away.owner -lt 13) "They stood $($c.away.main) m and $($c.away.owner) m away."
    Asked 'main-before' 'main' $true; Asked 'pet-before' 'ownerMount' $false; Asked 'pet-shared' 'ownerMount' $true; Assert-KmcPlanEqual @($Run.actors.rider.sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq '6337b37f2a7c11b4ab0831d6780bce2a' }).Count 1 'his own feat'
}
Case 'Q06 who leaves the 30 feet keeps the share, and who comes in afterwards has nothing of it' {
    $c = Shared 'share' 'rider' 5 2; Asked 'owner-late' 'owner' $false; $at = @((Get-KmcPlanState $Run 'both' 'main').at); $from = @((Get-KmcPlanState $Run 'both' 'rider').at); Assert-KmcPlanTrue ([Math]::Sqrt([Math]::Pow($at[0] - $from[0], 2) + [Math]::Pow($at[2] - $from[2], 2)) -gt 9.7) 'The trained ally had not left.'
    Assert-KmcPlanRunning (Get-KmcPlanState $Run 'both' 'main') (Of $c 'main') 'The share of the one who left'; Assert-KmcPlanEqual (Held 'both' 'owner' 'rider') 0 'his share on the late ally'; Assert-KmcPlanEqual (Held 'both' 'owner' 'second') 1 'the second share on him'
}
Case 'Q06 a second cavalier''s share of the same feat stands beside the first, and his one use spent he cannot share again' {
    $c = Shared 'share' 'rider' 5 2; $d = Shared 'share-second' 'second' 3 1; foreach ($unit in 'ownerMount','riderMount') { $s = Get-KmcPlanState $Run 'both' $unit; Assert-KmcPlanRunning $s (Of $c $unit) "The first share of $unit"; Assert-KmcPlanRunning $s (Of $d $unit) "The second share of $unit" }; Asked 'owner-second' 'owner' $true
    Assert-KmcPlanSpent $Run 'share-spent' $pool
}
Case 'Q06 when the shorter share ends a horse keeps the feat by the other one and the late ally loses it' {
    $c = Shared 'share' 'rider' 5 2; $d = Shared 'share-second' 'second' 3 1; foreach ($unit in 'ownerMount','owner','rider') { Assert-KmcPlanEnded $Run (Of $d $unit) 18 "The second share of $unit" }; Assert-KmcPlanRunning (Get-KmcPlanState $Run 'after-second' 'ownerMount') (Of $c 'ownerMount') 'The first share of the horse'
    Assert-KmcPlanEqual (Held 'after-second' 'ownerMount' 'second') 0 'the second share of the horse'; Asked 'pet-keeps' 'ownerMount' $true; Asked 'owner-loses' 'owner' $false; Asked 'rider-keeps' 'rider' $true
}
Case 'Q06 when the last share ends the horses lose the feat, and the trained ally and the cavalier keep their own' {
    $c = Shared 'share' 'rider' 5 2; foreach ($unit in 'ownerMount','riderMount','main') { Assert-KmcPlanEnded $Run (Of $c $unit) 30 "The first share of $unit" }; foreach ($unit in $everybody) { Assert-KmcPlanEqual (Held 'after-both' $unit '') 0 "shares of $unit" }
    Asked 'pet-loses' 'ownerMount' $false; Asked 'mount-loses' 'riderMount' $false; Asked 'main-keeps' 'main' $true; Asked 'rider-still' 'rider' $true
}
Case 'Q06 retrained as a Gendarme of the Lion the second has no share command and no Tactician' {
    $sheet = (Get-KmcPlanRow $Run 'retrain').result.sheet; Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') '25d03c8015ffc2c5485ec5a7251a176b' 'archetype'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Lion' 'order'
    if (@(@($sheet.features) + @($sheet.abilities) + @($sheet.resources) | Where-Object { [string]$_ -clike 'Cavalier*Tactician*' }).Count) { throw 'He holds something of Tactician.' }; $r = (Get-KmcPlanRow $Run 'share-gendarme').result; Assert-KmcPlanEqual $r.held $false 'the share command'; Assert-KmcPlanEqual $r.acted $false 'the share'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run 'share-gendarme' 'buff+').Count 0 'shares given'
}
