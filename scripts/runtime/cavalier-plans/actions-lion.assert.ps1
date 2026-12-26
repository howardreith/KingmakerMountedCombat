param($Run)
# D1 of the alpha (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): the payment of each ability is read at its act, so the time of its gesture
# is counted, and again in every state until the action is there again.
function Spends($Rows) { foreach ($row in $Rows) { Assert-KmcPlanSpends $Run $row[0] $row[1] } }
function Runs($Rows) { foreach ($row in $Rows) { Assert-KmcPlanRunsDown $Run $row[0] $row[1] $row[2] } }
# Standard, move and swift of one unit at the end of a step.
function Actions([string]$Step, [string]$Unit) { return (@((Get-KmcPlanState $Run $Step $Unit).actions)[0..2] | ForEach-Object { [double]$_ }) -join '/' }
function Stand($Rows) { foreach ($row in $Rows) { Assert-KmcPlanEqual (Actions $row[0] $row[1]) $row[2] "the actions of $($row[1]) at $($row[0])" } }
Case 'D1 the two Mighty Charge toggles and the Danger Ward Reaction toggle cost nothing, switched on or off, in either mode' {
    foreach ($toggle in 'trip-on','trip-off','rush-on','rush-off','agree-on','agree-off') { Assert-KmcPlanToggleFree $Run $toggle; Assert-KmcPlanToggleFree $Run "turns-$toggle" }
}
Case 'D1 in real time Challenge, Lion''s Call, Danger Ward, both forms of Tactician and For the King each take their own action for six seconds and nothing else' {
    Spends @(@('challenge-real',2), @('call-real',0), @('ward-real',0), @('share-real',2), @('tactician-real',0), @('king-real',2))
}
Case 'D1 in real time each of those actions runs down with the clock and is there again after its six seconds' {
    Runs @(@('challenge-real',2,'seen-one'), @('call-real',0,'seen-one'), @('ward-real',0,'seen-one'), @('share-real',2,'seen-two'), @('tactician-real',0,'seen-two'), @('king-real',2,'seen-three'))
}
Case 'D1 in turn-based combat each of them takes its own action of that turn and nothing else' {
    Spends @(@('turns-challenge',2), @('turns-call',0), @('turns-ward',0), @('turns-share',2), @('turns-tactician',0), @('turns-king',2))
}
Case 'D1 in turn-based combat those actions stay spent for the rest of the turn and are there again in his next one' {
    Stand @(@('spent-rider-one','rider','6/0/6'), @('spent-rider-two','rider','0/0/6'), @('spent-rider-three','rider','0/0/6'), @('spent-second-one','second','6/0/0'), @('spent-second-two','second','6/0/0'))
    foreach ($step in 'spent-rider-one','spent-rider-two','spent-rider-three') { Stand @(,@($step,'riderMount','0/0/0')) }
    foreach ($step in 'rider-one','rider-two','rider-three','rider-four') { Stand @(,@($step,'rider','0/0/0')) }
    foreach ($step in 'second-one','second-two','second-three') { Stand @(,@($step,'second','0/0/0')) }
}
