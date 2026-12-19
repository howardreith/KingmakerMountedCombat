param($Run)
# Sprint 07B, Blaze of Glory at level 15 in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). A natural 10 for the initiative keeps Foolhardy Rush
# out of every speed here.
$blaze = 'CavalierFlameBlazeBuff'; $use = 'CavalierFlameBlazeUse'
function Uses([string]$Step, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) $use }
function Speed([string]$Step, [string]$Unit, [switch]$Before) { return [int](Get-KmcPlanState $Run $Step $Unit -Before:$Before).speed }
function Lit([string]$Step) {
    $given = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${blaze}:*" }); if ($given.Count -ne 1 -or $given[0].unit -cne 'rider' -or $given[0].caster -cne 'rider') { throw "$Step did not light one Blaze." }; Assert-KmcPlanGiven $given[0] 24 "The Blaze of $Step"
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.action 'Standard' "$Step action"; Assert-KmcPlanCost $Run $Step 'rider' 0; Assert-KmcPlanEqual (Uses $Step -Before) 1 "$Step uses before"; Assert-KmcPlanEqual (Uses $Step) 0 "$Step uses after"; return $given[0]
}
# The whole attack bonus of one charge over an ordinary attack of his from the same seat, and every part of it: the stock charge's 2, the Banner's 3 at
# level 15, and what Cavalier's Charge and Blaze of Glory add.
function Charge([string]$Step, [string]$Neutral, [bool]$Mounted, [int]$Cavalier, [int]$Blazing, [bool]$Burning) {
    $s = Get-KmcPlanStrike $Run $Step; $plain = Get-KmcPlanStrike $Run $Neutral -Charge $false; Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.mounted $Mounted "$Step mounted"; $state = Get-KmcPlanState $Run $Step 'rider' -Before; Assert-KmcPlanEqual (@(Get-KmcPlanBuffs $state $blaze).Count -eq 1) $Burning "$Step under Blaze of Glory"
    $stock = @($s.roll.modifiers | Where-Object { [string]$_.s -clike 'ChargeBuff:*' }); if ($stock.Count -ne 1 -or $stock[0].v -ne 2) { throw "$Step lacks the stock charge's 2." }; Assert-KmcPlanModifier $s.roll.modifiers 'CavalierBannerEffectBuff' 3 'Morale' "The attack of $Step"
    foreach ($row in @('CavalierChargeFeature', $Cavalier), @($blaze, $Blazing)) { $own = @($s.roll.sources | Where-Object { [string]$_.s -clike "$($row[0]):*" }); if ($own.Count -ne [int]($row[1] -ne 0) -or $own.Count -and $own[0].v -ne $row[1]) { throw "$Step holds $($own.Count) bonuses of $($row[0]), not $($row[1])." } }
    foreach ($buff in 'ChargeBuff','CavalierBannerEffectBuff') { Assert-KmcPlanModifier $plain.roll.modifiers $buff 0 '' "The ordinary attack $Neutral" }; Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) (5 + $Cavalier + $Blazing) "the attack bonus of $Step over $Neutral"; return $s
}
# The run of a mounted charge, measured while the mount moved: its one pace, and the product's range at the order.
function Run([string]$Step) {
    $row = (Get-KmcPlanRow $Run $Step).result; [void](Get-KmcPlanStrike $Run $Step); $parts = @($row.run); $metres = 0.0; $seconds = 0.0; foreach ($part in $parts) { $metres += [double]$part[0]; $seconds += [double]$part[1] }
    if ($parts.Count -ne 1 -or $metres -lt 4 -or $seconds -le 0) { throw "$Step shows no run at one speed." }; foreach ($unit in 'rider') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $unit -Before) 'CavalierFlameRushBuff').Count 0 "Foolhardy Rush in $Step" }
    return [pscustomobject]@{ metres = $metres; seconds = $seconds; frames = [int]$parts[0][3]; distance = [double]$row.distance; range = [double]$row.range; speed = [int]$parts[0][2]; set = @($row.set); braking = [double]$row.braking }
}
# How far native moves a charging unit in these frames: at the speed set on it, and no faster than it can still brake before the end of its path, which is
# the target's middle (UnitMovementAgent.TickMovement; the horse brakes by 8 metres per second in a second). At 12.2 metres per second that is 9.3 m, so a
# short charge of the faster mount is slower than its speed all the way. The native runs of flame-blaze-01 follow this within 2 cm when the distance is
# that of the frame before.
function Course($Charge) {
    $top = [double]$Charge.set[1]; $gone = 0.0; $before = 0.0
    foreach ($frame in 1..$Charge.frames) { $left = [Math]::Max(0, $Charge.distance - $before); $before = $gone; $gone += [Math]::Min($top, [Math]::Sqrt(2 * $Charge.braking * $left)) * $Charge.seconds / $Charge.frames }
    return $gone
}
Case 'C07B-3 Blaze of Glory costs a standard action and the fight''s one use, gives the mount he rides 10 feet of speed and not himself, and is gone after 4 rounds' {
    Assert-KmcPlanEqual (Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'blaze' 'rider' -Before) 'Charisma') 4 'Charisma bonus'; Assert-KmcPlanEnded $Run (Lit 'blaze') 24 'Blaze of Glory'
    $mount = Speed 'blaze' 'riderMount' -Before; Assert-KmcPlanEqual ((Speed 'blaze' 'riderMount') - $mount) 10 'the mount''s speed'; Assert-KmcPlanEqual (Speed 'seen-expiry' 'riderMount') $mount 'the mount''s speed afterwards'; Assert-KmcPlanEqual (Speed 'blaze' 'rider') (Speed 'blaze' 'rider' -Before) 'his own speed'
}
Case 'C07B-3 a second use in the same fight is refused, and the next fight returns it' { Assert-KmcPlanSpent $Run 'blaze-again' $use; [void](Lit 'blaze-foot') }
Case 'C07B-3 a mounted charge has 4 over an ordinary attack beside his Banner''s 3, with Blaze of Glory and without it' { foreach ($row in @('charge-slow',$false), @('charge-terrain',$true), @('charge-clear',$true), @('charge-plain',$false)) { [void](Charge $row[0] 'neutral-mounted' $true 2 0 $row[1]) } }
Case 'C07B-3 on foot a charge has 2 over an ordinary attack beside his Banner''s 3 without it and 4 with it, and he himself has the 10 feet' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down-one').result.dismounted $true 'dismounted'; [void](Charge 'charge-foot' 'neutral-foot' $false 0 0 $false); [void](Charge 'charge-blazing' 'neutral-foot' $false 0 2 $true); Assert-KmcPlanEqual ((Speed 'blaze-foot' 'rider') - (Speed 'blaze-foot' 'rider' -Before)) 10 'his speed'
}
Case 'C07B-3 in difficult terrain a mounted charge without it has half its range and runs half as fast, and with it has all of both' {
    foreach ($row in @('charge-slow',$true), @('charge-terrain',$true), @('charge-clear',$false), @('charge-plain',$false)) { Assert-KmcPlanEqual (@((Get-KmcPlanState $Run $row[0] 'riderMount' -Before).conditions) -ccontains 'DifficultTerrain') $row[1] "$($row[0]) in difficult terrain" }
    foreach ($unit in 'spawn-one','spawn-foot') { foreach ($roll in @(Get-KmcPlanEvents $Run $unit 'init' @{ by = 'rider' })) { Assert-KmcPlanEqual (Get-KmcPlanDie $roll.d20) 10 "$unit natural die" } }
    $slow = Run 'charge-slow'; $through = Run 'charge-terrain'; $clear = Run 'charge-clear'; $plain = Run 'charge-plain'; $base = Speed 'blaze' 'riderMount' -Before
    # A combat speed covers its feet in three seconds, and a charge runs twice as fast for six.
    foreach ($row in @($slow, $base, 0.5, 'charge-slow'), @($through, ($base + 10), 1, 'charge-terrain'), @($clear, ($base + 10), 1, 'charge-clear'), @($plain, $base, 1, 'charge-plain')) { Assert-KmcPlanEqual $row[0].speed $row[1] "the speed of $($row[3])"; if ([Math]::Abs($row[0].range - $row[1] * $row[2] * 0.3048 / 3 * 6) -gt 0.02) { throw "The range of $($row[3]) was $($row[0].range) m, not that of $($row[1] * $row[2]) feet." }; if ([Math]::Abs($row[0].metres - $plain.metres) -gt 1.2) { throw "The run of $($row[3]) was another distance." } }
    foreach ($row in @($slow, ($base * 0.5), 'charge-slow'), @($through, ($base + 10), 'charge-terrain'), @($clear, ($base + 10), 'charge-clear'), @($plain, $base, 'charge-plain')) {
        # The speed that was set on the mount from the first frame of the charge to the last.
        $full = $row[1] * 0.3048 / 3 * 2; if ($row[0].set.Count -ne 2 -or [Math]::Abs($row[0].set[0] - $full) -gt 0.01 -or [Math]::Abs($row[0].set[1] - $full) -gt 0.01) { throw "The speed set for $($row[2]) was $($row[0].set -join ' to ') m/s, not $([Math]::Round($full, 2))." }
        # And its real way: what native covers at that speed in the same frames, within the way of one frame.
        $course = Course $row[0]; if ($row[0].braking -le 0 -or [Math]::Abs($row[0].metres - $course) -gt $full * $row[0].seconds / $row[0].frames) { throw "$($row[2]) ran $([Math]::Round($row[0].metres, 2)) m in $([Math]::Round($row[0].seconds, 3)) s, where its speed gives $([Math]::Round($course, 2)) m." }
    }
}
