[CmdletBinding()]
param()
# The reader of a painted rider (scripts/runtime/RiderDrawnChecks.ps1), tried without the game on a sound look and on looks that must be refused. Nothing here is native evidence.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RiderDrawnChecks.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return '' } catch { return $_.Exception.Message } }
function New-Row([scriptblock]$Change = {}) {
    $row = ConvertFrom-Json '{"result":{"seat":[{"rider":"rider","mounted":true,"hover":false,"highlightedBefore":false,"highlighted":false,"companion":"AnimalCompanionUnitSmilodon","buffs":[],
      "facts":{"viewVisible":true,"nested":true,"mountListsRider":0,
        "parts":[{"name":"body","enabled":true,"active":true,"seen":true,"vertices":9000,"materials":[{"dissolveOn":false,"dissolve":0,"petrified":false,"alpha":1}]}],
        "rider":{"read":true,"materials":1,"ofBody":1,"savedDissolving":0,"savedDissolve":0,"dissolves":0},
        "mount":{"read":true,"materials":2,"ofBody":0,"savedDissolving":0,"savedDissolve":0,"dissolves":0}},
      "views":[{"yaw":90,"points":2000000,"painted":60000,"outline":0,"noise":10,"blockedBy":null,"behind":0,"file":"movement-visuals/sprint5-drawn-a-90.png"},
               {"yaw":270,"points":2000000,"painted":50000,"outline":0,"noise":10,"blockedBy":null,"behind":0,"file":"movement-visuals/sprint5-drawn-a-270.png"}]}]}}'
    & $Change $row.result.seat[0] $row | Out-Null
    return $row
}
$before = Get-RiderDrawn (New-Row) 'before'
function Painted([scriptblock]$Change) { Reason { Assert-RiderPainted (Get-RiderDrawn (New-Row $Change) 'look') $before 'look' } }
Check ((Painted {}) -ceq '') 'a sound rider is painted'
Check ((Painted { param($s) foreach ($v in $s.views) { $v.painted = 40000; $v.outline = 9000 } }) -ceq '') 'a painted rider with an outline is painted'
Check ((Painted { param($s) foreach ($v in $s.views) { $v.painted = 300; $v.outline = 9000 } }) -clike '*not painted*') 'an outline over an empty saddle is refused'
Check ((Painted { param($s) foreach ($v in $s.views) { $v.painted = 0 } }) -clike '*not painted*') 'gear alone is refused (the body changes no point)'
Check ((Painted { param($s) $s.views[1].painted = 20000 }) -clike '*not painted*270*') 'a rider lost from one side is refused'
Check ((Painted { param($s) $s.views[0].painted = 30000 }) -clike '*not painted*90*') 'a displaced or half-drawn body is refused against its own healthy look'
Check ((Painted { param($s) $s.facts.parts[0].materials[0].dissolveOn = $true; $s.facts.parts[0].materials[0].dissolve = 1 }) -clike '*still dissolved*') 'a body left dissolved is refused'
Check ((Painted { param($s) $s.facts.parts[0].enabled = $false }) -clike '*switched off*') 'a body switched off is refused'
Check ((Painted { param($s) $s.facts.parts = @() }) -clike '*no body at all*') 'no body is refused'
Check ((Painted { param($s) $s.facts.viewVisible = $false }) -clike '*hides the rider*') 'a rider the game hides is refused'
Check ((Painted { param($s) $s.views = @($s.views[0]) }) -clike '*its two views*') 'a missing view is refused'
Check ((Painted { param($s) $s.PSObject.Properties.Remove('views') }) -clike '*no samples*') 'a look without samples is refused'
Check ((Painted { param($s) $s | Add-Member NoteProperty error 'X: broken' }) -clike '*X: broken*') 'a failed look is refused'
Check ((Painted { param($s) $s.views[0].noise = 30000 }) -clike '*itself moved*') 'a moving picture is refused'
Check ((Painted { param($s, $r) $r.result.seat = @() }) -clike '*no single look*') 'no look is refused'
Check ((Painted { param($s) $s.views[1].yaw = 90 }) -clike '*its two views*') 'one side seen twice is refused'
Check ((Painted { param($s) $s.views[1].blockedBy = 'Somebody' }) -clike '*stands before*') 'a mounted rider somebody hides is no evidence'
Check ((Painted { param($s) $s.views[0].behind = 30000; $s.views[0].painted = 0 }) -clike '*stands before*') 'a rider behind a wall is no evidence, and no vanished rider'
Check ((Painted { param($s) $s.mounted = $false; $s.views[1].blockedBy = 'Horse'; $s.views[1].painted = 0 }) -ceq '') 'a rider on foot needs one clear side'
function Place([scriptblock]$Change, [bool]$Mounted = $true) { Reason { Assert-RiderPlace (Get-RiderDrawn (New-Row $Change) 'look') 'Smilodon' $Mounted 'look' } }
Check ((Place {}) -ceq '') 'a rider on the Smilodon is accepted'
Check ((Place { param($s) $s.companion = 'Horse' }) -clike '*not a Smilodon*') 'another animal is refused'
Check ((Place { param($s) $s.facts.nested = $false }) -clike '*not in the saddle*') 'a rider beside the mount is no mounted rider'
Check ((Place {} $false) -clike '*still in the saddle*') 'a mounted rider is not on foot'
function Veiled([scriptblock]$Change) { Test-RiderVeiled (Get-RiderDrawn (New-Row $Change) 'look') }
Check (-not (Veiled {}) -and -not (Veiled { param($s) $s.facts.parts[0].materials[0].alpha = $null }) -and -not (Veiled { param($s) $s.facts.parts[0].materials[0].petrified = $true })) 'a sound body, one without a tint and a petrified one are not veiled'
Check ((Veiled { param($s) $s.facts.parts[0].materials[0].alpha = 0.4 }) -and (Veiled { param($s) $s.facts.parts[0].materials[0].dissolveOn = $true })) 'a faint or dissolving body is veiled'
function Apart([scriptblock]$Change) { Reason { Assert-RiderApart (Get-RiderDrawn (New-Row $Change) 'look') 'look' } }
Check ((Apart {}) -ceq '') 'a mount that holds none of the rider is accepted'
Check ((Apart { param($s) $s.facts.mount.ofBody = 1 }) -clike '*holds 1 materials*') "a mount that holds the rider's material is refused"
Check ((Apart { param($s) $s.facts.mountListsRider = 4 }) -clike '*4 parts*') "a mount that lists the rider's parts is refused"
Check ((Apart { param($s) $s.facts.mount = $null }) -clike '*not read*') 'an unread mount is refused'
Check ((Apart { param($s) $s.facts.mount.materials = 0 }) -clike '*says nothing*') 'an empty list is no evidence'
function Saved([scriptblock]$Change = {}, [bool]$Arrival = $false) {
    $r = ConvertFrom-Json '{"injected":true,"arrival":false,"save":{"suspendedAt":99,"shownAt":100,"endedAt":110,"seatedAt":110,"seatedHidden":true},"changes":[{"f":110,"nested":true,"visible":false,"mountVisible":false,"mountGathered":0,"riderFades":0},{"f":111,"nested":true,"visible":true,"mountVisible":true,"mountGathered":1,"dissolving":3,"riderFades":1},{"f":126,"nested":true,"visible":true,"mountVisible":true,"mountGathered":1,"dissolving":0,"riderFades":0}]}'
    $r.arrival = $Arrival; & $Change $r | Out-Null; Reason { Assert-RiderAutosave $r 'save' $Arrival }
}
Check ((Saved {} $true) -ceq '') 'an arrival is accepted'
Check ((Saved { param($r) $r.changes[1].mountGathered = 0 } $true) -clike '*nothing was tried*') 'an arrival without a gathering during the fade proves nothing'
Check ((Saved { param($r) $r.changes[0].mountGathered = 1 } $true) -clike '*nothing was tried*') 'a gathering before the fade proves nothing'
Check ((Saved { param($r) $r.changes = @($r.changes[1], $r.changes[2]) } $true) -clike '*does not begin*') 'a record that missed the first frame is refused'
Check ((Saved { param($r) $r.changes[2].riderFades = 1 } $true) -clike '*did not end*') 'a fade that never ends is refused'
Check ((Saved { param($r) $r | Add-Member NoteProperty error 'X: broken' } $true) -clike '*X: broken*') 'a broken record is refused'
Check ((Saved { param($r) $r.arrival = $false } $true) -clike '*another kind*') 'a save without an arrival is no arrival'
Check ((Saved { param($r) $r.save.seatedHidden = $false } $true) -clike '*before it was shown*') 'a pair put back too late is refused'
Check ((Saved { param($r) $r.changes[1].nested = $false } $true) -clike '*before it was shown*') 'a pair apart during the fade is refused'
Check ((Saved) -ceq '') 'an automatic save with its fade is accepted'
Check ((Saved { param($r) $r.save.endedAt = 101 }) -clike '*no automatic save*') 'a save that hid nobody for long enough is refused'
Check ((Saved { param($r) $r.changes[1].riderFades = 0 }) -clike '*never faded in*') 'a save without a fade is refused'
Check ((Saved { param($r) $r.changes[2].visible = $false }) -clike '*did not show*') 'a pair left hidden is refused'
Write-Output ('RIDER DRAWN PASS=' + $script:pass + ' FAIL=' + $script:fail)
if ($script:fail -ne 0) { exit 1 }
