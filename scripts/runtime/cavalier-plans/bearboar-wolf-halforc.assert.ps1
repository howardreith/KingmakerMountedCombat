param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSweep.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSweep.ps1') $Run 'Wolf' 'eab864d9ca3415644a792792fd81bf87' 'medium-humanoid-wolf-v1'
# And what only these plans promise: the exact body, one companion and one pair, and a seat that had settled.
. (Join-Path $PSScriptRoot '../Assert-RiderFit.ps1') $Run
