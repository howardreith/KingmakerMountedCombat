param($Run)
# The suit of the bearboar-<animal>-saveworn plans, up to the save; what comes after the load is judged by Assert-KmcBardingCold.
. (Join-Path $PSScriptRoot 'BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'the animal wears the one suit at the save' {
    $w = Bard 'wear'; Traded (Bard 'buy') 40 $true; Offered $w 'Leather Barding' 'the suit'; Moved $w 'the suit' ([string]$w.thing) '' '2'; Pictures $w 2
    Same ([int]$w.before.ac + 2) $w.after.ac 'armor class'; foreach ($n in 'touch','speed','mobility','athletics','stealth') { Same $w.before.$n $w.after.$n $n }; Same (Attacks $w.before) (Attacks $w.after) 'attacks'
    Same (Numbers (Bard 'bare').after) (Numbers $w.before) 'the animal before it'; Same (Numbers $w.after) (Numbers (Bard 'bear-at-save').after) 'the animal at the save'; Unbroken $Run @{ 'horse-at-save' = 'ownerMount' }; Accounted $Run; Steady $Run
}
