param($Run)
# Sprint 06B after the native retraining from the Gendarme to the base Cavalier (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md).
$paw = 'CavalierPawChallengeFeature','CavalierPawWardFeature','CavalierPawFerocityFeature','CavalierPawSlayerFeature'
function Held($Sheet, [string]$Name) { return @($Sheet.features | Where-Object { [string]$_ -clike "${Name}:*" }).Count }
function Given([string]$Step) { $all = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = 'main' } | Where-Object { [string]$_.buff -clike 'CavalierPawWardFortitudeBuff:*' }); if ($all.Count -ne 1) { throw "$Step gave him $($all.Count) wards." }; return $all[0].instance }
Case 'Q09 the retraining keeps the order and its abilities, takes the Gendarme away and brings another Riding Dog' {
    $old = $Run.actors.rider.sheet; $result = (Get-KmcPlanRow $Run 'retrain').result; $new = $result.sheet; Assert-KmcPlanEqual @($old.archetypes | Where-Object { [string]$_ -clike 'CavalierGendarmeArchetype:*' }).Count 1 'the Gendarme before'; Assert-KmcPlanEqual @($new.archetypes).Count 0 'archetypes afterwards'
    foreach ($sheet in $old,$new) { Assert-KmcPlanEqual $sheet.level 15 'level'; Assert-KmcPlanEqual $sheet.cavalier 15 'class level'; Assert-KmcPlanEqual $sheet.race 'Halfling' 'race'; Assert-KmcPlanEqual (@($sheet.orders) -join ',') 'Paw' 'order'; foreach ($name in $paw) { Assert-KmcPlanEqual (Held $sheet $name) 1 $name } }
    Assert-KmcPlanEqual (Held $old 'CavalierTacticianFeature') 0 'Tactician before'; Assert-KmcPlanEqual (Held $new 'CavalierTacticianFeature') 1 'Tactician afterwards'
    $dogs = @($result.mount); if ($dogs.Count -ne 2 -or $dogs[0] -ceq $dogs[1] -or $dogs[1] -cne $Run.units.riderMount.id) { throw 'The new dog is not another one, or not the one he rides.' }
}
Case 'C06B-2 a ward of the Gendarme''s grant no longer answers after the retraining, and costs nothing' {
    # He had agreed, his initiative had come and his swift action was free: only the grant was gone. The ward itself ran on untouched.
    [void](Assert-KmcPlanWardCast $Run 'ward-old' 'Fortitude' @('rider','main')); $s = Get-KmcPlanWard $Run 'flare-old' 'main' 'Fortitude' 't-caster' 1; Assert-KmcPlanEqual $s.agreed $true 'his reaction'; Assert-KmcPlanEqual $s.ward (Given 'ward-old') 'the ward that stayed silent'
}
Case 'C06B-2 the base Cavalier''s own ward answers once the ally agrees again, at 4 more and for his immediate action' {
    [void](Assert-KmcPlanWardCast $Run 'ward-new' 'Fortitude' @('rider','riderMount','main')); Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'agree-new').result.was $false 'his reaction before he agreed again'
    $s = Get-KmcPlanWard $Run 'flare-new' 'main' 'Fortitude' 't-caster' 2; Assert-KmcPlanEqual $s.save.passed $true 'outcome'; Assert-KmcPlanEqual $s.ward (Given 'ward-new') 'the ward that answered'
}
Case 'C06B-1 the new dog has 4 dodge while it threatens the mark' { [void](Get-KmcPlanDogArmor $Run 'dog-mark' 't-mark' 't-mark' $true 4) }
Case 'C06B-4 the new dog''s tripping bite has Canine Ferocity, and the base Cavalier has Giant Slayer' {
    # The retraining leaves him without his starting kit. Only a shield keeps the longsword in one hand, where it has his Strength once.
    foreach ($step in 'bite','slay') { Assert-KmcPlanEqual (Get-KmcPlanField (Get-KmcPlanStrike $Run $step -To 't-mark' -Charge $false).weapon 'twoHanded') $false "$step longsword in two hands" }
    Assert-KmcPlanDogTrip $Run 'trip' 't-mark'; [void](Get-KmcPlanSlay $Run 'bite' 't-mark' 'Medium' $true 0); [void](Get-KmcPlanSlay $Run 'slay' 't-mark' 'Large' $true 7)
}
