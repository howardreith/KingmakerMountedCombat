param($Run)
# Companion recovery: a rider out cold with a healthy Horse. The rest heals the one, revives the dead stock Dog and leaves the Horse alone.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case 'the rider is out cold beside a healthy Horse and the stock Dog is dead for good' {
    Assert-RecoveryPolicy $Run 'settings' $true $false; Assert-RecoveryDeath $Run 'dies-second' 'secondMount' ''; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' 'secondMount') 'secondMount before the rest'
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'riderMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the chosen Horse'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
    $out = Get-RecoverySeen $Run 'lying' 'rider'; if ([string]$out.life -cne 'Unconscious' -or $out.conscious -ne $false -or $out.dead -ne $false -or $out.finallyDead -ne $false -or $out.hp -ge 1) { throw "The rider before the rest is $($out.life) with $($out.hp) hit points." }
    $horse = Get-RecoverySeen $Run 'lying' 'riderMount'; if ($horse.conscious -ne $true -or $horse.dead -ne $false -or $horse.hp -ne $horse.maxHp) { throw "The Horse beside its rider is $($horse.life) with $($horse.hp) of $($horse.maxHp) hit points." }
    Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' 'riderMount') $horse 'The Horse beside its rider'
}
Case 'the camp is one full rest that brings back the Dog alone' { [void](Assert-RecoveryRest $Run 'camp' @('secondMount')); Assert-RecoveryOnlyDead $Run 'camp' }
Case 'the stock Dog comes back as it was' { Assert-RecoveryBack $Run 'camp' 'secondMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'secondMount' }
Case 'the rider is up again and the Horse is untouched' {
    foreach ($look in 'woke','end') {
        $up = Get-RecoverySeen $Run $look 'rider'; if ($up.conscious -ne $true -or $up.dead -ne $false -or $up.hp -lt 1) { throw "The rider ($look) is $($up.life) with $($up.hp) hit points." }
        $horse = Get-RecoverySeen $Run $look 'riderMount'; Assert-RecoveryAlive $Run $horse 'riderMount' "The Horse ($look)"; if ($horse.hp -ne $horse.maxHp) { throw "The Horse ($look) has $($horse.hp) of $($horse.maxHp) hit points." }
        Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' 'riderMount') $horse "The Horse ($look)"
    }
}
Case 'the Horse is ridden and left again' { Assert-RecoveryRidden $Run 'horse-up' 'horse-ride' 'horse-off' 'rider' }
