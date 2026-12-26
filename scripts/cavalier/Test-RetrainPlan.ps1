# Dot-sourced by Test-CavalierPlan.ps1, whose helpers it uses: the plan retrain-l1 played offline, and records altered in one way.
$retrain = New-KmcPlanSample $kmc 'cav08-plan-retrain-l1-01'; Accept $retrain 'retrain-l1'
Refuse $retrain 'mounted pair' 'the first animal ridden again after the retraining' { param($p) (Row $p 'on-horse').result.pair.mount = (Row $p 'on-first').result.pair.mount }
Refuse $retrain 'mounted pair' 'the last animal in the first pair' { param($p) (Row $p 'on-first').result.pair.mount = $p.units.riderMount.id }
Refuse $retrain 'mounted pair' 'a retraining that names no old animal' { param($p) (Row $p 'to-horse').result.mount[0] = $null }
Refuse $retrain 'did not replace the animal he rode' 'a retraining that names another new animal' { param($p) (Row $p 'to-horse').result.mount[1] = $p.units.owner.id }
Refuse $retrain 'did not replace the animal he rode' 'a retraining that keeps the dog' { param($p) $r = (Row $p 'to-other-dog').result; $r.mount[0] = $r.mount[1]; (Row $p 'on-dog').result.pair.mount = $r.mount[1] }
Refuse $retrain 'to-horse level' 'a rider of level 2' { param($p) (Row $p 'to-horse').result.sheet.level = 2 }
Refuse $retrain 'to-dog order' 'the order of before' { param($p) (Row $p 'to-dog').result.sheet.orders = @('Sword') }
Refuse $retrain 'bond with the Horse' 'a Sword without his bond' { param($p) $s = (Row $p 'to-horse').result.sheet; $s.features = @($s.features | Where-Object { $_ -cnotlike 'CavalierMountHorse:*' }) }
Refuse $retrain 'was not there after to-dog' 'a new dog that is not in the world' { param($p) $r = (Row $p 'seen-dog').result; $r.units = @($r.units | Where-Object { $_.unit -cne 'riderMount' }) }
Refuse $retrain 'lacks exact restoration of withdrawnExact' 'the class still offered after the second retraining' { param($p) (Row $p 'to-dog').result.publication.withdrawnExact = $false }
