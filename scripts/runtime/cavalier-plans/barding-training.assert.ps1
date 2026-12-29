param($Run)
# Who is trained for which armor, by bond and by feat (BardingTraining.cs, CavalierBondBlueprints.cs). The feats are taken in the game's own builder.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Knows($Look, [string]$Kinds, [int]$Rank, [string]$What) {
    Same $Kinds (@('Light','Medium','Heavy' | Where-Object { @($Look.training) -ccontains $_ }) -join ',') "$What, training"; Same $Rank $Look.trainingRank "$What, the owner's feats"
}
Case "a cavalier's mount has light training, and two feats add medium and heavy" {
    Knows (Bard 'never').after 'Light' 0 'without the feat'; Knows (Bard 'twice').after 'Light,Medium,Heavy' 2 'with two feats'
    $r = Bard 'heavy-horse'; Listed $r 'Breastplate Barding: put on' 'the suit'; if ($r.done -ne $true -or $r.after.worn.item -cnotlike "*:$KmcBreastplateSuit") { throw 'The trained Horse does not wear the breastplate.' }
    Same (Attacks $r.before) (Attacks $r.after) 'attacks'; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$r.before.$n - 4) $r.after.$n $n }
}
Case 'an animal without the training is refused the breastplate and nothing moves' {
    $r = Bard 'refused'; $a = $r.before.asks; Unmoved $r 'the refusal'; Listed $r 'Breastplate Barding: not trained for medium armor' 'the refusal'
    if ($r.done -ne $false -or $a.trained -ne $false -or $a.wearerRule -ne $true -or $a.slotOpen -ne $true) { throw 'The refusal has another reason.' }
}
Case 'a retraining given up leaves the training as it was' { $r = Bard 'cancel'; Same 'Respec' $r.during.opened 'the opened window'; Unmoved $r 'the retraining given up'; Knows $r.after 'Light,Medium,Heavy' 2 'afterwards' }
Case 'a druid''s wolf has no training and wears leather all the same' {
    Knows (Bard 'wolf').after '' 0 'the wolf'; $r = Bard 'wolf-leather'; Listed $r 'Leather Barding: put on' 'the suit'; Listed $r 'Breastplate Barding: not trained for medium armor' 'the other suit'
    if ($r.done -ne $true) { throw 'The leather did not go on.' }; Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same (Attacks $r.before) (Attacks $r.after) 'attacks'
    foreach ($n in 'mobility','athletics','stealth','speed','dexterity') { Same $r.before.$n $r.after.$n $n }
}
Case 'one feat teaches the wolf light armor, the next one medium' {
    Knows (Bard 'wolf-light').after 'Light' 1 'the first'; Knows (Bard 'wolf-medium').after 'Light,Medium' 2 'the second'
    $r = Bard 'wolf-plate'; if ($r.done -ne $true -or $r.after.worn.item -cnotlike "*:$KmcBreastplateSuit") { throw 'The wolf does not wear the breastplate.' }; Same (Attacks $r.before) (Attacks $r.after) 'attacks'
}
Case 'a new animal is taught by the feats its owner has now, and nobody else''s changes' {
    Knows (Bard 'bear-once').after 'Light,Medium' 1 'the Bear'; Knows (Bard 'plain-horse').after 'Light' 0 'the Horse without the feat'; Knows (Bard 'wolf-still').after 'Light,Medium' 2 'the wolf'
    Same (Bard 'wolf-plate').after.worn.id (Bard 'wolf-still').after.worn.id 'the wolf''s suit'
}
