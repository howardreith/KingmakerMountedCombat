param($Run)
# Sprint 07B, Blaze of Glory at level 15 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$blaze = 'CavalierFlameBlazeBuff'; $use = 'CavalierFlameBlazeUse'
function Uses([string]$Step, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $use }
function Speed([string]$Step, [string]$Unit, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step $Unit -Before:$Before).speed }
function Lit([string]$Step) {
    $given = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${blaze}:*" }); if ($given.Count -ne 1 -or $given[0].unit -cne 'rider' -or $given[0].caster -cne 'rider') { throw "$Step did not light one Blaze." }; Assert-KmcPlanGiven $given[0] 24 "The Blaze of $Step"
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.action 'Standard' "$Step action"; Assert-KmcPlanTrue ([double](Get-KmcPlanState $Run $Step 'rider').actions[0] -gt 4) "$Step cost no standard action."; Assert-KmcPlanEqual (Uses $Step -Before) 1 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step) 0 "$Step uses after"; return $given[0]
}
# One charge attack: the stock 2, what Cavalier's Charge and Blaze of Glory added beside it, and the whole attack bonus.
function Charge([string]$Step, [bool]$Mounted, [int]$Cavalier, [int]$Blazing, [bool]$Burning) {
    $s = Get-KmcPlanStrike $Run $Step; Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.mounted $Mounted "$Step mounted"; Assert-KmcPlanEqual (@(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step 'rider') $blaze).Count -eq 1) $Burning "$Step under Blaze of Glory"
    $stock = @($s.roll.modifiers | Where-Object { [string]$_.s -clike 'ChargeBuff:*' }); if ($stock.Count -ne 1 -or $stock[0].v -ne 2) { throw "$Step lacks the stock charge's 2." }
    foreach ($row in @('CavalierChargeFeature', $Cavalier), @($blaze, $Blazing)) { $own = @($s.roll.sources | Where-Object { [string]$_.s -clike "$($row[0]):*" }); if ($own.Count -ne [int]($row[1] -ne 0) -or $own.Count -and $own[0].v -ne $row[1]) { throw "$Step holds $($own.Count) bonuses of $($row[0]), not $($row[1])." } }
    return $s
}
# From the start of the mounted charge's own command to its blow, and the metres between the two at the order.
function Dash([string]$Step) { $s = Get-KmcPlanStrike $Run $Step; $start = @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = 'rider'; phase = 'start' } | Where-Object { $_.command -eq $s.attack.order }); if ($start.Count -ne 1) { throw "$Step shows no start of its charge." }; $row = (Get-KmcPlanRow $Run $Step).result; return [pscustomobject]@{ seconds = [double]$s.attack.t - [double]$start[0].t; metres = [double]$row.distance; range = [double]$row.range } }
Case 'C07B-3 Blaze of Glory costs a standard action and the fight''s one use, gives the mount he rides 10 feet of speed and not himself, and is gone after 4 rounds' {
    Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'blaze' 'rider' -Before) 'Charisma') 4 'Charisma bonus'; Assert-KmcPlanEnded $Run (Lit 'blaze') 24 'Blaze of Glory'
    $mount = Speed 'blaze' 'riderMount' -Before; Assert-KmcPlanEqual ((Speed 'blaze' 'riderMount') - $mount) 10 'the mount''s speed'; Assert-KmcPlanEqual (Speed 'seen-expiry' 'riderMount') $mount 'the mount''s speed afterwards'
    Assert-KmcPlanEqual (Speed 'blaze' 'rider') (Speed 'blaze' 'rider' -Before) 'his own speed'
}
Case 'C07B-3 a second use in the same fight is refused, and the next fight returns it' { Assert-KmcPlanSpent $Run 'blaze-again' $use; [void](Lit 'blaze-foot') }
Case 'C07B-3 a mounted charge keeps its 4 to the attack with Blaze of Glory and without it' {
    $plain = Charge 'charge-plain' $true 2 0 $false; foreach ($step in 'charge-terrain','charge-clear') { $s = Charge $step $true 2 0 $true; Assert-KmcPlanEqual (Get-KmcPlanBonus $s.roll) (Get-KmcPlanBonus $plain.roll) "the attack bonus of $step" }
}
Case 'C07B-3 on foot a charge attack has 2 without it and 4 with it, and he himself has the 10 feet' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-one').result.dismounted $true 'dismounted'; $plain = Charge 'charge-foot' $false 0 0 $false; $s = Charge 'charge-blazing' $false 0 2 $true; Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) 2 'the attack bonus with Blaze of Glory'
    Assert-KmcPlanEqual ((Speed 'blaze-foot' 'rider') - (Speed 'blaze-foot' 'rider' -Before)) 10 'his speed'
}
Case 'C07B-3 in difficult terrain a mounted charge without it has half its range and pace, and with it all of both' {
    $rough = { param($Step) @((Get-KmcPlanState $Run $Step 'riderMount' -Before).conditions) -ccontains 'DifficultTerrain' }; foreach ($row in @('charge-slow',$true), @('charge-terrain',$true), @('charge-clear',$false), @('charge-plain',$false)) { Assert-KmcPlanEqual (& $rough $row[0]) $row[1] "$($row[0]) in difficult terrain" }
    # A combat speed covers its feet in three seconds, and a charge runs twice as fast for six.
    $slow = Dash 'charge-slow'; $through = Dash 'charge-terrain'; $clear = Dash 'charge-clear'; $plain = Dash 'charge-plain'; $base = Speed 'charge-plain' 'riderMount' -Before; $reach = { param($Feet) $Feet * 0.3048 / 3 * 6 }
    foreach ($row in @($slow, ($base / 2), 'charge-slow'), @($through, ($base + 10), 'charge-terrain'), @($clear, ($base + 10), 'charge-clear'), @($plain, $base, 'charge-plain')) { if ([Math]::Abs($row[0].range - (& $reach $row[1])) -gt 0.02) { throw "The range of $($row[2]) was $($row[0].range) m, not that of $($row[1]) feet." } }
    foreach ($one in $slow, $through, $clear, $plain) { if ([Math]::Abs($one.metres - $plain.metres) -gt 1.2) { throw 'The charges were not over one distance.' } }
    Assert-KmcPlanTrue ($slow.seconds -gt 1.4 * $through.seconds) "Without it the charge took $($slow.seconds) s, with it $($through.seconds) s."; Assert-KmcPlanTrue ([Math]::Abs($through.seconds - $clear.seconds) -lt 0.25 * $clear.seconds) "In the terrain it took $($through.seconds) s, beside it $($clear.seconds) s."
}
