param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
. (Join-Path $PSScriptRoot '../Assert-RecoveryGendarme.ps1') $Run $false
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
