param($Run)
# Sprint 06B after the native retraining from the Gendarme to the base Cavalier (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$paw = 'CavalierPawChallengeFeature','CavalierPawWardFeature','CavalierPawFerocityFeature','CavalierPawSlayerFeature'
function Held($Sheet, [string]$Name) { return @($Sheet.features | Where-Object { [string]$_ -clike "${Name}:*" }).Count }
Case 'Q09 the retraining keeps the order and its abilities, takes the Gendarme away and brings another Riding Dog' {
    $old = $Run.actors.rider.sheet; $result = (Get-KmcPlanRow $Run 'retrain').result; $new = $result.sheet; Assert-KmcPlanEqual @($old.archetypes | Where-Object { [string]$_ -clike 'CavalierGendarmeArchetype:*' }).Count 1 'the Gendarme before'; Assert-KmcPlanEqual @($new.archetypes).Count 0 'archetypes afterwards'
    foreach ($sheet in $old,$new) { Assert-KmcPlanEqual $sheet.level 15 'level'; Assert-KmcPlanEqual $sheet.cavalier 15 'class level'; Assert-KmcPlanEqual $sheet.race 'Halfling' 'race'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Paw' 'order'; foreach ($name in $paw) { Assert-KmcPlanEqual (Held $sheet $name) 1 $name } }
    Assert-KmcPlanEqual (Held $old 'CavalierTacticianFeature') 0 'Tactician before'; Assert-KmcPlanEqual (Held $new 'CavalierTacticianFeature') 1 'Tactician afterwards'
    $dogs = @($result.mount); if ($dogs.Count -ne 2 -or $dogs[0] -ceq $dogs[1] -or $dogs[1] -cne $Run.units.riderMount.id) { throw 'The new dog is not another one, or not the one he rides.' }
}
Case 'C06B-2 a ward of the Gendarme''s grant no longer answers after the retraining, and costs nothing' {
    Assert-KmcPlanWardCast $Run 'ward-old' 'Fortitude' @('rider','main') | Out-Null; $s = Get-KmcPlanWard $Run 'flare-old' 'main' 'Fortitude' 't-caster' 1; Assert-KmcPlanEqual $s.agreed $true 'his reaction'; Assert-KmcPlanEqual $s.before.actions[2] 0 'his swift action'
}
Case 'C06B-2 the base Cavalier''s own ward answers once the ally agrees again, at 4 more and for his immediate action' {
    Assert-KmcPlanWardCast $Run 'ward-new' 'Fortitude' @('rider','riderMount','main') | Out-Null; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'agree-new').result.was $false 'his reaction before he agreed again'
    $given = @(Get-KmcPlanEvents $Run 'ward-new' 'buff+' @{ unit = 'main' } | Where-Object { [string]$_.buff -clike 'CavalierPawWardFortitudeBuff:*' }); $s = Get-KmcPlanWard $Run 'flare-new' 'main' 'Fortitude' 't-caster' 2 -Wards @($given[0].instance); Assert-KmcPlanEqual $s.save.passed $true 'outcome'
}
Case 'C06B-1 the new dog has 4 dodge while it threatens the mark' {
    $s = Get-KmcPlanStrike $Run 'dog-mark' -By 't-mark' -To 'riderMount' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false 'flat-footed'; Assert-KmcPlanModifier $s.roll.acModifiers $paw[0] 4 'Dodge' 'The dog''s armor class'
    Assert-KmcPlanEqual ([int]$s.roll.ac - [int](Get-KmcPlanState $Run 'dog-mark' 'riderMount' -Before).stats.AC) 4 'the armor class over the dog''s own'; Assert-KmcPlanEqual @(Get-KmcPlanBuffs (Get-KmcPlanState $Run 'dog-mark' 't-mark' -Before) 'CavalierChallengeBuff' 'rider').Count 1 'the mark'
}
Case 'C06B-4 the new dog''s tripping bite has Canine Ferocity, and the base Cavalier has Giant Slayer' {
    $m = @(Get-KmcPlanEvents $Run 'trip' 'maneuver'); if ($m.Count -ne 1 -or $m[0].by -cne 'riderMount' -or $m[0].type -cne 'Trip') { throw 'The dog did not make one trip.' }; $c = @(Get-KmcPlanEvents $Run 'trip' 'cmb' | Where-Object { $_.parent -eq $m[0].id }); $own = @($c[0].sources | Where-Object { [string]$_.s -clike 'CavalierPawFerocityFeature:*' })
    if ($own.Count -ne 1 -or $own[0].v -ne 4 -or $m[0].success -ne $true -or (Get-KmcPlanDie $m[0].d20) + [int]$m[0].cmb - 4 -ge [int]$m[0].cmd) { throw 'The trip does not owe its success to Canine Ferocity.' }
    $medium = Get-KmcPlanStrike $Run 'bite' -Charge $false; $large = Get-KmcPlanStrike $Run 'slay' -Charge $false; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'bite' 't-mark' -Before).size 'Medium' 'the mark''s first size'; Assert-KmcPlanEqual (Get-KmcPlanState $Run 'slay' 't-mark' -Before).size 'Large' 'the mark''s later size'
    Assert-KmcPlanEqual ([int]$large.weapon.statBonus - [int]$medium.weapon.statBonus) 7 'the damage over a Medium mark'; Assert-KmcPlanFactor $large 1 'The hit on the large mark'
}
