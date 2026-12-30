param($Run)
# The save of the pair as in bearboar-boar-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Boar' '3eb6ad60c8b9fe34fafa32e1f429ff5b' 'medium-humanoid-boar-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
