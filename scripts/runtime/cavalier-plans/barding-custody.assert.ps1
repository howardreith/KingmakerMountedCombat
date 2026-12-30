param($Run)
# One marked suit through everything that happens to a companion (RuntimeAutomationHost.BardingPlan.cs, BardingCustody.cs), beside two plain ones.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$mark = (Bard 'mark').thing
# Every suit of the party with its wearer and its mark; the numbers of who wears it are judged apart.
function Held($Look) { return (@($Look.suits | ForEach-Object { "$($_.id)x$($_.count):$($_.on):$(@($_.marks).Count)" } | Sort-Object) -join ',') }
function Marked($Look) { $s = @($Look.suits | Where-Object { $_.id -eq $mark }); Same 1 $s.Count 'the marked suit'; if (@($s[0].marks).Count -ne 1 -or [string]@($s[0].marks)[0] -cnotlike '*:a9ea95c5e02f9b7468447bc1010fe152') { throw "its mark is $(@($s[0].marks) -join ' + ')." }; return $s[0] }
function Wears($Look, [string]$What) {
    Same 3 @($Look.suits).Count "$What, suits"; Same $Look.unit (Marked $Look).on "$What, the wearer"; Same $mark $Look.worn.id "$What, the worn suit"; Same '3' ((@($Look.armor) | Measure-Object -Sum).Sum) "$What, the armor bonus with its mark"
}
Case 'a level-up and a retraining given up change nothing about the suit' {
    foreach ($n in 1..3) { Traded (Bard "buy-$n") 40 $true }; Same 1 (@(Marked (Bard 'mark').after).Count) 'the marked suit'
    foreach ($on in @(@('wear-horse', $mark, '3'), @('wear-dog', [string](Bard 'wear-dog').thing, '2'))) { $o = Bard $on[0]; Listed $o "Leather Barding: put on: AC +$($on[2])" $on[0]; Pictures $o 2; Moved $o $on[0] $on[1] '' $on[2] }
    $w = Bard 'wear-horse'; Wears $w.after 'at first'; $l = (Bard 'levelled').after; Wears $l 'after the level'
    if ([int]$l.level -le [int]$w.after.level) { throw 'The Horse did not advance.' }; Same (Held (Bard 'wear-dog').after) (Held $l) 'after the level, suits'
    $c = Bard 'cancel'; Same 'Respec' $c.during.opened 'the opened window'; Wears $c.during.open 'while the window is open'; Unmoved $c 'the retraining given up'; Same (Held $c.before) (Held $c.after) 'the retraining given up, wearers'
}
Case 'the reserve and a detachment change nothing about the suit' {
    $r = Bard 'away'; if ($r.during.reserved -ne $true -or $r.during.detached -ne $true) { throw 'The pair was not away.' }
    foreach ($n in 'reserve','rejoined','detachment') { Wears $r.during.$n $n; Same (Held $r.before) (Held $r.during.$n) "$n, wearers" }
    Unmoved $r 'the way back'; Wears $r.after 'back'
}
Case 'another shape suspends the suit and gives it back once' {
    $r = Bard 'shape'; $on = $r.during.on; if ($on.slot.polymorphed -ne $true) { throw 'The Horse took no other shape.' }
    Same (Held $r.before) (Held $on) 'in the other shape, wearers'; Same 0 @($on.armor).Count 'the armor bonus in the other shape'; Same 'not in another shape' $r.during.refusal 'the order in the other shape'
    Unmoved $r 'back in its own shape'; Wears $r.after 'back in its own shape'
}
Case 'growing and shrinking keep the suit' {
    $r = Bard 'grow'; if ([string]$r.during.on.size -ceq [string]$r.before.size) { throw 'The Horse did not grow.' }; Wears $r.during.on 'grown'; Unmoved $r 'its own size again'; Wears $r.after 'its own size again'
}
Case 'a dead companion keeps its suit, and raised it wears it once and can be ridden' {
    foreach ($who in @(@('horse','grow'),@('dog','wear-dog'))) {
        $r = Bard "raise-$($who[0])"; $was = (Bard $who[1]).after; $ride = (Bard "ridden-$($who[0])").after
        if ($r.during.dead.dead -ne $true -or $r.after.dead -ne $false -or $ride.mounted -ne $true) { throw "The $($who[0]) was not dead, raised and ridden." }
        foreach ($look in $r.during.dead, $r.after, $ride) { Same (Held $was) (Held $look) "the $($who[0]), wearers" }
        Same (Numbers $was) (Numbers $r.after) "the $($who[0]) raised"; Same (Numbers $was) (Numbers $ride) "the $($who[0]) ridden"; Same (@($was.armor) -join ',') (@($r.after.armor) -join ',') "the $($who[0]) raised, armor bonus"
    }
}
Case 'the class is lost: the very suit is back once, and the other companion''s stays on' {
    $before = Bard 'before-loss'; Wears $before.after 'before'; $look = (Bard 'lost').after; $m = Marked $look
    if ($m.worn -ne $false -or $null -ne $m.on) { throw "The marked suit is $(ConvertTo-Json $m -Compress)." }
    Same 3 @($look.suits).Count 'suits'; Same 2 @($look.suits | Where-Object { @($_.marks).Count -eq 0 }).Count 'plain suits'; Same 1 @($look.suits | Where-Object { $_.worn }).Count 'suits still worn'
    Same ([int]$before.after.returned + 1) $look.returned 'suits brought back'; Same (Numbers (Bard 'wear-dog').after) (Numbers (Bard 'dog-still').after) 'the dog'; Same (Bard 'wear-dog').after.worn.id (Bard 'dog-still').after.worn.id 'the dog''s suit'
}
Case 'the same suit goes on the new Horse, and comes back when that one is replaced' {
    $n = Bard 'wear-new'; Listed $n 'Leather Barding: put on: AC +3' 'the new Horse''s suit'; Pictures $n 2; Moved $n 'the new Horse''s suit' $mark '' '3'; if ( $n.after.unit -ceq (Bard 'wear-horse').after.unit) { throw 'No new Horse wears it.' }; Wears $n.after 'the new Horse'
    $look = (Bard 'replaced').after; $m = Marked $look; if ($m.worn -ne $false -or $null -ne $m.on -or $null -ne $look.worn -or $look.unit -ceq $n.after.unit) { throw 'The suit is not back after the replacement.' }
    Same 3 @($look.suits).Count 'suits'; Same ([int]$n.after.returned + 1) $look.returned 'suits brought back'; Same 1 @($look.suits | Where-Object { $_.worn }).Count 'suits still worn'; Whole $Run @{ lost = (Bard 'before-loss').after.unit; replaced = $n.after.unit }
}
