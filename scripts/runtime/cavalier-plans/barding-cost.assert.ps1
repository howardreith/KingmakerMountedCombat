param($Run)
# What suited animals cost (docs/missions/barding/SPRINT-06-PLAYABLE.md): three windows with the suits and three without, in turn, in one run. The numbers are printed for the report; only a
# difference that a player could notice fails.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
. (Join-Path $PSScriptRoot '../BardingWindows.ps1')
$read = Read-Windows
Case 'two suits are bought, worn whenever they should be, and are there at the end' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true
    foreach ($k in '1','2','3','trip') {
        foreach ($x in "wear-$k", "wear-other-$k") { $r = Bard $x; if ($null -ne $r.before.worn -or $null -eq $r.after.worn) { throw "$x put nothing on." } }
        foreach ($x in "off-$k", "off-other-$k") { $r = Bard $x; if ($null -eq $r.before.worn -or $null -ne $r.after.worn) { throw "$x took nothing off." } }
    }
    Stand (Bard 'end').after.suits "${KmcLeatherSuit}x1,${KmcLeatherSuit}x1" 'the bags at the end'
    # Two animals, each the one its step names, and nothing else changes in all that time.
    if ([string]$Run.units.riderMount.id -ceq [string]$Run.units.ownerMount.id) { throw 'The two animals are one.' }; Accounted $Run
}
Case 'every window counted its frames and its memory' { Whole-Windows $read; Struck $read @('bare-1','bare-2','bare-3','worn-1','worn-2','worn-3' | ForEach-Object { "fight-$_" }) }
Case 'standing, a page and a fight cost with the suits what they cost without them' { Same-Cost $read 'bare' 'worn' 'the suits' }
Case 'the journeys are timed' {
    foreach ($k in 'warm','bare','worn') { $t = @(foreach ($way in 'village','home') { [double](Bard "$way-$k").seconds }); if (@($t | Where-Object { $_ -le 0 }).Count) { throw "The journey $k took no time." }; "    ${k}: to the capital $($t[0].ToString('F1')) s, home $($t[1].ToString('F1')) s" }
}
