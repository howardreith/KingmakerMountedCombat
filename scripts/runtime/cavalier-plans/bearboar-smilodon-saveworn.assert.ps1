param($Run)
# The save of the pair as in bearboar-smilodon-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Smilodon' '8a6986e17799d7d4b90f0c158b31c5b9' 'medium-humanoid-smilodon-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
