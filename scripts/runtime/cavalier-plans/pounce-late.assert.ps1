param($Run)
# A mount that recovers when its rider strikes (scripts/runtime/MountedPounceChecks.ps1). The generic reader holds each late strike to one command after the
# charge, paid once, all its blows charged ones at the charged foe, and the declared change to the time between the rider's blow and the mount's start.
. (Join-Path $PSScriptRoot '../MountedPounceChecks.ps1')
Case 'the first charge finds the Elk free: it gores once beside its rider' { Assert-PounceCharge $Run 'joint-plain' 'Gore' $false $true }
Case 'the Elk still recovers at the second charge: it gores once after its rider and does not use its hooves' { Assert-PounceCharge $Run 'late-plain' 'Gore' $false $false }
Case 'with Pounce lent before the charge the late strike is one paid full attack of gore and two hooves' { Assert-PounceCharge $Run 'late-pounce' $PounceElk $true $false; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'late-pounce').result.mountPounce $true 'Pounce at the order' }
Case 'Pounce lost while the strike waits leaves one gore' { Assert-PounceCharge $Run 'late-lost' 'Gore' $false $false; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'late-lost').result.mountPounce $true 'Pounce at the order' }
Case 'Pounce gained while the strike waits brings the full attack' { Assert-PounceCharge $Run 'late-gained' $PounceElk $true $false; Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'late-gained').result.mountPounce $false 'Pounce at the order' }
Case 'left alone until its action is back it does not strike again' { Assert-PounceQuiet $Run 'late-gained' 'rested' 't-elk' }
Case 'with Pounce and its action free the Elk makes the full attack beside its rider' { Assert-PounceCharge $Run 'joint-pounce' $PounceElk $true $true }
