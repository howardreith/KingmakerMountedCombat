[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Synthetic fixture and reader checks only. Nothing here comes from the installed Call of the Wild.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
. (Join-Path $PSScriptRoot 'cavalier/CavalierInstalledOrder.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs

foreach ($id in '01','02','03','04') {
    $run = 'cav08-plan-cotw-charge-' + $id
    $selection = Get-KmcCavalierPlanSelection $run
    Check ($selection.name -ceq 'cotw-charge' -and (Get-KmcCavalierPlannedScenario $run) -ceq 'cavalier-plan' -and !(Test-KmcOwnWriter $run)) "$run is listed, read only"
}
Check ($null -ne (Reason { Get-KmcCavalierPlanSelection 'cav08-plan-cotw-charge-05' })) 'Unlisted run refused'
function Invalid-Plan([string]$Name, [scriptblock]$Edit) {
    $doc = ConvertFrom-Json -InputObject $selection.text
    & $Edit $doc
    Check ($null -ne (Reason { Assert-KmcCavalierPlanDocument $doc })) "Refuse $Name"
}
Check ($null -eq (Reason { Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject $selection.text) })) 'The reviewed plan is admitted'
Invalid-Plan 'a Ranger in another plan' { param($d) $d.name = 'lion-share' }
Invalid-Plan 'another Ranger level' { param($d) $d.actors.second.level = 5 }
Invalid-Plan 'another class' { param($d) $d.actors.second.class = 'Druid' }
Invalid-Plan 'another animal' { param($d) $d.actors.second.mount = 'RidingDog' }
Invalid-Plan 'an order for the Ranger' { param($d) $d.actors.second | Add-Member order 'Sword' }
Invalid-Plan 'no Ranger' { param($d) $d.actors.PSObject.Properties.Remove('second') }
Invalid-Plan 'other equipment' { param($d) $d.steps[1] = [pscustomobject]@{ id='arena-plain'; do='equip'; actor='second'; item='6fd0a849531617844b195f452661b2cd' } }

# The built engine accepts the same plan and step properties as the launcher.
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$engine = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost',$true)
$delivery = [Activator]::CreateInstance($kmc.GetType('KingmakerMountedCombat.Diagnostics.CavalierPlanSelection',$true))
foreach ($key in $selection.Keys) { $delivery.$key = $selection[$key] }
$document = $engine.GetMethod('PlanListed',$flags).Invoke($null,@($delivery.PSObject.BaseObject,$run))
$checked = 0
foreach ($step in $document.GetValue('steps')) { $engine.GetMethod('PlanCheckShape',$flags).Invoke($null,(,$step.PSObject.BaseObject)); $checked++ }
Check ($checked -eq 26) "Compiled engine accepts the declared steps ($checked)"

$sample = New-KmcPlanSample $kmc $run
function Read-Cotw([scriptblock]$Edit) {
    $e = ConvertFrom-Json -InputObject $sample
    $p = $e.game.cavalierIsolatedCold.combatFixture.plan
    if ($e.reports.Count) { throw ($e.reports -join ',') }
    & $Edit $p
    return Reason { Assert-KmcCavalierPlanEvidence $e.request $e.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $e.game $e.request }
}
$why = Read-Cotw {}
Check (!$why) "OFFLINE: two Ranger charges and the Sword's own. $why"
function Reject-Cotw([string]$Name, [string]$Expected, [scriptblock]$Change) {
    $why = Read-Cotw $Change
    Check ($why -and $why.Contains($Expected)) ("Refuse $Name" + $(if (!$why -or !$why.Contains($Expected)) { " ($why)" }))
}
function Roll-Of($Plan, [string]$Step) { return @($Plan.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq $Step -and $_.charge })[0] }
function Event-Of($Plan, [string]$Step, [string]$Kind) { return @($Plan.events | Where-Object { $_.k -ceq $Kind -and $_.step -ceq $Step })[0] }
# the companions
foreach ($when in 'actors','finish') {
    function Pets($Plan) { if ($when -ceq 'actors') { $Plan.actors.second.companions } else { $Plan.finish.companions } }
    Reject-Cotw "$when, another choice" 'mixed companion choice' { param($p) (Pets $p).choice = '0'*32 }
    Reject-Cotw "$when, a fighter with a companion" 'fighter accepted' { param($p) (Pets $p).fighter = $true }
    Reject-Cotw "$when, the Ranger refused" 'second companion filter' { param($p) (Pets $p).second.admitted = $false }
    Reject-Cotw "$when, the Sword refused" 'rider companion filter' { param($p) (Pets $p).rider.admitted = $false }
    Reject-Cotw "$when, stacked companion levels" 'second rank' { param($p) (Pets $p).second.rank = 4 }
    Reject-Cotw "$when, a second pet" 'rider owned pets' { param($p) (Pets $p).rider.ownedPets = 2 }
    Reject-Cotw "$when, a second pet grant" 'rider pet grants' { param($p) (Pets $p).rider.addPetFacts = 2 }
    Reject-Cotw "$when, exchanged Horses" 'spawned Horse' { param($p) $x = Pets $p; $x.rider.spawned = $x.second.spawned }
    Reject-Cotw "$when, a foreign master" 'Horse master' { param($p) $x = Pets $p; $x.second.pet.master = $x.rider.id }
    Reject-Cotw "$when, a pet below its level" 'Horse level' { param($p) (Pets $p).rider.pet.characterLevel = 2 }
}
Reject-Cotw 'no companions at the end' 'companions' { param($p) $p.finish.PSObject.Properties.Remove('companions') }
# the Ranger's own build
Reject-Cotw 'a Cavalier level' 'Ranger Cavalier levels' { param($p) $p.actors.second.sheet.cavalier = 1 }
Reject-Cotw 'an order' 'Ranger has an order' { param($p) $p.actors.second.sheet.orders = @('Sword') }
Reject-Cotw 'a foreign class level' 'Ranger progression' { param($p) $p.actors.second.ranger.levels[2].class = 'CavalierClass' }
Reject-Cotw 'a missing level' 'Ranger level count' { param($p) $p.actors.second.ranger.levels = @($p.actors.second.ranger.levels[0..2]) }
Reject-Cotw 'changed hands' 'Ranger handsRestored' { param($p) $p.actors.second.ranger.handsRestored = $false }
# the augmented Charge of each rider
foreach ($pair in @('charge-plain','second'),@('charge-marked','second'),@('charge-sword','rider')) {
    $step = $pair[0]; $who = $pair[1]
    Reject-Cotw "$step, the stock graph" 'augmented graph' { param($p) (Roll-Of $p $step).chargePath.surface = 'native-base' }
    Reject-Cotw "$step, no observation" 'chargePath' { param($p) (Roll-Of $p $step).PSObject.Properties.Remove('chargePath') }
    Reject-Cotw "$step, another owner" 'root owner' { param($p) (Roll-Of $p $step).chargePath.owner = $p.units.main.id }
    Reject-Cotw "$step, an inactive root" 'active root' { param($p) (Roll-Of $p $step).chargePath.active = $false }
    Reject-Cotw "$step, a lost action" 'augmented actions' { param($p) $c = (Roll-Of $p $step).chargePath; $c.children = @($c.children[0..1]) }
    Reject-Cotw "$step, exchanged armor" 'stock armor' { param($p) $c = (Roll-Of $p $step).chargePath; $c.armor = -2 - $c.armor }
    Reject-Cotw "$step, a doubled bonus" 'stock source count' { param($p) (Roll-Of $p $step).chargePath.stockSources = @(2,2) }
    Reject-Cotw "$step, another buff" 'charge buff lifetime' { param($p) (Roll-Of $p $step).chargePath.instance += 5000 }
    Reject-Cotw "$step, a buff that stays" 'charge buff lifetime' { param($p) $i = (Roll-Of $p $step).chargePath.instance; $e = @($p.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $i })[0]; $e.instance += 5000 }
    Reject-Cotw "$step, a charge on foot" 'mounted charge' { param($p) (@($p.steps | Where-Object id -ceq $step)[0]).result.mounted = $false }
}
Reject-Cotw 'the Cavalier bonus on the Ranger' 'Cavalier attack sources' { param($p) $r = Roll-Of $p 'charge-marked'; $r.sources = @($r.sources) + [pscustomobject]@{ s='CavalierChargeFeature:x'; v=2; d='None' } }
Reject-Cotw 'no Cavalier bonus on the Sword' 'Cavalier attack sources' { param($p) $r = Roll-Of $p 'charge-sword'; $r.sources = @($r.sources | Where-Object { $_.s -cnotlike 'CavalierChargeFeature:*' }) }
Reject-Cotw 'a borrowed attack bonus' 'Ranger attack comparison' { param($p) (Roll-Of $p 'charge-marked').bonus += 2 }
Reject-Cotw 'a borrowed damage bonus' 'Ranger damage comparison' { param($p) (Event-Of $p 'charge-marked' 'weapon').additional += 3 }
Reject-Cotw 'an unmarked comparison' 'the active Sword mark' { param($p) $s = @($p.steps | Where-Object id -ceq 'charge-marked')[0]; foreach ($u in $s.before) { if ($u.unit -ceq 't-marked') { $u.buffs = @() } } }
Reject-Cotw 'a Cavalier threatening the control target' 'Cavalier participation' { param($p) $a = Event-Of $p 'charge-plain' 'attack'; $a.threats = @($a.threats) + 'rider' }
Reject-Cotw 'a Cavalier acting in the control' 'Cavalier participation' { param($p) @($p.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.step -ceq 'charge-plain' })[0].unit = 'ownerMount' }

