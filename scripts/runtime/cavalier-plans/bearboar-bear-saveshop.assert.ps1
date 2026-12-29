param($Run)
# A merchant's table over a save: the pair as in bearboar-bear-save, and Oleg out of leather.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'Oleg is out of leather and has one studded suit and the magic one' {
    Shelf (Bard 'shelf') @{ '14a227093a21b7f73c8b5fe05329c937' = 2; '1a933910cf6030989a79e3e27a467754' = 2 } 'the shelf'; Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true; Traded (Bard 'buy-studded') 100 $true
    Same '140991e7f20188d0db5b06a721749c8dx1,1a933910cf6030989a79e3e27a467754x1' (@((Bard 'horse-at-save').after.stocked | ForEach-Object { "$(([string]$_.item -split ':')[-1])x$($_.count)" } | Sort-Object) -join ',') 'the table at the save'
}
