param($Run)
# The save of the pair as in bearboar-monitorlizard-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Monitor Lizard' '57381165c3f4b4740a872e54f62c3a14' 'medium-humanoid-monitorlizard-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
