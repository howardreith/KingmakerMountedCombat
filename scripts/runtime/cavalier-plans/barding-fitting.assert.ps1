param($Run)
# The list of suits as a player uses it (RuntimeAutomationHost.BardingPlan.cs). What a player sees is judged by eye from the pictures.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Seen([string]$What) { return @((Bard 'pages').seen | Where-Object { $_.what -ceq $What })[0] }
Case 'the cancelled exchange leaves everything as it was' {
    $r = Bard 'keep'; Asked $r 'Leather Barding' 'Breastplate Barding'; Unmoved $r 'the cancelled exchange'
    if ($r.done -ne $false -or (Worn $r.after 'item') -cnotlike "*:$KmcLeatherSuit") { throw 'The Horse does not keep its leather suit.' }
}
Case 'the confirmed exchange puts one suit on and gives the other back' {
    $r = Bard 'swap'; Asked $r 'Leather Barding' 'Breastplate Barding'
    if ($r.done -ne $true -or (Worn $r.after 'item') -cnotlike "*:$KmcBreastplateSuit") { throw 'The breastplate is not worn.' }
    Same 2 @($r.after.suits).Count 'suits'; Same 1 @($r.after.suits | Where-Object { $_.worn }).Count 'worn suits'; Same ([int]$r.before.ac + 4) $r.after.ac 'armor class'; Same $r.before.money $r.after.money 'gold'
}
Case 'every portrait shows its own list once, also after the window was closed and opened again' {
    foreach ($visit in 0,1) {
        $h = Seen "rider$visit"; if ($null -ne $h.shown -or $h.lists -ne 0 -or $h.buttons -ne 0 -or $h.openers -ne 0) { throw "The rider's page of visit $visit has a list." }
        $a = Seen "animal$visit"; if ($a.shown -cne $a.on -or $a.lists -ne 1 -or $a.openers -ne 0) { throw "The animal's page of visit $visit has $($a.lists) lists." }
        Same 'Barding / Breastplate Barding: worn, take off / Leather Barding: put on: AC -4, speed +15' ($a.rows -join ' / ') "visit $visit"; Same 3 $a.buttons "visit $visit, buttons"; Same 2 $a.pictures "visit $visit, pictures"
    }
    if (-not @((Bard 'pages').tooltip | Where-Object { [string]$_ -clike '*Breastplate Barding*' }).Count) { throw "The tooltip says $((Bard 'pages').tooltip -join ' / ')." }
}
Case 'a long list turns its pages, and a smaller interface shows the same rows' {
    $p = Bard 'pages'; Pictures $p 3; Unmoved $p 'looking'; if ($p.next.reached -ne $true) { throw 'The next page cannot be reached.' }
    $one = Seen 'long'; Same 9 $one.buttons 'the first page'; Same 7 $one.pictures 'its suits'; Same 'More suits (1/2)' @($one.rows)[-1] 'its last row'
    $two = Seen 'turned'; Same 5 $two.buttons 'the second page'; Same 3 $two.pictures 'its suits'; Same 'More suits (2/2)' @($two.rows)[-1] 'its last row'
    Same ($one.rows -join '/') ((Seen 'small').rows -join '/') 'the small interface'
}
Case 'an animal too young to be ridden wears a suit of its own' {
    $r = Bard 'young'; Offered $r 'Leather Barding' 'the suit'; Pictures $r 2; if ($r.done -ne $true) { throw 'The suit did not go on.' }
    Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same (Numbers (Bard 'swap').after) (Numbers (Bard 'horse-still').after) 'the Horse beside it'
    Same (Numbers $r.before) (Numbers (Bard 'young-off').after) 'the young animal without the suit'; Same 0 @((Bard 'off').after.suits | Where-Object { $_.worn }).Count 'worn suits at the end'
}
