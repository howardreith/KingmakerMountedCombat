param($Run)
# A suit of barding over a save: the pair as in bearboar-bear-save, and the suit on its way (RuntimeAutomationHost.BardingPlan.cs).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'one suit went from the Horse to the Bear and was sold' {
    Traded (Bard 'buy') 40 $true; $id = (Bard 'buy').after.suits[0].id; $s = Bard 'sell'
    foreach ($step in 'wear-horse','wear-bear') { $r = Bard $step; Listed $r 'Leather Barding: put on' $step; Same $id $r.after.worn.id $step; Same ([int]$r.before.ac + 2) $r.after.ac "$step, armor class"; Same '2' (@($r.after.armor) -join ',') "$step, the armor bonus" }
    foreach ($step in 'off-horse','off-bear') { $r = Bard $step; Same $id $r.thing $step; Listed $r 'Leather Barding: worn, take off' $step; if ($r.returned -ne $true) { throw "$step did not happen." } }
    Same (Numbers (Bard 'bare').after) (Numbers (Bard 'off-horse').after) 'the bare Horse'; Same (Numbers (Bard 'wear-bear').before) (Numbers (Bard 'off-bear').after) 'the bare Bear'
    Same $id $s.thing 'the sold suit'; Traded $s 10 $false; Same ([long](Bard 'buy').before.money - 30) (Bard 'horse-at-save').after.money 'the gold at the save'; foreach ($at in 'horse-at-save','bear-at-save') { $k = (Bard $at).after; Stand $k.stocked "${KmcLeatherSuit}x1" 'the table at the save'; Same $id $k.stocked[0].id 'the suit on the table'; Same 0 @($k.suits).Count 'suits in the bags' }
}
