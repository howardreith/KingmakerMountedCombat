param($Run)
# A Medium rider who mounts a Huge Horse and stays on as it shrinks (scripts/runtime/Assert-GrowingMount.ps1).
. (Join-Path $PSScriptRoot '../Assert-GrowingMount.ps1') $Run 'Horse' @(0, 1.425, 0.468) 0.005 1.78 'held'
