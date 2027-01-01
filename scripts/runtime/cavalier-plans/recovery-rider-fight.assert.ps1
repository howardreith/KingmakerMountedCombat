param($Run)
# Companion recovery: a rider knocked out beside a healthy Horse, after a fight in which a hostile killed the stock Dog. The game puts the rider up at once, hurt; the rest heals the one, revives the dead stock Dog and leaves the Horse alone.
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
Case "the stock Dog dies by the hostile's blow, and the rider is knocked out and up again at once beside a healthy Horse" {
    Assert-RecoveryPolicy $Run 'settings' $true $false; Assert-RecoveryDeath $Run 'blow' 'secondMount' 't-foe'; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' 'secondMount') 'secondMount before the rest'
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'riderMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the chosen Horse'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'secondMount').blueprint '918939943bf32ba4a95470ea696c2ba5' 'the stock control'
    $falls = @($Run.life.rows | Where-Object { [string]$_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'unit') -ceq 'rider' }); $out = Get-RecoverySeen $Run 'lying' 'rider'
    if ($falls.Count -ne 2 -or @($falls | Where-Object { [string]$_.step -cne 'out-cold' -or [string]$_.id -cne [string]$Run.units.rider.id }).Count) { throw "The rider changed between life and death $($falls.Count) times, not down and up in out-cold." }
    if ([string]$falls[0].is.life -cne 'Unconscious' -or $falls[0].is.dead -ne $false -or $falls[0].is.finallyDead -ne $false -or $falls[0].is.hp -ge 1) { throw "The wound left the rider $($falls[0].is.life) with $($falls[0].is.hp) hit points, not out cold." }
    if ([string]$falls[1].is.life -cne 'Conscious' -or $falls[1].f -ne $falls[0].f -or $falls[1].is.hp -ne $out.level) { throw "The game left the rider $($falls[1].is.life) with $($falls[1].is.hp) hit points $($falls[1].f - $falls[0].f) frames after the fall." }
    if ($out.conscious -ne $true -or $out.dead -ne $false -or $out.hp -ne $falls[1].is.hp -or $out.hp -ge $out.maxHp) { throw "The rider before the rest is $($out.life) with $($out.hp) of $($out.maxHp) hit points." }
    $horse = Get-RecoverySeen $Run 'lying' 'riderMount'; if ($horse.conscious -ne $true -or $horse.dead -ne $false -or $horse.hp -ne $horse.maxHp) { throw "The Horse beside its rider is $($horse.life) with $($horse.hp) of $($horse.maxHp) hit points." }
    Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' 'riderMount') $horse 'The Horse beside its rider'
}
Case 'the camp is one full rest that brings back the Dog alone' { [void](Assert-RecoveryRest $Run 'camp' @('secondMount')); Assert-RecoveryOnlyDead $Run 'camp' }
Case 'the stock Dog comes back as it was' { Assert-RecoveryBack $Run 'camp' 'secondMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'secondMount' }
Case 'the rider is healed and the Horse is untouched' {
    Assert-RecoveryHealed $Run 'lying' 'camp' 'rider'
    foreach ($look in 'woke','end') {
        $up = Get-RecoverySeen $Run $look 'rider'; if ($up.conscious -ne $true -or $up.dead -ne $false -or $up.hp -le (Get-RecoverySeen $Run 'lying' 'rider').hp) { throw "The rider ($look) is $($up.life) with $($up.hp) hit points, no better than before the rest." }
        $horse = Get-RecoverySeen $Run $look 'riderMount'; Assert-RecoveryAlive $Run $horse 'riderMount' "The Horse ($look)"; if ($horse.hp -ne $horse.maxHp) { throw "The Horse ($look) has $($horse.hp) of $($horse.maxHp) hit points." }
        Assert-RecoverySameAnimal (Get-RecoverySeen $Run 'alive' 'riderMount') $horse "The Horse ($look)"
    }
}
Case 'the Horse is ridden and left again' { Assert-RecoveryRidden $Run 'horse-up' 'horse-ride' 'horse-off' 'rider' }
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
