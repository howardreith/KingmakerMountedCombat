param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSweep.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSweep.ps1') $Run 'Leopard' '54cf380dee486ff42b803174d1b9da1b' 'medium-humanoid-leopard-v1'
# And what only these plans promise: the exact body, one companion and one pair, and a seat that had settled.
. (Join-Path $PSScriptRoot '../Assert-RiderFit.ps1') $Run
