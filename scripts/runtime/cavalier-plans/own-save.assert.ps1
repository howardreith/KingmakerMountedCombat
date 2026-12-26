param($Run)
# Sprint 08, what a player owns over a save (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md). The save itself, its Manual and the two records
# around it are judged by Assert-KmcOwnSaveStep for every plan that holds one; here is what they have to contain, and the ends after it.
$king = 'CavalierLionKingResource'; $uses = 'CavalierChallengeResource'; $share = 'CavalierTacticianShareShakeItOff'; $call = 'CavalierLionCallBuff'; $ward = 'CavalierPawWardWillBuff'; $toggle = 'CavalierPawWardReactionToggle'
$everyone = 'rider','riderMount','second','secondMount','main','owner','ownerMount'
$called = @(Get-KmcPlanEvents $Run 'call' 'buff+' | Where-Object { [string]$_.buff -clike "${call}:*" } | ForEach-Object { [string]$_.unit })
$warded = @(Get-KmcPlanEvents $Run 'ward' 'buff+' | Where-Object { [string]$_.buff -clike "${ward}:*" } | ForEach-Object { [string]$_.unit })
function Pool([string]$Step, [string]$Unit, [string]$Name, [switch]$Before) { return Get-KmcPlanPool (Get-KmcPlanState $Run $Step $Unit -Before:$Before) $Name }
function Given([string]$Step, [string]$Buff) { return @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }) }
# One unit in the record the save was written from, by the plan's own name for it.
function Saved([string]$Name) { $id = [string]$Run.units.$Name.id; return @((Get-KmcPlanRow $Run 'save').result.atSave.units | Where-Object { $_.id -ceq $id })[0] }
Case 'Q11 the fight spends For the King and a Challenge, and For the King is full again when it has ended' {
    Assert-KmcPlanEqual $Run.actors.rider.sheet.level 15 'level'; Assert-KmcPlanEqual $Run.actors.second.sheet.level 8 'the Paw''s level'
    Assert-KmcPlanEqual (Pool 'king' 'rider' $king -Before) 1 'For the King before'; Assert-KmcPlanEqual (Pool 'king' 'rider' $king) 0 'For the King in the fight'
    Assert-KmcPlanEqual (Pool 'challenge' 'rider' $uses -Before) 5 'challenges after the rest'; Assert-KmcPlanEqual (Pool 'challenge' 'rider' $uses) 4 'challenges after one'
    Assert-KmcPlanEqual (Pool 'seen-peace' 'rider' $king) 1 'For the King after the fight'; Assert-KmcPlanEqual (Pool 'seen-peace' 'rider' $uses) 4 'challenges after the fight'
}
Case 'Q11 the mounted Lion''s share and call and the Paw''s ward reach everyone near once, each for its own time' {
    [void](Assert-KmcPlanReached $Run 'call' $call 60 90 @('second','main','rider','riderMount')); [void](Assert-KmcPlanReached $Run 'ward' $ward 30 60 @('second','main','rider','riderMount'))
    $given = @(Given 'share' $share); foreach ($row in $given) { if ($row.caster -cne 'rider') { throw 'The share is another''s.' }; Assert-KmcPlanGiven $row 60 "the share of $($row.unit)" }
    $names = @($given | ForEach-Object { [string]$_.unit }); if (@($names | Select-Object -Unique).Count -ne $names.Count -or @('riderMount','second','main' | Where-Object { $names -cnotcontains $_ }).Count -or @($names | Where-Object { $Run.party -cnotcontains $_ }).Count) { throw "The share reached $($names -join ','); $(@('riderMount','second','main' | Where-Object { $names -cnotcontains $_ } | ForEach-Object { "$_`: $(Get-KmcPlanSight $Run 'share' $_)" }) -join '; ')." }
    Assert-KmcPlanEqual (Pool 'share' 'rider' 'CavalierTacticianResource' -Before) 4 'Tactician uses before'; Assert-KmcPlanEqual (Pool 'share' 'rider' 'CavalierTacticianResource') 3 'Tactician uses after'
    Assert-KmcPlanEqual (Pool 'ward' 'second' 'CavalierPawWardWillResource' -Before) 1 'wards before'; Assert-KmcPlanEqual (Pool 'ward' 'second' 'CavalierPawWardWillResource') 0 'wards after'
}
Case 'Q11 one ally has agreed to the ward''s reaction, the others have not' {
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'agree').result.was $false 'the reaction before he agreed'
    foreach ($name in $everyone) { $on = @((Get-KmcPlanState $Run 'seen-save' $name).toggles | Where-Object { [string]$_ -clike "${toggle}:*" }).Count; Assert-KmcPlanEqual $on ([int]($name -ceq 'main')) "the reaction of $name" }
}
Case 'Q11 the save keeps the uses, the choices, the effects and the pair as they stand, and changes none of them' {
    foreach ($want in @('rider',$king,1), @('rider',$uses,4), @('rider','CavalierTacticianResource',3), @('second','CavalierPawWardWillResource',0), @('second','CavalierPawWardFortitudeResource',1), @('second','CavalierPawWardReflexResource',1)) {
        $row = @((Saved $want[0]).pools | Where-Object { [string]$_[0] -clike "$($want[1]):*" }); if ($row.Count -ne 1) { throw "The save shows $($row.Count) pools $($want[1])." }; Assert-KmcPlanEqual $row[0][1] $want[2] "$($want[1]) in the save" }
    foreach ($name in $everyone) {
        $a = Get-KmcPlanState $Run 'seen-save' $name; $b = Get-KmcPlanState $Run 'seen-saved' $name; $row = Saved $name
        foreach ($pair in @($call,'rider'), @($ward,'second')) {
            if (($pair[0] -ceq $ward -and $warded -cnotcontains $name) -or ($pair[0] -ceq $call -and $called -cnotcontains $name)) { continue }
            $one = @($row.buffs | Where-Object { [string]$_[0] -clike "$($pair[0]):*" }); if ($one.Count -ne 1 -or $one[0][1] -cne [string]$Run.units.($pair[1]).id) { throw "The save shows $($one.Count) effects $($pair[0]) on $name." }
            if ([Math]::Abs([double]$one[0][4] - [double]@(Get-KmcPlanBuffs $a $pair[0])[0].end) -gt 0.001) { throw "The save shows another end of $($pair[0]) on $name." } }
        $choice = @($row.toggles | Where-Object { [string]$_[0] -clike "${toggle}:*" }); if ($choice.Count -ne [int]($warded -ccontains $name)) { throw "The save shows $($choice.Count) reactions of $name." }; if ($choice.Count) { Assert-KmcPlanEqual $choice[0][1] ($name -ceq 'main') "the saved reaction of $name" }
        foreach ($field in 'resources','toggles') { if ((@($a.$field | ForEach-Object { @($_) -join '=' } | Sort-Object) -join ';') -cne (@($b.$field | ForEach-Object { @($_) -join '=' } | Sort-Object) -join ';')) { throw "The save changed the $field of $name." } }
        if ((@($a.buffs | ForEach-Object { "$($_.instance)/$($_.end)" } | Sort-Object) -join ';') -cne (@($b.buffs | ForEach-Object { "$($_.instance)/$($_.end)" } | Sort-Object) -join ';')) { throw "The save changed an effect of $name." }
    }
}
Case 'Q11 every effect goes on after the save and ends at its own time, the reaction with its ward' {
    $saved = [double](Get-KmcPlanRow $Run 'save').done.t
    foreach ($row in @('share',$share,60), @('call',$call,90), @('ward',$ward,60)) { $all = @(Given $row[0] $row[1]); if ($all.Count -eq 0) { throw "No $($row[1])." }; foreach ($given in $all) { if ([double]$given.end -le $saved) { throw "$($row[1]) on $($given.unit) had ended before the save." }; Assert-KmcPlanEnded $Run $given $row[2] "$($row[1]) on $($given.unit)" } }
    foreach ($name in $everyone) { $state = Get-KmcPlanState $Run 'seen-end' $name; foreach ($buff in $share,$call,$ward,'CavalierPawReactionBuff') { Assert-KmcPlanEqual @(Get-KmcPlanBuffs $state $buff).Count 0 "$buff of $name at the end" }; Assert-KmcPlanEqual @($state.toggles | Where-Object { [string]$_ -clike "${toggle}:*" }).Count 0 "the reaction of $name at the end" }
}
