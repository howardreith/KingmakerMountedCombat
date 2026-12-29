# Barding, Sprint 03, training (docs/missions/barding/SPRINT-03-RULES.md). Offline: the reader of the training plan on made-up runs, and the feat and the bonds
# with the installed game's own classes (Test-CavalierBond.ps1). Not a game run: that is the plan itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')
Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-training.json"))); Pass 'barding-training is accepted as written'

# ---- a sound run
New-World; $all = @('None','Light','Medium','Heavy'); $w.training.Horse = $all; $w.ranks.Horse = 2; $w.units.Second = $w.units.Horse; $w.training.Second = @('None','Light')
$w.units.Wolf = @(17, 13, 14, 50, 2, 2, 4, 1); $w.training.Wolf = @('None'); $w.units.Plain = $w.units.Horse; $w.training.Plain = @('None','Light')
$s = @((Act 'twice' 'Horse' 'look'), (Act 'never' 'Second' 'look'), (Act 'stock-leather' 'Horse' 'stock' $L), (Act 'stock-plate' 'Horse' 'stock' $B), (Act 'buy-leather' 'Horse' 'buy' $L), (Act 'buy-plate' 'Horse' 'buy' $B))
$s += @((Act 'refused' 'Second' 'wear' $B), (Act 'heavy-horse' 'Horse' 'wear' $B), (Act 'heavy-off' 'Horse' 'off'))
$cancel = Act 'cancel' 'Horse' 'cancel'; $cancel.result.during = @{ opened = 'Respec'; open = Look 'Horse' }; $s += $cancel
$s += @((Act 'wolf' 'Wolf' 'look'), (Act 'wolf-leather' 'Wolf' 'wear' $L)); $w.suits[0].on = $null; $w.returned = 1; $w.training.Wolf = @('None','Light'); $w.ranks.Wolf = 1; $s += Act 'wolf-light' 'Wolf' 'look'
$w.training.Wolf = @('None','Light','Medium'); $w.ranks.Wolf = 2; $s += @((Act 'wolf-medium' 'Wolf' 'look'), (Act 'wolf-plate' 'Wolf' 'wear' $B))
$w.training.Bear = @('None','Light','Medium'); $w.ranks.Bear = 1; $s += @((Act 'bear-once' 'Bear' 'look'), (Act 'plain-horse' 'Plain' 'look'), (Act 'wolf-still' 'Wolf' 'look'))
$sound = @{ steps = $s }
function Try-It([string]$What, [string]$Refusal, [scriptblock]$Change = { }) { Test-Plan 'barding-training' $sound $What $Refusal $Change }
Try-It 'a sound run' ''
Try-It 'a cavalier''s mount without light training' 'without the feat, training' { (Row 'never').after.training = @('None') }
Try-It 'a feat that teaches the light armor again' 'with two feats, training' { (Row 'twice').after.training = @('None','Light','Medium') }
Try-It 'training without its feat' 'the owner''s feats' { (Row 'twice').after.trainingRank = 0 }
Try-It 'a trained animal that attacks worse' 'attacks' { (Row 'heavy-horse').after.attacks[0].bonus -= 4 }
Try-It 'a breastplate that goes on without training' 'the refusal' { (Row 'refused').after.worn = Copy-Deep (Row 'heavy-horse').after.worn }
Try-It 'a refusal for a locked slot' 'another reason' { (Row 'refused').before.asks.slotOpen = $false }
Try-It 'training lost to a retraining given up' 'afterwards, training' { (Row 'cancel').after.training = @('None','Light') }
Try-It 'a wolf that is trained for nothing' 'the wolf, training' { (Row 'wolf').after.training = @('None','Light') }
Try-It 'leather that hinders the untrained wolf' 'stealth' { (Row 'wolf-leather').after.stealth -= 1 }
Try-It 'leather that costs the untrained wolf its bite' 'attacks' { (Row 'wolf-leather').after.attacks[0].bonus -= 1 }
Try-It 'a first feat that teaches two kinds' 'the first, training' { (Row 'wolf-light').after.training = @('None','Light','Medium') }
Try-It 'a second feat that teaches nothing' 'the second, training' { (Row 'wolf-medium').after.training = @('None','Light') }
Try-It 'a new Horse that keeps the old one''s training' 'the Horse without the feat, training' { (Row 'plain-horse').after.training = @('None','Light','Medium') }
Try-It 'another owner''s wolf that forgets' 'the wolf, training' { (Row 'wolf-still').after.training = @('None') }
Write-Output "Barding training: $($script:passed) checks passed."
