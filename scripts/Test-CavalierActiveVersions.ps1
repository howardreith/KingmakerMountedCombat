[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$repo=Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'cavalier/Read-CavalierVerdictRuns.ps1') -Source $repo -LabRoot (Split-Path -Parent (Split-Path -Parent $repo))
$catalog=Read-KmcJson (Join-Path $PSScriptRoot 'cavalier/cavalier-verdict-contract.json')
$claim=@($catalog.observations | Where-Object { $_.selection -ceq 'cavalier-public-create' -and $_.name -ceq 'all active UMM versions' })
if ($claim.Count -ne 1) { throw 'Expected one PUB version assertion.' }
$folder=Join-Path ([IO.Path]::GetTempPath()) ('kmc-versions-'+[guid]::NewGuid().ToString('N'))
$path=Join-Path $folder 'runtime-loader-inventory.json'
$script:checks=0
function Assert-StackExample([string]$Title,[scriptblock]$Change,[switch]$Accepted) {
    $g=ConvertFrom-Json '{"productVersion":"0.2.22","cavalierIsolatedCreate":{"public":{"mods":["Ally","KingmakerMountedCombat"],"modVersions":[{"id":"Ally","version":"1.2.3b"},{"id":"KingmakerMountedCombat","version":"0.2.22"}]}}}'
    $pub=$g.cavalierIsolatedCreate.public
    $loader=ConvertFrom-Json '{"observations":{"modEntries":[{"id":"KingmakerMountedCombat","version":"0.2.22","active":true,"enabled":true},{"id":"Inactive","active":false,"enabled":false},{"id":"Ally","version":"1.2.3b","active":true,"enabled":true}]}}'
    $entries=$loader.observations.modEntries
    & $Change
    [IO.File]::WriteAllText($path,($loader | ConvertTo-Json -Depth 10))
    $problem=''
    try { Test-KmcVerdictObservation $claim[0] $g $folder } catch { $problem=$_.Exception.Message }
    if ((!$problem) -ne [bool]$Accepted) { throw "Unexpected evidence decision for $Title ($problem)" }
    $script:checks++
    Write-Output "PASS $Title"
}
$null=New-Item -ItemType Directory -Path $folder
try {
    Assert-StackExample 'two matching active IDs and exact versions, independent inventory order' {} -Accepted
    Assert-StackExample 'blank' { $entries[2].version=' '; $pub.modVersions[0].version=' ' }
    Assert-StackExample 'inactive listed as active' { $entries[2].active=$false }
    Assert-StackExample 'extra active' { $entries[1].active=$true; $entries[1].enabled=$true; $entries[1]|Add-Member -NotePropertyName version -NotePropertyValue '1' }
    Assert-StackExample 'duplicate ID' { $entries[1].id='ALLY' }
    Assert-StackExample 'wrong version' { $pub.modVersions[0].version='1.2.3B' }
    Assert-StackExample 'wrong product build' { $g.productVersion='0.2.21' }
    Assert-StackExample 'wrong ID' { $pub.modVersions[1].id='Ally' }
    Assert-StackExample 'array version' { $entries[2].version=@('1.2.3b') }
    Assert-StackExample 'wrapped ID' { $pub.mods[0]=@('Ally') }
    Assert-StackExample 'string true' { $entries[0].active='true' }
    Assert-StackExample 'disabled' { $entries[2].enabled=$false }
    Assert-StackExample 'no producer version record' { $pub.PSObject.Properties.Remove('modVersions') }
    Assert-StackExample 'missing version' { $entries[2].PSObject.Properties.Remove('version') }
    Assert-StackExample 'short list' { $pub.modVersions=@($pub.modVersions[1]) }
    Assert-StackExample 'missing product' { $pub.mods=@('Ally'); $pub.modVersions=@($pub.modVersions[0]); $entries[0].active=$false }
    Assert-StackExample 'hire version with a null suffix' { $pub.modVersions[0].version+=''+[char]0 }
    Assert-StackExample 'hire ID with a null suffix' { $pub.modVersions[0].id+=''+[char]0 }
    Assert-StackExample 'both hire IDs have a null suffix' { $pub.mods[0]+=''+[char]0; $pub.modVersions[0].id=$pub.mods[0] }
    Assert-StackExample 'ambiguous product version' { $g.productVersion+=''+[char]0 }
    Assert-StackExample 'nested inventory row' { $entries[2]=@($entries[2]) }
    Assert-StackExample 'nested hire row' { $pub.modVersions[0]=@($pub.modVersions[0]) }
    Assert-StackExample 'inactive inventory ID with controls' { $entries[1].id+=''+[char]0 }
    Assert-StackExample 'look-alike hire version' { $pub.modVersions[0].version="1.2"+[char]173+".3b" }
} finally {
    if (Test-Path -LiteralPath $path -PathType Leaf) { Remove-Item -LiteralPath $path }
    Remove-Item -LiteralPath $folder
}
"ACTIVE VERSIONS PASS=$script:checks FAIL=0 (synthetic records only)"
