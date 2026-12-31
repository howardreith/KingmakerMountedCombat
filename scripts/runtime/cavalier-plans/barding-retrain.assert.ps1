param($Run)
# The game's own retraining with a suit on the companion (Player.RespecCompanion strips the retrained unit, not its animal). This records the loss
# that the custody work of barding has to end: its plan will then say the opposite.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'the Horse wears the bought suit before the retraining' { Traded (Bard 'buy') 40 $true; Listed (Bard 'wear') 'Put on: Leather Barding' 'the suit'; Same (Bard 'buy').after.suits[0].id (Bard 'wear').after.worn.id 'the bought suit' }
Case 'the suit is still held by the animal that is gone' {
    $s = @((Bard 'after-retrain').after.suits); Same 1 $s.Count 'suits in the party inventory'
    Same (Bard 'wear').after.worn.id $s[0].id 'the suit that was bought'; Stand $s "${KmcLeatherSuit}x1" 'the party inventory'
    if ($s[0].worn -ne $true -or $s[0].onLives -eq $true -or [string]$s[0].on -cne [string](Bard 'wear').after.suits[0].on) { throw "The suit is $(ConvertTo-Json $s[0] -Compress)." }
}