# Q12.versions: the order of the partners as the loader itself recorded it.
function New-Inventory {
    $mods = @(@('CallOfTheWild','1.14.4c-2.1'),@('KingmakerGunslinger','0.0.140'),@('Other','1.0'),@('KingmakerMountedCombat','0.2.24'),@('ProperFlanking2','1.2.3-2.1') |
        ForEach-Object { [pscustomobject]@{ id=$_[0]; version=$_[1]; enabled=$true; active=$true } })
    $dlls = @(@('UnityModManager','54059519-2754-445a-b5ee-fdb9326336e2','63e5baf7b1738e4091b5fd17ccb738ecdb4d1dbf246061dfd55dc52835d52691'),
        @('CallOfTheWild','8caab254-aacf-4811-8093-44b9184e6e53','4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915'),
        @('KingmakerGunslinger','842d73db-a49f-459f-9b47-ca80cf0f273a','00ef67570d30e4ff9c54a2ad2027393660436d5724bcee2bb99e4c5718e966fd'),
        @('ProperFlanking20','980f03cb-a29f-4ed1-9903-086f5ab23328','b12baf538f0568b51c3b0e26d8d061d0cc3ad61a18b3e63c8b008c439b8a2666') |
        ForEach-Object { [pscustomobject]@{ name=$_[0]; mvid=$_[1]; sha256=$_[2]; dynamic=$false } })
    return [pscustomobject]@{ capturedInNativeProcess=$true; modEntries=$mods; loadedAssemblies=$dlls }
}
function Order-Case([string]$Name, [bool]$Expected, [scriptblock]$Edit) { $i = New-Inventory; & $Edit $i; Check ((Test-KmcCavalierInstalledOrder $i '0.2.24') -eq $Expected) "Installed order: $Name" }
Order-Case 'the recorded partners' $true {}
Order-Case 'an exchanged pair' $false { param($i) $m = $i.modEntries; $m[0],$m[1] = $m[1],$m[0] }
Order-Case 'a missing partner' $false { param($i) $i.modEntries = @($i.modEntries | Where-Object id -cne 'ProperFlanking2') }
Order-Case 'a repeated partner' $false { param($i) $i.modEntries += $i.modEntries[0] }
Order-Case 'another version of this mod' $false { param($i) $i.modEntries[3].version = '0.2.23' }
Order-Case 'an inactive partner' $false { param($i) $i.modEntries[1].active = $false }
Order-Case 'another partner build' $false { param($i) $i.loadedAssemblies[1].sha256 = '0'*64 }
Order-Case 'an offline list' $false { param($i) $i.capturedInNativeProcess = $false }
Write-Output "TOTAL PASS=$script:pass FAIL=$script:fail"
if ($script:fail -or !$script:pass) { exit 1 }
