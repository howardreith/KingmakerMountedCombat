param($Run)
# The save of the pair as in bearboar-dog-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Dog' '918939943bf32ba4a95470ea696c2ba5' 'medium-humanoid-dog-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
