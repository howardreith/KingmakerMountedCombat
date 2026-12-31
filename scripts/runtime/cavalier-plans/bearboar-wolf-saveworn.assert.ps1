param($Run)
# The save of the pair as in bearboar-wolf-save, and the suit on the animal (scripts/runtime/Assert-BardingWornSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Wolf' 'eab864d9ca3415644a792792fd81bf87' 'medium-humanoid-wolf-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingWornSave.ps1') $Run
