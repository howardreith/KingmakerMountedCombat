param($Run)
# A merchant's table over a save: the pair as in bearboar-bear-save, and Oleg with what he bought: a leather suit when he was out of them, and a magic one.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'Oleg has one studded suit left, and the leather one and the magic one he was sold' {
    Shelf (Bard 'shelf') @{ '14a227093a21b7f73c8b5fe05329c937' = 2; '1a933910cf6030989a79e3e27a467754' = 2 } 'the shelf'; Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true; Traded (Bard 'buy-studded') 100 $true
    Traded (Bard 'buy-magic') 1950 $true; Traded (Bard 'sell-magic') 487 $false; Traded (Bard 'sell-leather') 10 $false; $was = 'shelf'; foreach ($is in 'buy-one','buy-two','buy-studded') { Purse (Bard $was) (Bard $is) $is; $was = $is }; Purse (Bard 'stock-magic') (Bard 'buy-magic') 'buy-magic'; Purse (Bard 'buy-magic') (Bard 'sell-magic') 'sell-magic'; Purse (Bard 'sell-magic') (Bard 'sell-leather') 'sell-leather'
    Same '140991e7f20188d0db5b06a721749c8dx1,14a227093a21b7f73c8b5fe05329c937x1,1a933910cf6030989a79e3e27a467754x1' (@((Bard 'horse-at-save').after.stocked | ForEach-Object { "$(([string]$_.item -split ':')[-1])x$($_.count)" } | Sort-Object) -join ',') 'the table at the save'; Accounted $Run
}
