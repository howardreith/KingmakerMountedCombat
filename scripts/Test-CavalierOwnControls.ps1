[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierOwn.ps1')

# Synthetic controls only. Read identities from the same service the diagnostic host uses.
$source = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Integration/NativeMountedControlService.cs'))
function Lease([string]$Kind) {
    $field = if ($Kind -ceq 'MountCompanion') { 'Mount' } else { $Kind }
    $match = [regex]::Match($source, ('\b' + $field + 'AbilityGuid = "([a-f0-9]{32})"'))
    if (!$match.Success) { throw "Missing control identity for $Kind" }
    [pscustomobject]@{ kind = $Kind; guid = $match.Groups[1].Value; desired = $true; count = 1 }
}
function Owner([string]$Id, [string[]]$Kinds) {
    [pscustomobject]@{ unit = $Id; facts = @(foreach ($kind in $Kinds) { Lease $kind }) }
}
$riding = @('Dismount','RiderPrimary','MountPrimary','MountedCharge','MountState')
$onFoot = @('MountCompanion','MountState')
$fixture = [pscustomobject]@{
    game = @{ movementExperimentEnabled = $true; shippedPairedActivationEnabled = $true }
    holder = @{
        party = @{
            first = @{ units = @(@{ id = 'A'; pet = 'AA' }, @{ id = 'B'; pet = 'BB' }, @{ id = 'C'; pet = 'CC' }, @{ id = 'D'; pet = $null }) }
            final = @{ pairs = @(@{ state = 'Mounted'; rider = 'A'; mount = 'AA' }) }
        }
        controlOwners = @((Owner A $riding), (Owner B $onFoot), (Owner C $onFoot), (Owner D @()))
    }
} | ConvertTo-Json -Depth 12
$script:passed = 0
function Verify([string]$Name, [scriptblock]$Change, [bool]$Accept = $false) {
    $f = ConvertFrom-Json -InputObject $fixture
    & $Change $f $f.holder.controlOwners[0]
    $errorText = ''
    try { Assert-KmcOwnControlLeases $f.game $f.holder } catch { $errorText = $_.Exception.Message }
    if (($errorText -eq '') -ne $Accept -or ($errorText -and $errorText -cnotmatch 'OWN')) { throw "$Name unexpected result ($errorText)" }
    $script:passed++
    "PASS $Name $errorText"
}
Verify 'exact owners and mounted rider' {} $true
Verify 'reordered controls' { param($f,$r) [array]::Reverse($r.facts) } $true
foreach ($kind in $riding) {
    Verify "missing $kind" { param($f,$r) $r.facts = @($r.facts | Where-Object kind -CNE $kind) }
    Verify "wrong $kind identity" { param($f,$r) ($r.facts | Where-Object kind -CEQ $kind).guid = 'a' * 32 }
}
Verify 'extra riding control' { param($f,$r) $r.facts += Lease MountCompanion }
Verify 'repeated helper in place of another' { param($f,$r) $r.facts[1] = $r.facts[2] }
Verify 'helper on another owner' { param($f) $f.holder.controlOwners[1].facts += Lease RiderPrimary }
Verify 'ability on bystander' { param($f) $f.holder.controlOwners[3].facts += Lease MountState }
Verify 'duplicate owner' { param($f) $f.holder.controlOwners[1].unit = 'C' }
Verify 'missing owner' { param($f) $f.holder.controlOwners = $f.holder.controlOwners[0,1,3] }
Verify 'wrong rider' { param($f) $f.holder.party.final.pairs[0].rider = 'B' }
Verify 'paired controls off' { param($f) $f.game.shippedPairedActivationEnabled = $false }
Verify 'movement off' { param($f) $f.game.movementExperimentEnabled = $false }
"CAVALIER OWN LEASES PASS=$script:passed FAIL=0"
