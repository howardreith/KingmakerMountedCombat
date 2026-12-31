param($Run)
. (Join-Path $PSScriptRoot '../Assert-CompanionRecovery.ps1')
. (Join-Path $PSScriptRoot '../Assert-RecoveryStock.ps1') $Run 'Leopard' 'MonitorLizard' -Ridden @('rider','second')
