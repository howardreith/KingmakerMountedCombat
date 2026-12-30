param($Run)
# The way to the capital and home with two suited animals and without (docs/missions/barding/SPRINT-06-PLAYABLE.md): twice each in one run, after one that warms the game up. The order bare, worn, worn, bare
# keeps a game that only grows slower, or quicker, from deciding. The shorter of two ways counts: a load is held up by much that is not the mod.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'two suits are bought, worn on both ways they should be, and are there at the end' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true
    foreach ($x in 'wear','wear-other') { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
    foreach ($x in 'off','off-other') { $r = Bard $x; if ($null -eq $r.before.worn -or $null -ne $r.after.worn) { throw "$x took nothing off, or the suit was gone after the journeys." } }
    Stand (Bard 'end').after.suits "${KmcLeatherSuit}x1,${KmcLeatherSuit}x1" 'the bags at the end'
    if ([string]$Run.units.riderMount.id -ceq [string]$Run.units.ownerMount.id) { throw 'The two animals are one.' }; Accounted $Run
}
Case 'the journeys take with the suits what they take without them' {
    $best = @{}; foreach ($k in 'warm','bare-1','worn-1','worn-2','bare-2') {
        foreach ($way in 'village','home') {
            $r = Bard "$way-$k"; $to = $(if ($way -ceq 'home') { 'c49315fe499f0e5468af6f19242499a2' } else { '0eed7a8820af0c549a7eee0a6bd1feb9' }); if ([string]$r.area -cne $to) { throw "$way-$k ended in $($r.area)." }
            $t = [double]$r.seconds; if ($t -le 0) { throw "The journey $way-$k took no time." }; $what = "$way $($k.Split('-')[0])"; if (-not $best.ContainsKey($what) -or $t -lt $best[$what]) { $best[$what] = $t }
        }
        "    ${k}: to the capital $(([double](Bard "village-$k").seconds).ToString('F1')) s, home $(([double](Bard "home-$k").seconds).ToString('F1')) s"
    }
    foreach ($way in 'village','home') { if ($best["$way worn"] -gt 1.25 * $best["$way bare"] + 1) { throw "The way $way takes $($best["$way worn"].ToString('F1')) s with the suits and $($best["$way bare"].ToString('F1')) s without." } }
}
