param($Run)
# A Medium rider on a growing Mammoth (scripts/runtime/Assert-GrowingMount.ps1).
. (Join-Path $PSScriptRoot '../Assert-GrowingMount.ps1') $Run 'Mammoth' @(0, 1.054, -0.15) 0.005 1.28 'grows' -0.18
