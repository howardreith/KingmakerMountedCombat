param($Run)
# A suit of barding over a save: the pair as in bearboar-bear-save, and the suit on its way (RuntimeAutomationHost.BardingPlan.cs).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'the saved Horse wears the bought suit' {
    Traded (Bard 'buy') 40 $true; $r = Bard 'wear-horse'; Pictures $r 2; Listed $r 'Leather Barding: put on' 'the suit'; Same (Bard 'buy').after.suits[0].id $r.after.worn.id 'the bought suit'
    Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same $r.after.worn.id (Bard 'horse-at-save').after.worn.id 'the suit at the save'
}
