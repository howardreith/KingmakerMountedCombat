param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
. (Join-Path $PSScriptRoot '../Assert-RecoveryStock.ps1') $Run 'Dog' 'Horse' -Ridden @('rider')
# And every other look of the run agrees with these.
Assert-RecoveryWhole $Run
