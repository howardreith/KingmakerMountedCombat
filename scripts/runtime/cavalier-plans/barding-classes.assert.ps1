param($Run)
# Whose animal is trained by whose class (BardingTraining.cs, CavalierBondBlueprints.cs).
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Learned([string]$Id, [string]$Kinds, [string]$Animal) {
    $look = (Bard $Id).after; Trained $look $Kinds 0 $Id
    if (([string]$look.kind -split ':')[-1] -cne $Animal) { throw "$Id, another animal: $($look.kind)." }
}
Case "a Gendarme's Riding Dog has light training by the bond" { Learned 'dog' 'Light' 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }
Case "a Ranger's wolf has none" { Learned 'wolf' '' 'eab864d9ca3415644a792792fd81bf87' }
Case "the same wolf has light training once a Cavalier's bond continues it" { Learned 'continued' 'Light' 'eab864d9ca3415644a792792fd81bf87'; Same (Bard 'wolf').after.unit (Bard 'continued').after.unit 'the wolf' }
