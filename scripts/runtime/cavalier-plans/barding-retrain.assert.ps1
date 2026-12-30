param($Run)
# The game's own retraining with a suit on the companion (Player.RespecCompanion strips the retrained unit, not its animal). Without the custody
# of barding (BardingCustody.cs) the suit stayed with the animal that was gone: runs barding-retrain-01 and -02 have that record.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'the Horse wears the bought suit before the retraining' { Traded (Bard 'buy') 40 $true; Listed (Bard 'wear') 'Leather Barding: put on' 'the suit'; Pictures (Bard 'wear') 2; Moved (Bard 'wear') 'the suit' ([string](Bard 'buy').thing) '' '2'; Same (Bard 'buy').after.suits[0].id (Bard 'wear').after.worn.id 'the bought suit' }
Case 'the suit is back in the inventory' {
    $s = @((Bard 'after-retrain').after.suits); Same 1 $s.Count 'suits in the party inventory'
    Same (Bard 'wear').after.worn.id $s[0].id 'the suit that was bought'; Stand $s "${KmcLeatherSuit}x1" 'the party inventory'
    if ($s[0].worn -ne $false -or $null -ne $s[0].on -or $s[0].id -ne (Bard 'wear').after.worn.id) { throw "The suit is $(ConvertTo-Json $s[0] -Compress)." }; Whole $Run @{ 'after-retrain' = (Bard 'wear').after.unit }
}
