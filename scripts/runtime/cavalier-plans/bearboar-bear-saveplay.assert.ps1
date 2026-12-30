param($Run)
# One suit's life with a player, up to the save (docs/missions/barding/SPRINT-06-PLAYABLE.md); what comes after the load is judged by Assert-KmcBardingCold.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../Assert-BardingLife.ps1') $Run
Case 'the better suit is on the Bear at the save' { Same $on.money (Bard 'bear-at-save').after.money 'the gold at the save'; Same (Numbers $on) (Numbers (Bard 'bear-at-save').after) 'the Bear at the save'; Unbroken $Run @{ 'horse-at-save' = 'ownerMount' }; Accounted $Run; Steady $Run }
