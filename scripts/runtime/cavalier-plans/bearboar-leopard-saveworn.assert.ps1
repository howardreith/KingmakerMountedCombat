param($Run)
# The save of the pair as in bearboar-leopard-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Leopard' '54cf380dee486ff42b803174d1b9da1b' 'small-halfling-male-leopard-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
