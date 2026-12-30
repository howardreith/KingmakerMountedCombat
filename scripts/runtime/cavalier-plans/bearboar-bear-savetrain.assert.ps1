param($Run)
# What the feat taught, over a save: the pair as in bearboar-bear-save, the Bear in a breastplate it may wear by its owner's two feats.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'two feats taught the Bear, and it wears the bought breastplate' {
    Trained (Bard 'untaught').after '' 0 'before the feats'; Trained (Bard 'taught').after 'Light,Medium' 2 'after them'
    Traded (Bard 'buy') 800 $true; $r = Bard 'wear-bear'; Listed $r 'Breastplate Barding: put on' 'the suit'; if ($r.done -ne $true) { throw 'The breastplate did not go on.' }
    Same (Bard 'buy').after.suits[0].id $r.after.worn.id 'the bought suit'; Same (Attacks $r.before) (Attacks $r.after) 'attacks'; Same '6' (@($r.after.armor) -join ',') 'the armor bonus'
    $s = (Bard 'bear-at-save').after; Same $r.after.worn.id $s.worn.id 'the suit at the save'; Trained $s 'Light,Medium' 2 'at the save'
}
