param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
$curse = 'caae9592917719a41b601b678a8e6ddf'; $tired = 'e6f2fc5d73d88064583cb828801212f4'; $carries = 'd97e60ae53bb37742beb787678cb9552'
# Which of the plan's three ailments one look shows: the whole answer, so that one too many counts like one missing.
function Assert-RecoveryAils($Life, [string[]]$Want, [string]$What) {
    $list = $Life.PSObject.Properties['buffs']; if ($null -eq $list -or $list.Value -isnot [array]) { throw "$What has no list of what it carries." }
    $has = @($curse, $tired, $carries | Where-Object { @(Get-KmcPlanField $Life 'buffs') -ccontains $_ }); $names = @{ $curse = 'the curse'; $tired = 'fatigue'; $carries = 'the carried disease' }
    if (($has -join ',') -cne (@($curse, $tired, $carries | Where-Object { $Want -ccontains $_ }) -join ',')) { throw "$What has $(if ($has.Count) { @($has | ForEach-Object { $names[$_] }) -join ', ' } else { 'none of the ailments' }), not $(if ($Want.Count) { @($Want | ForEach-Object { $names[$_] }) -join ', ' } else { 'none of the ailments' })." }
}
Case "the Horse and the Dog die by the hostile's blows with the same ailments" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($pair in @('blow','riderMount','4016c7db400ab721ff125aef9e65e202'), @('blow-second','secondMount','918939943bf32ba4a95470ea696c2ba5')) {
        $alive = Get-RecoverySeen $Run 'alive' $pair[1]; Assert-KmcPlanEqual $alive.blueprint $pair[2] $pair[1]; Assert-RecoveryAils $alive @($curse, $tired, $carries) "$($pair[1]) before its death"
        Assert-RecoveryDeath $Run $pair[0] $pair[1] 't-foe'; $lies = Get-RecoverySeen $Run 'lying' $pair[1]; Assert-RecoveryLying $lies "$($pair[1]) before the rest"; Assert-RecoveryAils $lies @($carries) "$($pair[1]) in death"; $b = (Get-KmcPlanRow $Run $pair[0]).result; foreach ($l in @(@($b.hurt.($pair[1]), 'in the wound'), @($b.killed, 'as it died'), @($b.left.($pair[1]), 'after the blow'))) { Assert-RecoveryAils $l[0] @($carries) "$($pair[1]) $($l[1])" }
        Assert-RecoveryLying (Get-RecoverySeen $Run 'asked' $pair[1]) "$($pair[1]) after the questions"
    }
}
Case 'Raise Dead and Resurrection take the halfling and neither companion' {
    foreach ($step in 'raise-dead','resurrection') { if ((Get-KmcPlanRow $Run $step).result.injected -ne $true) { throw "$step was not given." } }
    foreach ($step in 'ask-raise','ask-resurrection') {
        Assert-RecoveryAsked $Run $step @('rider','second') @('riderMount','secondMount')
        $said = @((Get-KmcPlanRow $Run $step).result.targets | ForEach-Object { if (@($_).Count -ne 3 -or @($_)[2] -isnot [bool]) { throw "$step has no answer of the game." }; "$(@($_)[0])=$(@($_)[2])" }) -join ' '
        if ($said -cne 'rider=False second=True riderMount=False secondMount=False') { throw "${step}: $said." }
    }
}
Case 'the camp is one full rest that brings back the dead alone' {
    [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount'))   # This holds every attempt and every revival against the two dead.
}
Case 'the Horse comes back with what the stock Dog comes back with' {
    $r = (Get-KmcPlanRow $Run 'camp').result
    foreach ($unit in 'secondMount','riderMount') {
        Assert-RecoveryBack $Run 'camp' $unit; Assert-RecoveryAsBefore $Run 'alive' 'woke' $unit
        Assert-RecoveryAils (Get-RecoveryLife $r.before $unit "$unit as the camp began") @($carries) "$unit as the camp began"
        foreach ($look in 'evening','after','later') { Assert-RecoveryAils (Get-RecoveryLife $r.$look $unit "$unit ($look)") @($carries) "$unit ($look)" }
        foreach ($look in 'woke','end') { Assert-RecoveryAils (Get-RecoverySeen $Run $look $unit) @($carries) "$unit ($look)" }
    }
}
# The game's rest takes negative effects from every animal companion, whatever the difficulty, and from a person only with the option for it, which is off here
# (UnitRestExtension.CanHealNegativeEffects).
Case 'the living lose their fatigue, the animal its curse too and the person not' {
    $r = (Get-KmcPlanRow $Run 'camp').result; $rule = Get-KmcPlanField (Get-KmcPlanField $r 'difficulty') 'removeNegativeEffectsOnRest'
    if ($rule -isnot [bool] -or $rule) { throw "The camp began with the option that a rest frees people of negative effects, or does not say ('$rule')." }
    foreach ($unit in 'ownerMount','main') {
        Assert-RecoveryAils (Get-RecoveryLife $r.before $unit "$unit as the camp began") @($curse, $tired) "$unit as the camp began"
        $keeps = @($(if ($unit -ceq 'main') { $curse }))
        Assert-RecoveryAils (Get-RecoverySeen $Run 'lying' $unit) @($curse, $tired) "$unit before the rest"
        foreach ($look in 'woke','end') { $life = Get-RecoverySeen $Run $look $unit; Assert-RecoveryAils $life $keeps "$unit ($look)"; if ($life.dead -ne $false -or $life.conscious -ne $true) { throw "$unit ($look) is $($life.life)." } }
        Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' $unit) (Get-RecoverySeen $Run 'woke' $unit) "$unit after the rest"
    }
}
Case 'the Horse is ridden and left again' { Assert-RecoveryRidden $Run 'up' 'ride' 'off' 'rider'; Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' 'riderMount') 'riderMount' 'The Horse at the end' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
