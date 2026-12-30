param($Run)
# A suited companion brought down by an enemy's own hits (RuntimeAutomationHost.BardingPlan.cs, PlanFell): collapsed, dead at Death's Door, dead for good. The game wakes
# the first two when the fight is over and raises the third by its rest if the animal carries the rule for that, as every companion of the game does and this mod's Horse and Riding Dog do not: those stay dead until the revival of the game's spells; the plan orders the hits and the rest and nothing else.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$who = 'horse','dog','bear'; $of = @{ horse = 'riderMount'; dog = 'secondMount'; bear = 'riderMount' }
# Every suit of the party, on whom, and the very armor bonus of its wearer.
function Held($Look, [string]$Name, [string]$What) {
    $was = (Bard "wear-$Name").after; Same (Suits (Bard $(if ($Name -ceq 'bear') { 'wear-bear' } else { 'wear-dog' })).after) (Suits $Look) "$What, suits"; Same (Worn $was 'id') (Worn $Look 'id') "$What, the worn suit"; Same '2' (@($Look.armor) -join ',') "$What, the armor bonus"; Same $was.unit $Look.unit "$What, the animal"; Seated $Look $What
    foreach ($s in @($Look.suits | Where-Object { $_.worn -eq $true })) { if ($s.onLives -ne $true) { throw "$What`: a suit is on somebody who is gone." } }
}
# One real hit of the hostile, and one fall of that kind in the step; the look is taken while the animal is down and the enemy still stands there.
function Fell([string]$Step, [string]$Name, [string]$Life) {
    $r = Bard $Step; $events = @($Run.events | Where-Object { [string]$_.step -ceq $Step })
    $lives = @($events | Where-Object { [string]$_.k -ceq 'life' -and [string]$_.unit -ceq $of[$Name] }); Same $Life (@($lives | ForEach-Object { $_.state }) -join ',') "$Step, what became of the animal"
    $deals = @($events | Where-Object { [string]$_.k -ceq 'deal' -and [string]$_.to -ceq $of[$Name] }); if (@($deals | Where-Object { [string]$_.by -cne "t-$Step" }).Count -or $deals.Count -lt 1) { throw "$Step`: the damage is not the enemy's alone." }
    Same 1 $r.attacks "$Step, attacks"; Same $Life $r.felled.life "$Step, the animal"; Held $r.felled $Name $Step
    return $r.felled
}
function Woke([string]$Step, [string]$Name) { $r = Bard $Step; Same 'Conscious' $r.after.life "$Step, the animal"; Same $false $r.after.finally "$Step, death for good"; if ([int]$r.after.hp -lt 1) { throw "$Step`: it stands with $($r.after.hp) hit points." }; Held $r.before $Name "$Step, before"; Held $r.after $Name $Step }
Case 'a companion that collapses keeps its suit and wakes in it' {
    foreach ($n in $who) { $w = Bard "wear-$n"; Listed $w 'Leather Barding: put on' "the $n's suit"; Pictures $w 2; Moved $w "the $n's suit" ([string]$w.thing) '' '2' }
    foreach ($n in $who) { $d = Fell "down-$n" $n 'Unconscious'; Same 'False/False' "$($d.finally)/$($d.dead)" "down-$n, dead"; Woke "woke-$n" $n; Same (Numbers (Bard "wear-$n").after) (Numbers (Bard "woke-$n").after) "woke-$n, numbers" }
}
Case 'a companion killed at Death''s Door keeps its suit and wakes in it' {
    foreach ($n in $who) { $d = Fell "kill-$n" $n 'Dead'; Same 'True/False' "$($d.door)/$($d.finally)" "kill-$n, at Death's Door and for good"; Woke "door-$n" $n; Same $true (Bard "door-$n").after.door "door-$n, Death's Door" }
}
Case 'a companion killed for good keeps its suit through the rest and its raising' {
    foreach ($n in $who) {
        $d = Fell "end-$n" $n 'Dead'; Same $true $d.finally "end-$n, dead for good"; $r = Bard "slept-$n"
        Same 'Dead/True' "$($r.during.dead.life)/$($r.during.dead.finally)" "slept-$n, before the rest"; Held $r.during.dead $n "slept-$n, before the rest"
        Same ($n -ceq 'bear') $r.during.raises "slept-$n, whether a rest raises it"; $up = "slept-$n"
        if ($n -cne 'bear') {
            Same 'Dead/True' "$($r.after.life)/$($r.after.finally)" "slept-$n, after the rest"; Held $r.after $n "slept-$n, after the rest"; $up = "raised-$n"; $r = Bard $up
            Same 'Dead/True' "$($r.during.dead.life)/$($r.during.dead.finally)" "$up, before it"; Held $r.during.dead $n "$up, before it"
        }
        Same 'Conscious/False/False/True' "$($r.after.life)/$($r.after.finally)/$($r.after.door)/$($r.after.whole)" "$up, alive, at Death's Door and whole"; Held $r.after $n $up
        Same (Numbers (Bard "wear-$n").after) (Numbers $r.after) "$up, numbers"
    }
}
Case 'each of them is ridden again, in the one suit' {
    foreach ($n in $who) { $r = (Bard "ridden-$n").after; Same $true $r.mounted "ridden-$n, mounted"; Held $r $n "ridden-$n"; Same (Numbers (Bard "wear-$n").after) (Numbers $r) "ridden-$n, numbers" }
    if ((Bard 'wear-horse').after.unit -ceq (Bard 'wear-bear').after.unit) { throw 'The Bear is the Horse.' }; Same 2 @((Bard 'ridden-bear').after.suits).Count 'suits at the end'
    Same (Worn (Bard 'wear-dog').after 'id') (@((Bard 'ridden-bear').after.suits | Where-Object { $_.on -ceq (Bard 'wear-dog').after.unit })[0].id) 'the dog''s suit at the end'; Whole $Run @{ 'wear-bear' = (Bard 'wear-horse').after.unit }
}
