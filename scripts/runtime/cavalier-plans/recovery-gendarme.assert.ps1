param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
. (Join-Path $PSScriptRoot '../Assert-RecoveryGendarme.ps1') $Run $false
