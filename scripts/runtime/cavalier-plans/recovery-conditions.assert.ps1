param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
$curse = 'caae9592917719a41b601b678a8e6ddf'; $tired = 'e6f2fc5d73d88064583cb828801212f4'; $carries = 'd97e60ae53bb37742beb787678cb9552'
# Which of the plan's three ailments one look shows: the whole answer, so that one too many counts like one missing.
function Assert-RecoveryAils($Life, [string[]]$Want, [string]$What) {
    $has = @($curse, $tired, $carries | Where-Object { @(Get-KmcPlanField $Life 'buffs') -ccontains $_ }); $names = @{ $curse = 'the curse'; $tired = 'fatigue'; $carries = 'the carried disease' }
    if (($has -join ',') -cne (@($curse, $tired, $carries | Where-Object { $Want -ccontains $_ }) -join ',')) { throw "$What has $(if ($has.Count) { @($has | ForEach-Object { $names[$_] }) -join ', ' } else { 'none of the ailments' }), not $(@($Want | ForEach-Object { $names[$_] }) -join ', ')." }
}
Case 'the Horse and the Dog die for good with the same ailments' {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($pair in @('dies','riderMount','4016c7db400ab721ff125aef9e65e202'), @('dies-second','secondMount','918939943bf32ba4a95470ea696c2ba5')) {
        $alive = Get-RecoverySeen $Run 'alive' $pair[1]; Assert-KmcPlanEqual $alive.blueprint $pair[2] $pair[1]; Assert-RecoveryAils $alive @($curse, $tired, $carries) "$($pair[1]) before its death"
        Assert-RecoveryDeath $Run $pair[0] $pair[1] ''; $lies = Get-RecoverySeen $Run 'lying' $pair[1]; Assert-RecoveryLying $lies "$($pair[1]) before the rest"; Assert-RecoveryAils $lies @($carries) "$($pair[1]) in death"
    }
}
Case 'the camp is one full rest that brings back the dead alone' {
    $rest = Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount')
    $others = @(Get-RecoveryLog $Run | Where-Object { $_.n -gt $rest.from -and [string]$_.k -cin 'try','resurrected' -and [string](Get-KmcPlanField $_ 'unit') -cnotin 'riderMount','secondMount' }); if ($others.Count) { throw "The camp also revived $(@($others | ForEach-Object { $_.unit }) -join ', ')." }
}
Case 'the Horse comes back with what the stock Dog comes back with' {
    $r = (Get-KmcPlanRow $Run 'camp').result
    foreach ($unit in 'secondMount','riderMount') {
        Assert-RecoveryBack $Run 'camp' $unit; Assert-RecoveryAsBefore $Run 'alive' 'woke' $unit
        foreach ($look in 'evening','after','later') { Assert-RecoveryAils (Get-RecoveryLife $r.$look $unit "$unit ($look)") @($carries) "$unit ($look)" }
        Assert-RecoveryAils (Get-RecoverySeen $Run 'woke' $unit) @($carries) "$unit after the rest"
    }
}
Case 'the living keep their curse and lose their fatigue' {
    foreach ($unit in 'ownerMount','main') {
        Assert-RecoveryAils (Get-RecoverySeen $Run 'lying' $unit) @($curse, $tired) "$unit before the rest"
        foreach ($look in 'woke','end') { $life = Get-RecoverySeen $Run $look $unit; Assert-RecoveryAils $life @($curse) "$unit ($look)"; if ($life.dead -ne $false -or $life.conscious -ne $true) { throw "$unit ($look) is $($life.life)." } }
        Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' $unit) (Get-RecoverySeen $Run 'woke' $unit) "$unit after the rest"
    }
}
Case 'the Horse is ridden and left again' { Assert-RecoveryRidden $Run 'up' 'ride' 'off' 'rider'; Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' 'riderMount') 'riderMount' 'The Horse at the end' }
