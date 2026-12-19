param($Run)
# Sprint 05B, Shield of the Liege and For the King in real time (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). An attack's armor class is
# compared with the target's own statistic of the same moment.
$king = 'CavalierLionKingBuff'
function Armor([string]$Step, [string]$By, [string]$To) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To $To -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; $state = Get-KmcPlanState $Run $Step $To -Before
    $shown = @($s.roll.acSources | Where-Object { [string]$_.s -clike 'CavalierLionLiegeFeature:*' })
    return [pscustomobject]@{ ac = [int]$s.roll.ac; own = [int]$state.stats.AC; adds = [int]$s.roll.ac - [int]$state.stats.AC; shown = $(if ($shown.Count) { [int]$shown[0].v } else { 0 }); count = $shown.Count }
}
function Liege([string]$Step, [string]$By, [string]$To, [int]$Adds) { $a = Armor $Step $By $To; Assert-KmcPlanEqual $a.adds $Adds "$Step armor class over the target's own"; Assert-KmcPlanEqual $a.shown $Adds "$Step attack log"; if ($a.count -gt 1) { throw "$Step shows the shield twice." }; return $a }
function Apart([string]$Step, [string]$By) { $at = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = $By })[0].standing; return [Math]::Sqrt([Math]::Pow($at.rider[0] - $at.owner[0], 2) + [Math]::Pow($at.rider[1] - $at.owner[1], 2)) }
function Given([string]$Step) {
    $all = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${king}:*" }); foreach ($group in @($all | Group-Object unit)) { if ($group.Count -ne 1 -or $Run.party -cnotcontains [string]$group.Name) { throw "$Step reached $($group.Name) $($group.Count) times." } }
    foreach ($row in $all) { if ($row.caster -cne 'rider' -or [double]$row.seconds -gt 6 -or [double]$row.seconds -le 5.5) { throw "$Step did not give one round." } }; return $all
}
function Uses([string]$Step, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step 'rider' -Before:$Before) 'CavalierLionKingResource' }
Case 'C05B-3 an adjacent ally has 3 more armor class and a distant one has not' {
    $near = Liege 'strike-near' 't-one' 'owner' 3; $far = Liege 'strike-far' 't-one' 'owner' 0; Assert-KmcPlanEqual ($near.ac - $far.ac) 3 'near over far'
    Assert-KmcPlanTrue ((Apart 'strike-near' 't-one') -lt 2.5 -and (Apart 'strike-far' 't-one') -gt 5) 'The ally did not stand as arranged.'
}
Case 'C05B-3 a stronger real shield keeps its own value' {
    if (@((Get-KmcPlanStrike $Run 'strike-far' -By 't-one' -To 'owner' -Charge $false).roll.acModifiers | Where-Object { $_.d -ceq 'Shield' }).Count) { throw 'The ally still carried his own shield.' }
    $bare = Armor 'strike-far' 't-one' 'owner'; $far = Liege 'strike-shield-far' 't-one' 'owner' 0; $near = Liege 'strike-shield-near' 't-one' 'owner' 0; Assert-KmcPlanTrue ($far.ac - $bare.ac -gt 3) 'The real shield is not the stronger one.'; Assert-KmcPlanEqual $near.ac $far.ac 'the shield beside the Lion'
    Assert-KmcPlanTrue ((Apart 'strike-shield-near' 't-one') -lt 2.5) 'The ally did not stand beside the Lion.'
}
Case 'C05B-3 the Lion''s mount has it and the Lion has not' { [void](Liege 'strike-lion' 't-one' 'rider' 0); [void](Liege 'strike-mount' 't-two' 'riderMount' 3) }
Case 'C05B-2 For the King adds Charisma to attack and damage for one round' {
    $all = Given 'king-one'; $c = Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run 'king-one' 'rider' -Before) 'Charisma'; Assert-KmcPlanEqual $c 4 'Charisma bonus'; $own = @($all | Where-Object { $_.unit -ceq 'main' }); if ($own.Count -ne 1) { throw 'For the King did not reach the other fighter.' }
    $s = Get-KmcPlanStrike $Run 'attack-king' -By 'main' -Charge $false; Assert-KmcPlanModifier $s.roll.modifiers $king $c 'Competence' 'The attack roll'; Assert-KmcPlanModifier $s.weapon.modifiers $king $c 'Competence' 'The damage'; Assert-KmcPlanFactor $s 1 'The hit'
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $own[0].instance }); if ($gone.Count -ne 1 -or [Math]::Abs([double]$gone[0].t - [double]$own[0].t - 6) -gt 0.5) { throw 'For the King did not last six seconds.' }
    foreach ($unit in 'rider','main') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'seen-ended' $unit) $king).Count 0 "For the King on $unit afterwards" }
    $before = (Get-KmcPlanState $Run 'king-one' 'rider' -Before).actions; $after = (Get-KmcPlanState $Run 'king-one' 'rider').actions; Assert-KmcPlanTrue ([double]$after[2] -gt [double]$before[2] -and [double]$after[0] -le [double]$before[0]) 'It did not cost a swift action alone.'
}
Case 'C05B-2 a second use in the same combat is refused' { Assert-KmcPlanEqual (Uses 'king-one' -Before) 1 'uses before'; Assert-KmcPlanEqual (Uses 'king-one') 0 'uses after'; Assert-KmcPlanEqual (Uses 'king-again' -Before) 0 'uses left'; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'king-again').result.acted $false 'the second use'; Assert-KmcPlanEqual @(Given 'king-again').Count 0 'calls of the refused use' }
Case 'C05B-2 the use returns with the next combat' {
    Assert-KmcPlanEqual (Get-KmcPlanState $Run 'seen-ended' 'rider').combat $true 'the first fight'; Assert-KmcPlanEqual (Uses 'seen-ended') 0 'uses in the first fight'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'seen-over' 'rider').combat $false 'the peace between'
    Assert-KmcPlanEqual (Uses 'king-two' -Before) 1 'uses in the second fight'; Assert-KmcPlanTrue (@(Given 'king-two').Count -gt 0) 'The second fight''s use gave nothing.'
}
