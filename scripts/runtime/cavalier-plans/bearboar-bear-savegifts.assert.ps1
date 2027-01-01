param($Run)
# The named suits around a save, up to the save (docs/missions/barding/SPRINT-05-LOOT.md); what comes after the load is judged by Assert-KmcBardingCold.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'each of the two animals wears a named suit with its gift' {
    Traded (Bard 'buy-stag') 2250 $true; Traded (Bard 'buy-cart') 2950 $true; Traded (Bard 'buy-outrider') 18150 $true; Traded (Bard 'buy-courier') 37550 $true; $horse = Bard 'wear-horse'; $bear = Bard 'wear-bear'
    Offered $horse "The King's Courier" 'the Horse'; Moved $horse 'the Horse' ([string](Bard 'buy-courier').thing) '' '9'; Offered $bear 'Cartguard' 'the Bear'; Moved $bear 'the Bear' ([string](Bard 'buy-cart').thing) '' '7'
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'barding' })) { foreach ($look in $row.result.before, $row.result.after) { Gifted $look $row.id } }
}
Case 'both wear them at the save' {
    Same (Numbers (Bard 'wear-horse').after) (Numbers (Bard 'horse-at-save').after) 'the Horse at the save'; Same (Numbers (Bard 'wear-bear').after) (Numbers (Bard 'bear-at-save').after) 'the Bear at the save'
    $other = @{}; foreach ($id in 'bare-horse','wear-horse','horse-at-save') { $other[$id] = 'ownerMount' }; Unbroken $Run $other; Accounted $Run; Steady $Run
}
