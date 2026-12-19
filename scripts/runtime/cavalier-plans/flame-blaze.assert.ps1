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
    foreach ($row in @('CavalierChargeFeature', $Cavalier), @($blaze, $Blazing)) { $own = @($s.roll.sources | Where-Object { [string]$_.s -clike "$($row[0]):*" }); if ($own.Count -ne [int]($row[1] -ne 0) -or ($own.Count -and $own[0].v -ne $row[1])) { throw "$Step holds $($own.Count) bonuses of $($row[0]), not $($row[1])." } }
    foreach ($buff in 'ChargeBuff','CavalierBannerEffectBuff') { Assert-KmcPlanModifier $plain.roll.modifiers $buff 0 '' "The ordinary attack $Neutral" }; Assert-KmcPlanEqual ((Get-KmcPlanBonus $s.roll) - (Get-KmcPlanBonus $plain.roll)) (5 + $Cavalier + $Blazing) "the attack bonus of $Step over $Neutral"; return $s
}
# The run of a mounted charge, measured while the mount moved: its one pace, and the product's range at the order.
function Run([string]$Step) {
    $row = (Get-KmcPlanRow $Run $Step).result; [void](Get-KmcPlanStrike $Run $Step); $parts = @($row.run); $metres = 0.0; $seconds = 0.0; foreach ($part in $parts) { $metres += [double]$part[0]; $seconds += [double]$part[1] }
    if ($parts.Count -ne 1 -or $metres -lt 4 -or $seconds -le 0) { throw "$Step shows no run at one speed." }; foreach ($unit in 'rider') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run $Step $unit -Before) 'CavalierFlameRushBuff').Count 0 "Foolhardy Rush in $Step" }
    return [pscustomobject]@{ metres = $metres; pace = $metres / $seconds; range = [double]$row.range; speed = [int]$parts[0][2] }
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
    # The real pace of each against the plain charge's. Getting under way costs the faster ones a little.
    foreach ($row in @($slow, 0.5, 'charge-slow'), @($through, (($base + 10) / $base), 'charge-terrain'), @($clear, (($base + 10) / $base), 'charge-clear')) { $ratio = $row[0].pace / $plain.pace; if ([Math]::Abs($ratio - $row[1]) -gt 0.12 * $row[1]) { throw "$($row[2]) ran $([Math]::Round($ratio, 3)) times as fast as charge-plain, not $([Math]::Round($row[1], 3))." } }
    # And the plain one against its own speed, so that all four cannot be slow together.
    $full = $base * 0.3048 / 3 * 2; if ($plain.pace -lt 0.7 * $full -or $plain.pace -gt 1.1 * $full) { throw "charge-plain ran $([Math]::Round($plain.pace, 2)) m/s of $([Math]::Round($full, 2))." }
}
