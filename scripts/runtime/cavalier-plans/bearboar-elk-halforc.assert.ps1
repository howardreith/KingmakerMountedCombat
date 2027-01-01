param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSweep.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSweep.ps1') $Run 'Elk' '8e43d402ca1a2ad44ac9d2c9fe99f32c' 'medium-humanoid-elk-v1'
# And what only these plans promise: the exact body, one companion and one pair, and a seat that had settled.
. (Join-Path $PSScriptRoot '../Assert-RiderFit.ps1') $Run
