param($Run)
# The save of a companion the Cavalier chose himself: that choice (Assert-ChosenCompanion.ps1), then the shared assertions of every such save (Assert-BarebackSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-ChosenCompanion.ps1')
Case "the Elk is the Cavalier's own choice" { Assert-ChosenHire $Run 'rider'; $id = [string]$Run.units.riderMount.id; foreach ($name in 'atSave','committed') { Assert-ChosenGrant (Get-KmcPlanRow $Run 'save').result.$name.granted 'Elk' 7 $id $name } }
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Elk' '8e43d402ca1a2ad44ac9d2c9fe99f32c' 'medium-humanoid-elk-v1'
