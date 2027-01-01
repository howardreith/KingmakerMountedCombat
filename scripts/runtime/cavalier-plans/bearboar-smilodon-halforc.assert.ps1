param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSweep.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSweep.ps1') $Run 'Smilodon' '8a6986e17799d7d4b90f0c158b31c5b9' 'medium-humanoid-smilodon-v1'
# And what only these plans promise: the exact body, one companion and one pair, and a seat that had settled.
. (Join-Path $PSScriptRoot '../Assert-RiderFit.ps1') $Run
