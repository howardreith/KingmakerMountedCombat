param($Run)
# Both squares of the capital, by the game's own test starts (RuntimeAutomationHost.BardingTravel.cs). It says who stands there and how a player gets at them; it is no played
# campaign, and nothing here proves the capital's own change from the one to the other.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
# The suits and every other armor, one by one. Not the gold: a test start may give some.
function Carried($Look) { return "$(Worn $Look 'id') $(Suits $Look) $(Armors $Look)" }
function Got([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$home0 = 'c49315fe499f0e5468af6f19242499a2'; $areas = @{ village = '0eed7a8820af0c549a7eee0a6bd1feb9'; stone = '1544f37490679e4459c458199ed47240' }; $starts = @{ village = 'c49315fe499f0e5468af6f19242499a2'; stone = '0eed7a8820af0c549a7eee0a6bd1feb9' }
function Came([string]$Id, [string]$From, [string]$To) { $r = Got $Id; Same "$From>$To>$To" "$($r.from)>$($r.to)>$($r.area)" "$Id, the journey"; Same 'None/1/0' "$($r.autoSave)/$($r.loads)/$($r.writes)" "$Id, saves and loads" }
function Smith([string]$Name) {
    Came $Name $starts[$Name] $areas[$Name]; $q = (Got "$Name-square").square; Same "$($areas[$Name])/True/True" "$($q.area)/$($q.capital)/$($q.kingdom)" "$Name, the square"
    $s = @($q.smith); Same 1 $s.Count "$Name, smiths"; if ($s[0].conscious -ne $true -or $s[0].hostile -ne $false -or $s[0].dialog -ne $true) { throw "$Name`: the smith is not to be spoken to: $(ConvertTo-Json $s[0] -Compress)" }
    Same $true $q.smithTable "$Name, his own table"; $w = Got "$Name-smith"; Same 'Success' $w.result "$Name, the walk to him"; if ([double]$w.left -gt 0.6) { throw "$Name`: the walk ended $($w.left) m short." }; Pictures $w 1
    # His own place is behind his table, where nobody walks. A talk or a trade begins two metres away (the game's own distance for it), and there the walk has to end.
    $n = @((Got "$Name-irlene").square.smith | Where-Object { [string]$_.id -ceq [string]$s[0].id }); Same 1 $n.Count "$Name, the smith after the walk"; if ([double]$n[0].distance -gt 2 -or $n[0].dialog -ne $true) { throw "$Name`: the walk ended $($n[0].distance) m from the smith." }
    "    $Name`: smith at $(@($s[0].at) -join ', '), walked in $($w.seconds) s"
}
function Room([string]$Name) {
    $q = (Got "$Name-square").square; Same 1 @($q.place).Count "$Name, Irlene's place"; Same 0 @($q.irlene).Count "$Name, Irlene before her shop"
    if (@($q.spots).Count -lt 1) { throw "$Name`: no free place among $($q.tried)." }; $w = Got "$Name-spot"; Same 'Success' $w.result "$Name, the walk there"; if ([double]$w.left -gt 0.6) { throw "$Name`: the walk ended $($w.left) m short." }; Pictures $w 1
    $i = (Got "$Name-irlene").square; Same 1 @($i.irlene).Count "$Name, Irlene"; if (@($i.spots).Count -lt 1) { throw "$Name`: no free place beside her." }
    foreach ($spot in @($q.spots) + @($i.spots)) { if ([double]$spot.nearest -lt 1.5) { throw "$Name`: a place $($spot.nearest) m from somebody." } }
    "    $Name`: $(@($q.spots).Count) places without her, $(@($i.spots).Count) with her, the first at $(@($q.spots[0].at) -join ', '), $(@($q.horses).Count) horses"
}
Case 'the village square has its smith, and a player walks up to him' { Smith 'village' }
Case "near Irlene's place in the village there is room for another, with her and without her" { Room 'village' }
Case 'the stone square has its smith, and a player walks up to him' { Smith 'stone' }
Case "near Irlene's place in the stone square there is room for another, with her and without her" { Room 'stone' }
Case 'the Horse comes home in its suit' {
    Came 'home' $areas.stone $home0; Traded (Got 'buy') 40 $true; Moved (Got 'wear') 'the suit' ([string](Got 'buy').thing) '' '2'; $was = (Got 'leaving').after; $is = (Got 'back').after
    Same (Numbers $was) (Numbers $is) 'the Horse at home'; Same (Carried $was) (Carried $is) 'its suit at home'; Same $true (Got 'ridden').after.mounted 'ridden again'; Same (Carried $was) (Carried (Got 'ridden').after) 'its suit ridden again'
    Moved (Got 'off') 'taking it off' '' ([string](Got 'buy').thing) ''
}
