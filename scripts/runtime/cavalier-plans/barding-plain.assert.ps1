param($Run)
# The life of barding-life once more while nothing is drawn of the suit (docs/missions/barding/SPRINT-08-COVERAGE.md): the same reader for all that a suit is, and here only what is seen of it.
. (Join-Path $PSScriptRoot 'barding-life.assert.ps1') $Run
. (Join-Path $PSScriptRoot '../BardingDrawnChecks.ps1')
Case 'nothing is drawn of the suit while the drawing is off, and one armor when it is on' {
    foreach ($id in 'nothing-drawn','plain-wear-studded','plain-fought','plain-travelled','nothing-again','plain-rebuy','end') { $r = Bard $id; None $r.drawn $id; Same 0 $r.service.parts "$id, armors in the whole game" }
    foreach ($id in 'plain-wear-studded','plain-fought','plain-travelled') { Same $studded (Bard $id).drawn.wears "$id, the suit" }
    One (Bard 'drawn-again').drawn 'Light/Leather' 'drawn-again'; Same 1 (Bard 'drawn-again').service.parts 'drawn-again, armors in the whole game'; Same 0 (Bard 'plain-rebuy').service.refusals 'armors refused'
}
Case 'the rider charges on the suited Bear' {
    if (-not @(Get-KmcPlanEvents $Run 'charge' 'attack' @{ by = 'rider'; to = 't-far' }).Count) { throw 'The rider did not charge.' }
}
