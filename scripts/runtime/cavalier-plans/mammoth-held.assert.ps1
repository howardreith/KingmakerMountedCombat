param($Run)
# A Medium rider who mounts a Huge Mammoth and stays on as it shrinks (scripts/runtime/Assert-GrowingMount.ps1).
. (Join-Path $PSScriptRoot '../Assert-GrowingMount.ps1') $Run 'Mammoth' @(0, 1.054, -0.15) 0.005 1.28 'held' -0.18
