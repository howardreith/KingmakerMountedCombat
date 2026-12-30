# What must hold of armor drawn on an animal (BardingAppearanceService.cs), for every plan that looks at it. Needs BardingChecks.ps1.
# One armor, whole and in its look, on the animal's own bones, in its view's own list; nothing of it for a coat.
function One($D, [string]$Look, [string]$What) {
    Same 1 $D.count "$What, armors"; Same $Look $D.due "$What, the look it is due"; Same $Look (Get-KmcPlanField $D 'style') "$What, the look it has"
    foreach ($f in 'adopted','seen','layer','bones','marked') { Same $true $D.$f "$What, $f" }; Same "KMC_Barding_$($Look.Split('/')[1])" $D.picture "$What, its surface"
    Coat $D $What; $a = @($D.armorBox); $c = @($D.coatBox); if ($a.Count -ne 6 -or $c.Count -ne 6) { throw "$What has no size." }
    # It covers the trunk and stays near it: nowhere more than a hand outside the animal, and at least half as wide as the animal.
    foreach ($i in 0..2) { if ($a[$i] -lt $c[$i] - 0.12 -or $a[$i + 3] -gt $c[$i + 3] + 0.12) { throw "$What stands out of the animal ($($a -join ', ') against $($c -join ', '))." } }
    if ($a[3] - $a[0] -lt 0.5 * ($c[3] - $c[0]) -or $a[5] - $a[2] -lt 0.25 * ($c[5] - $c[2])) { throw "$What is too small for the animal ($($a -join ', ') against $($c -join ', '))." }
}
function Coat($D, [string]$What) { if ($null -eq $D.coat) { throw "$What has no coat." }; Same $false $D.coat.armor "$What, armor taken for a coat"; Same $true ($D.coat.points -gt 500) "$What, a whole coat" }
function None($D, [string]$What) { Same 0 $D.count "$What, armors"; Same '' (Get-KmcPlanField $D 'style') "$What, a look"; Coat $D $What }
# The armor against the rider's drawn body, by the test host's own question, which must find a panel that nobody cut open for the legs.
function Apart($R, [string]$What) {
    $r = Get-KmcPlanField $R 'rider'; if ($null -eq $r -or $r.bodies -lt 1 -or $r.unread) { throw "$What does not say how the armor stands to its rider." }
    if ($r.worn.deep -gt 0.01 * $r.points -or $r.worn.deepest -gt 0.06) { throw "${What}: $($r.worn.deep) points of the armor are inside the rider, the deepest $($r.worn.deepest) m." }
    # That panel goes through a leg and must be found, or the question finds nothing.
    if ($r.uncut.deep -le $r.worn.deep + 10 -or $r.uncut.deepest -le 0.02) { throw "${What}: the question does not find a panel that goes through the legs ($($r.uncut.deep) points)." }
    "    ${What}: $($r.worn.inside) of $($r.points) points inside the rider, $($r.worn.deep) of them deep; an uncut panel $($r.uncut.deep)"
}
# The seat with armor and without: the same body is measured, and the rider sits where they sat.
function Sits($With, $Without, [string]$What) {
    foreach ($s in $With, $Without) { if ($null -eq $s) { throw "${What}: nobody rides." }; Same 0 $s.lost "$What, bodies nobody could read" }
    foreach ($f in 'skins','triangles') { Same $Without.$f $With.$f "$What, the body the seat is measured on, $f" }
    foreach ($b in 'Pelvis','L_foot','R_foot') { foreach ($i in 0..2) { $far = [Math]::Abs([double]@($With.bones.$b)[$i] - [double]@($Without.bones.$b)[$i]); if ($far -gt 0.05) { throw "${What}: the rider's $b is $($far.ToString('F3')) away from where it is without armor." } } }
}
