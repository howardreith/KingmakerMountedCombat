param($Run, [string]$First, [string]$Other)
# Companion recovery: two of the game's own animals at rank 7, after the one lasting growth each of them has, in one camp with the Horse of the earlier save.
# The size is the grown one: only that lets a Medium rider on (the Leopard, Medium when grown, carries a halfling).
$stock = @{
    Mammoth = @('Mammoth','e7aa96d15a45238438ae4cfb476f6bb9','Large'); Wolf = @('Wolf','eab864d9ca3415644a792792fd81bf87','Large'); Bear = @('Bear','a207eff7953731b44acf1a3fa4354c2d','Large'); Boar = @('Boar','3eb6ad60c8b9fe34fafa32e1f429ff5b','Large')
    Elk = @('Elk','8e43d402ca1a2ad44ac9d2c9fe99f32c','Large'); Smilodon = @('Smilodon','8a6986e17799d7d4b90f0c158b31c5b9','Large'); Leopard = @('Leopard','54cf380dee486ff42b803174d1b9da1b','Medium'); MonitorLizard = @('Monitor Lizard','57381165c3f4b4740a872e54f62c3a14','Large')
}
Case 'the three companions die for good' {
    Assert-RecoveryPolicy $Run 'settings' $true $false
    foreach ($pair in @('dies','riderMount'), @('dies-second','secondMount'), @('dies-owner','ownerMount')) { Assert-RecoveryDeath $Run $pair[0] $pair[1] ''; Assert-RecoveryLying (Get-RecoverySeen $Run 'lying' $pair[1]) "$($pair[1]) before the rest" }
}
Case 'the camp is one full rest of the party' { [void](Assert-RecoveryRest $Run 'camp' @('riderMount','secondMount','ownerMount')) }
foreach ($one in @($First,'rider','first'), @($Other,'second','other')) {
    $animal = $stock[$one[0]]; $rider = $one[1]; $steps = $one[2]
    Case "the $($animal[0]) comes back as it was and is ridden" {
        $pet = $rider + 'Mount'; Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' $pet).blueprint $animal[1] "the $($animal[0])"; Assert-KmcPlanEqual ([string]$Run.units.$pet.size) $animal[2] "the size of the $($animal[0])"
        Assert-RecoveryBack $Run 'camp' $pet; Assert-RecoveryAsBefore $Run 'alive' 'woke' $pet; Assert-RecoveryRidden $Run "$steps-up" "$steps-ride" "$steps-off" $rider; Assert-RecoveryAlive $Run (Get-RecoverySeen $Run 'end' $pet) $pet "$pet at the end"
    }
}
Case 'the Horse of the earlier save comes back as it was' {
    Assert-KmcPlanEqual (Get-RecoverySeen $Run 'alive' 'ownerMount').blueprint '4016c7db400ab721ff125aef9e65e202' 'the saved Horse'
    Assert-RecoveryBack $Run 'camp' 'ownerMount'; Assert-RecoveryAsBefore $Run 'alive' 'woke' 'ownerMount'
}
