param($Run)
# The save of the pair as in bearboar-elk-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Elk' '8e43d402ca1a2ad44ac9d2c9fe99f32c' 'medium-humanoid-elk-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
