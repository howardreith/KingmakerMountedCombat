param($Run, [string]$First, [string]$Other, [string[]]$Ridden = @())
# Companion recovery: two animals in one camp with the Horse of the earlier save. The game's own that a Cavalier may choose are at rank 7, after the one
# lasting growth each of them has; beside them the companions of other classes, and the Centipede, which nobody can ride.
# The size is the grown one, seen before the death and again after the rest: only that lets a Medium rider on (the Leopard, Medium when grown, carries a
# halfling). For the two without one here, it is the size they had before they died.
# -Ridden: the plan's fight (steps mount, mount-second, blow, blow-second) killed them, those named here under their riders; without it they die by wounds, with nobody on them.
$stock = @{
    Dog = @('Dog','918939943bf32ba4a95470ea696c2ba5','Large'); Horse = @('Horse','4016c7db400ab721ff125aef9e65e202','Large')
    Mammoth = @('Mammoth','e7aa96d15a45238438ae4cfb476f6bb9','Large'); Wolf = @('Wolf','eab864d9ca3415644a792792fd81bf87','Large'); Bear = @('Bear','a207eff7953731b44acf1a3fa4354c2d','Large'); Boar = @('Boar','3eb6ad60c8b9fe34fafa32e1f429ff5b','Large')
    Elk = @('Elk','8e43d402ca1a2ad44ac9d2c9fe99f32c','Large'); Smilodon = @('Smilodon','8a6986e17799d7d4b90f0c158b31c5b9','Large'); Leopard = @('Leopard','54cf380dee486ff42b803174d1b9da1b','Medium'); MonitorLizard = @('Monitor Lizard','57381165c3f4b4740a872e54f62c3a14','Large')
    RangerHorse = @('Horse of the Ranger','4016c7db400ab721ff125aef9e65e202','Large'); DruidDog = @('Riding Dog of the Druid','b7a14f25d3c94e0d8e6f1a2c5d90e431','Medium'); EkunWolf = @('Wolf of Ekundayo','ef4e6551044872b4cb99dff10f707971',''); Centipede = @('Centipede','f9df16ffd0c8cec4d99a0ae6f025a3f8','')
}
if ($Ridden.Count) { Case "both companions die by the hostile's blows$(if ($First -ceq 'RangerHorse' -or $Ridden.Count -eq 2) { ' under their riders' } else { ', the first under its rider' })" {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($pair in @('rider','mount','blow','first-up'), @('second','mount-second','blow-second','other-up')) {
        $pet = $pair[0] + 'Mount'
        if ($Ridden -ccontains $pair[0]) { Assert-RecoveryRiddenDeath $Run $pair[1] $pair[2] $pet 't-foe' $pair[3]; Assert-RecoveryLanding $Run $pair[2] $pair[0] $true }
        else { Assert-RecoveryDeath $Run $pair[2] $pet 't-foe'; if (@($Run.plan.steps | Where-Object { [string]$_.id -ceq $pair[1] }).Count) { throw "$pet is said to die with nobody on it." } }
        Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $pet) "$pet before the rest"
    }
} }
else { Case 'the three companions die for good' {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($pair in @('dies','riderMount'), @('dies-second','secondMount'), @('dies-owner','ownerMount')) { Assert-RecoveryDeath $Run $pair[0] $pair[1] ''; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $pair[1]) "$($pair[1]) before the rest" }
} }
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' $(if ($Ridden.Count) { @('riderMount','secondMount') } else { @('riderMount','secondMount','ownerMount') })) }
foreach ($one in @($First,'rider','first'), @($Other,'second','other')) {
    $animal = $stock[$one[0]]; $rider = $one[1]; $steps = $one[2]
    $seated = $one[0] -cne 'Centipede'
    Case "the $($animal[0]) comes back as it was$(if ($seated) { ' and is ridden' })" {
        $pet = $rider + 'Mount'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' $pet).blueprint $animal[1] "the $($animal[0])"
        if ((Get-RecoverySeen $Run 'alive' $pet).level -lt 1) { throw "The $($animal[0]) has no level: no companion of a player is like that, and the game revives it with no hit point." }
        # The Horse here is the one of a level 3 Cavalier, brought up level by level, and it dies and comes back as a Horse of level 3.
        if ($one[0] -ceq 'Horse') { Assert-RecoveryLevels $Run $rider ([string]$Run.units.$pet.id); foreach ($look in 'alive','lying','woke','end') { Assert-RecoveryGrades (Get-RecoverySeen $Run $look $rider) (Get-RecoverySeen $Run $look $pet) "$rider and the Horse in $look" } }
        $size = $(if ($animal[2]) { $animal[2] } else { Get-RecoverySize $Run 'alive' $pet }); foreach ($look in 'alive','woke','end') { Assert-KmcPlanEqual (Get-RecoverySize $Run $look $pet) $size "the size of the $($animal[0]) ($look)" }
        Assert-RecoveryBack $Run 'camp' $pet; Assert-RecoveryAsBefore $Run 'alive' 'woke' $pet; if ($seated) { Assert-RecoveryRidden $Run "$steps-up" "$steps-ride" "$steps-off" $rider } elseif (@($Run.plan.steps | Where-Object { [string]$_.do -ceq 'mount' -and [string]$_.actor -ceq $rider }).Count) { throw "$rider was told to ride the $($animal[0])." }; Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' $pet) $pet "$pet at the end"
    }
}
if (-not $Ridden.Count) { Case 'the Horse of the earlier save comes back as it was' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'ownerMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the saved Horse'
    Assert-RecoveryBack $Run 'camp' 'ownerMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'ownerMount'
} }
