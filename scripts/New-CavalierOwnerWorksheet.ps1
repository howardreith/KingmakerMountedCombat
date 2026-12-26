[CmdletBinding()]
param([ValidateSet('M1','M2','M3')][string]$Step)

# Print a blank worksheet. No fixtures, package, session, lab or verdict access.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$source = Join-Path $PSScriptRoot 'cavalier\cavalier-verdict-contract.json'
$contract = Get-Content -Raw -Encoding UTF8 -LiteralPath $source | ConvertFrom-Json
if ($contract.schema -cne 'kmc-cavalier-verdict-contract-2') { throw 'Unknown Cavalier observation contract.' }
$steps = foreach ($id in 'M1','M2','M3') {
    if ($Step -and $Step -ne $id) { continue }
    $lines = foreach ($point in $contract.points) {
        foreach ($way in $point.shown) {
            if ($way[0] -cne "manual/$id") { continue }
            if ($way.Count -ne 2 -or [string]::IsNullOrWhiteSpace($way[1])) { throw "Missing observation for $($point.id)." }
            [ordered]@{
                point = $point.id
                name = $way[1]
                ownerOnly = $point.shown.Count -eq 1
                setup = $point.setup
                expected = $point.what
                seen = ''
                result = 'PENDING'
            }
        }
    }
    if (@($lines).Count -eq 0) { throw "No observations for $id." }
    [ordered]@{
        step = $id
        session = ''
        guardRunId = ''
        dateAndTime = ''
        mode = ''
        save = ''
        observations = @($lines)
        personalNotes = ''
    }
}
[ordered]@{
    schema = 'kmc-cavalier-owner-worksheet-1'
    instruction = 'Do not play yet. Await a qualified disposable session. Leave unobserved lines pending.'
    contractSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $source).Hash.ToLowerInvariant()
    steps = @($steps)
} | ConvertTo-Json -Depth 8
