param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSizes.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSizes.ps1') $Run 'Elk' '8e43d402ca1a2ad44ac9d2c9fe99f32c' 'medium-humanoid-elk-v1'
