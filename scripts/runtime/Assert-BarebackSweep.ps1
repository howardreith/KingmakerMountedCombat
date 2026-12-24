param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# One rig after another on the same stock Bear or Boar (cavalier-plans/bearboar-*-rigs.json and bearboar-*-bodies.json).
# $Profile is the Medium profile for the Medium bodies, or 'small' for the Small rigs, whose profile follows each skeleton.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$seen = @{}; $first = $null
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' })) {
    $key = ([string]$step.id).Substring(5); $parts = $key.Split('-')
    $name = "$($parts[0]) $($parts[1]) preset $($parts[2])" + $(if ($parts.Count -gt 3) { ' left-handed' })
    Case $name {
        $row = Get-BarebackSeat $Run $step.id
        $ownSize = if ($Profile -ceq 'small') { 'Small' } else { 'Medium' }
        [void](Test-BarebackRule $row $step.id $Species $PetUnit $ownSize)
        $own = if ($Profile -ceq 'small') { Get-BarebackSmallProfile $row $Species } else { $Profile }
        Assert-BarebackSeated $row $step.id $own
        # The body the plan asked for, by race, sex and handedness; each native skeleton once.
        if ([string]$row.rig.race -cnotlike "*$($parts[0])*" -or ([string]$row.rig.gender).ToLowerInvariant() -cne $parts[1] -or [bool]$row.rig.mirror -ne ($parts.Count -gt 3)) { throw "$($step.id) seats $($row.rig.race) $($row.rig.gender), mirror $($row.rig.mirror)." }
        $identity = [string]$row.rig.skeleton + $(if ($row.rig.mirror) { ':left' })
        if ($seen.ContainsKey($identity)) { throw "$($step.id) repeats the skeleton $identity of $($seen[$identity])." }; $seen[$identity] = $step.id
        [void](Get-BarebackShots $Run $step.id 4)
        if ((Get-KmcPlanRow $Run ('off-' + $key)).result.dismounted -ne $true) { throw "$($step.id) did not dismount by the ordinary control." }
    }
}
if ((Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$' -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
