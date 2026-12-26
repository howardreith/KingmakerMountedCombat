# Disposable data ONLY. The worker has no parameter for a save, game, command
# or installation path. Every name resolves below obj in this checkout.
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-KmcTrialPath([string]$Trial, [string]$Relative = '') {
    if ($Trial -cnotmatch '\A[a-f0-9]{32}\z' -or ($Relative -and
        $Relative -cnotmatch '\A[A-Za-z0-9_-]+(?:[ .\\][A-Za-z0-9_-]+)*\z')) { throw 'Invalid rehearsal path.' }
    $parent = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\obj\cavalier-owner'))
    $path = Join-Path $parent $Trial
    if ($Relative) { $path = Assert-KmcChildPath (Join-Path $path $Relative) $path 'rehearsal' }
    Assert-KmcNotReparsePoint $path 'rehearsal'
    return $path
}

function Write-KmcTrialRecord($Trial, $Relative, $Record) {
    $path = Get-KmcTrialPath $Trial $Relative
    $bytes = [Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $Record -Depth 18 -Compress))
    $stream = [IO.File]::Open($path, 'CreateNew', 'Write', 'None')
    try { $stream.Write($bytes, 0, $bytes.Length); $stream.Flush($true) }
    finally { $stream.Dispose() }
    return Get-KmcSha256 $path
}

function Read-KmcTrialRecord($Trial, $Relative, [string]$Pin) {
    $path = Get-KmcTrialPath $Trial $Relative
    Assert-KmcRecoveryLeafNoLinks $path 'rehearsal evidence'
    if ((Get-Item -LiteralPath $path -Force).Length -gt 1MB) { throw 'Oversized trial record.' }
    $json = [Text.UTF8Encoding]::new($false,$true).GetString([IO.File]::ReadAllBytes($path))
    if ($Pin -cnotmatch '\A[a-f0-9]{64}\z' -or (Get-KmcTextSha256 $json) -cne $Pin) {
        throw "Rehearsal evidence differs from its pin at $Relative."
    }
    Assert-KmcJsonObjectMembersUnique $json 'rehearsal evidence'
    return $json | ConvertFrom-Json
}

# A deliberately non-game ZIP. The simulated system save times are fixture
# ticks for ordering. Neither the header nor the file is a native save.
function New-KmcTrialArchive($Trial, $Relative, [string]$GameId, [long]$Ticks) {
    $path = Get-KmcTrialPath $Trial $Relative
    if (Test-Path -LiteralPath $path) { throw 'Rehearsal archive already present.' }
    $archive = [IO.Compression.ZipFile]::Open($path, 'Create')
    try {
        $writer = [IO.StreamWriter]::new($archive.CreateEntry('rehearsal.json').Open())
        try {
            $writer.Write((ConvertTo-Json -Compress -InputObject ([ordered]@{
                synthetic = $true; trial = $Trial; gameId = $GameId; systemSaveTimeTicks = $Ticks
            })))
        } finally { $writer.Dispose() }
    } finally { $archive.Dispose() }
}

function Read-KmcTrialArchive($Trial, $Relative) {
    $path = Get-KmcTrialPath $Trial $Relative
    Assert-KmcRecoveryLeafNoLinks $path 'rehearsal archive'
    $archive = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        if ($archive.Entries.Count -ne 1 -or $archive.Entries[0].FullName -cne 'rehearsal.json' -or
            $archive.Entries[0].Length -gt 1024) { throw 'Unexpected rehearsal archive.' }
        $reader = [IO.StreamReader]::new($archive.Entries[0].Open())
        try { $row = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
    } finally { $archive.Dispose() }
    if ($row.trial -cne $Trial -or $row.synthetic -isnot [bool] -or !$row.synthetic) { throw 'Foreign trial content.' }
    return [pscustomobject][ordered]@{
        leaf = [IO.Path]::GetFileName($path)
        gameId = $row.gameId
        systemSaveTimeTicks = $row.systemSaveTimeTicks
        sha256 = Get-KmcSha256 $path
    }
}

function Get-KmcTrialAutos($Trial) {
    $saves = Get-KmcTrialPath $Trial 'writer\Saved Games'
    foreach ($slot in (Get-ChildItem -LiteralPath $saves -Filter 'Auto_*.zks' -Force | Sort-Object Name)) {
        Read-KmcTrialArchive $Trial ('writer\Saved Games\' + $slot.Name)
    }
}

function Get-KmcTrialBlockedFiles([ValidateSet('writer','cold')]$Leg) {
    'owner\Saved Games\Auto_1.zks'
    'owner\Saved Games\Auto_2.zks'
    'owner\Saved Games\Auto_3.zks'
    'owner\Saved Games\KMC_AUTOMATION_BASELINE.zks'
    'owner\offline.stub'
    'master\Manual_1_source.zks'
    if ($Leg -ceq 'cold') { 'writer\Saved Games\Manual_2_return.zks' }
}

function Assert-KmcTrialScope($Trial, [ValidateSet('writer','cold')]$Leg) {
    $protected = @('owner','master','installed','backup' | ForEach-Object { Get-KmcTrialPath $Trial $_ })
    if ($Leg -ceq 'cold') { $protected += Get-KmcTrialPath $Trial 'writer' }
    Assert-KmcOwnerSaveScope (Get-KmcTrialPath $Trial $Leg) (Get-KmcTrialPath $Trial "$Leg\Saved Games") (Get-KmcTrialPath $Trial "$Leg\Areas") $protected
}

function Get-KmcTrialToolHash {
    $pins = foreach ($file in 'CavalierOwnerSession.ps1','OwnerSessionRehearsal.ps1','OwnerRehearsalFiles.ps1',
        'Invoke-OwnerRehearsalWorker.ps1','..\runtime\RuntimeHarness.Common.ps1','..\runtime\QualificationSuiteContinuity.ps1') {
        $file + '|' + (Get-KmcSha256 (Join-Path $PSScriptRoot $file))
    }
    return Get-KmcTextSha256 ($pins -join '|')
}
