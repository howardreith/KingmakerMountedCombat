param($Run)
# D1 of the alpha (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): the payment of each ability is read at its act, so the time of its gesture
# is counted, and again in every state until the action is there again.
function Spends($Rows) { foreach ($row in $Rows) { Assert-KmcPlanSpends $Run $row[0] $row[1] } }
function Runs($Rows) { foreach ($row in $Rows) { Assert-KmcPlanRunsDown $Run $row[0] $row[1] $row[2] } }
# Standard, move and swift of one unit at the end of a step.
function Actions([string]$Step, [string]$Unit) { return (@((Get-KmcPlanState $Run $Step $Unit).actions)[0..2] | ForEach-Object { [double]$_ }) -join '/' }
function Stand($Rows) { foreach ($row in $Rows) { Assert-KmcPlanEqual (Actions $row[0] $row[1]) $row[2] "the actions of $($row[1]) at $($row[0])" } }
Case 'D1 the Daunting Success toggle costs nothing, switched on or off, in either mode' {
    foreach ($toggle in 'daunting-on','daunting-off') { Assert-KmcPlanToggleFree $Run $toggle; Assert-KmcPlanToggleFree $Run "turns-$toggle" }
}
Case 'D1 in real time Challenge, the continuation, Blaze of Glory, Dazzling Display and Knight''s Challenge each take their own action for six seconds and nothing else' {
    Spends @(@('challenge-real',2), @('display-real',0), @('blaze-real',0), @('glorious-real',2), @('knights-real',2))
}
Case 'D1 in real time each of those actions runs down with the clock and is there again after its six seconds' {
    Runs @(@('challenge-real',2,'seen-one'), @('display-real',0,'seen-one'), @('blaze-real',0,'seen-one'), @('glorious-real',2,'seen-two'), @('knights-real',2,'seen-oath'))
}
Case 'D1 in turn-based combat each of them takes its own action of that turn and nothing else' {
    Spends @(@('turns-challenge',2), @('turns-blaze',0), @('turns-display',0), @('turns-glorious',2), @('turns-knights',2))
}
Case 'D1 in turn-based combat those actions stay spent for the rest of the turn and are there again in his next one' {
    Stand @(@('spent-rider-one','rider','6/0/6'), @('spent-rider-one','riderMount','0/0/0'), @('spent-second-one','second','6/0/0'), @('spent-second-three','second','0/0/6'))
    # His blow took what it took; the continuation adds the swift action to it.
    Assert-KmcPlanEqual @((Get-KmcPlanState $Run 'spent-rider-two' 'rider').actions)[2] 6 'the swift action after the continuation'
    foreach ($step in 'rider-one','rider-two','rider-three') { Stand @(,@($step,'rider','0/0/0')) }
    foreach ($step in 'second-one','second-two','second-three','second-four') { Stand @(,@($step,'second','0/0/0')) }
}
Case 'D1 Moment of Triumph takes no action in either mode' {
    Spends @(@('triumph-real',3), @('turns-triumph',3))
}
