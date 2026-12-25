[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierOwn.ps1')
$script:passed=0
function Deny-Grant([scriptblock]$Change, [string]$Why) {
    $after = New-GrantFixture
    & $Change $after
    $problem = ''
    try { Assert-KmcOwnOrigins $before $after 'load' } catch { $problem=$_.Exception.Message }
    if (!$problem -or $problem -cnotmatch $Why) { throw "Expected rejection ($Why), got $problem." }
    $script:passed++
}
function New-GrantFixture {
    @{id='A';features=@("$feature`:1");toggles=@();origins=,@($feature,1,$source,@())}
}
$examples = @(
    @('GiantAncestery:d9969457005644ccb06bb6ee5e618f6c','AlternativeRacialTraitsSelection0HumanRace:be2a58faae6f480cb2458d755548f4a00HumanRace'),
    @('HeartoftheFey:4afdad55a60a4eafa598a320ddebcabf','AlternativeRacialTraitsSelection0HumanRace:be2a58faae6f480cb2458d755548f4a00HumanRace'),
    @('FleetOfFoot:69729a2a79e640ffa238bb489d6b2eb0','AlternativeRacialTraitsSelection0HalflingRace:be2a58faae6f480cb2458d755548f4a00HalflingRace'),
    @('FeyThoughtsBaseFeatureHalfling:e3a4d3b93a2c42d68d42c0b878abb2d3','AlternativeRacialTraitsSelection1HalflingRace:be2a58faae6f480cb2458d755548f4a01HalflingRace')
)
foreach ($example in $examples) {
    $feature,$source = $example
    $before=New-GrantFixture
    Assert-KmcOwnOrigins $before (New-GrantFixture) 'load'
    if (@(Get-KmcOwnOrigins $before).Count -ne 1) { throw 'Lost a real grant.' }
    $script:passed++
    Deny-Grant { param($u) $u.origins[0][2]+='X' } 'Malformed'
    Deny-Grant { param($u) $u.origins[0][2]=$source.ToLowerInvariant() } 'Malformed'
    Deny-Grant { param($u) $u.origins[0][0]=$feature.ToLowerInvariant() } 'Malformed'
    Deny-Grant { param($u) $u.origins[0][1]=2; $u.features[0]="$feature`:2" } 'Malformed'
    Deny-Grant { param($u) $u.origins[0][1]='1' } 'Malformed'
    Deny-Grant { param($u) $u.origins[0][3]=,@('link',$true); $u.toggles=,@('link',$false) } 'Malformed'
    Deny-Grant { param($u) $u.origins[0][2]=$null } 'changes grant sources on A'
    Deny-Grant { param($u) $u.origins[0][2]='Other:d9969457005644ccb06bb6ee5e618f6c' } 'changes grant sources on A'
    Deny-Grant { param($u) $u.origins+=$u.origins; $u.features+=$u.features } 'changes grant sources on A'
    Deny-Grant { param($u) $u.origins=@() } 'Missing'
    Deny-Grant { param($u) $u.features=@() } 'Unmatched'
    Deny-Grant { param($u) $u.origins=@(); $u.features=@() } 'changes grant sources on A'
    foreach ($other in $examples) {
        if ($other[1] -cne $source) { Deny-Grant { param($u) $u.origins[0][2]=$other[1] } 'Malformed' }
    }
}
"GRANT SOURCES PASS=$script:passed FAIL=0"
