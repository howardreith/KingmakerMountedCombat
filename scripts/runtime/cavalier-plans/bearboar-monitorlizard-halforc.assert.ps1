param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSweep.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSweep.ps1') $Run 'Monitor Lizard' '57381165c3f4b4740a872e54f62c3a14' 'medium-humanoid-monitorlizard-v1'
# And what only these plans promise: the exact body, one companion and one pair, and a seat that had settled.
. (Join-Path $PSScriptRoot '../Assert-RiderFit.ps1') $Run
