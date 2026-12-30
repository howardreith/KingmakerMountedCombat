param($Run)
# A suit of barding over a save: the pair as in bearboar-bear-save, and the suit on its way (RuntimeAutomationHost.BardingPlan.cs).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'the saved Horse is dead in its suit, and the other suit is in the chest' {
    Traded (Bard 'buy') 40 $true; Traded (Bard 'buy-2') 40 $true; $r = Bard 'wear-horse'; Moved $r 'the bought suit' ([string](Bard 'buy').thing) '' '2'
    $p = Bard 'stash'; Same (Bard 'buy-2').thing $p.thing 'the suit in the chest'; Same 1 @($p.after.suits).Count 'suits in the bags'; Same "$($p.thing)" (@($p.after.stash | ForEach-Object { $_.id }) -join ',') 'the chest'
    $d = (Bard 'horse-at-save').after; Same 'Dead/True' "$($d.life)/$($d.finally)" 'the Horse at the save'; Same $r.after.worn.id (Worn $d 'id') 'its suit'; Same '2' (@($d.armor) -join ',') 'its armor bonus'; SavedDead ${function:Bard}
}
