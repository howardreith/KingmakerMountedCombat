[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$PackagePath,
    [switch]$PassThru
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $PSScriptRoot 'UmmLoaderContracts.ps1')
. (Join-Path $PSScriptRoot 'LoaderPins.ps1')
# The pin definition is validated before its reference list is trusted (offline; no download or cache).
$loaderPins = Read-KmcLoaderPinDefinition (Join-Path $PSScriptRoot 'loader-reference-pins.json')
$version = Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'version.json') | ConvertFrom-Json
$expectedProductVersion = [string]$version.productVersion
$expectedAssemblyVersion = [string]$version.assemblyVersion
$resolvedPackage = [IO.Path]::GetFullPath($PackagePath)
if (-not (Test-Path -LiteralPath $resolvedPackage -PathType Leaf)) { throw "Package does not exist: $resolvedPackage" }
if ((Get-Item -LiteralPath $resolvedPackage).Length -gt 5MB) { throw 'Diagnostic package exceeds the 5 MiB safety limit.' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($resolvedPackage)
$temporaryRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot ('obj\package-validation\' + [Guid]::NewGuid().ToString('N'))))
$safeTemporaryParent = [IO.Path]::GetFullPath((Join-Path $repoRoot 'obj\package-validation')).TrimEnd('\')
$entryRecords = @()
try {
    # Raw member names. The ZIP specification separates folders with '/'; extractors outside Windows keep a '\'
    # as part of the file name, so 'KingmakerMountedCombat\Info.json' extracts as one file and no mod folder
    # (the 0.2.16-alpha.9 ZIPs, written by Windows PowerShell 5.1's Compress-Archive).
    $actual = @($archive.Entries | ForEach-Object { $_.FullName })
    $backslashed = @($actual | Where-Object { $_.Contains('\') })
    if ($backslashed.Count -ne 0) { throw "Package entry names must separate folders with '/': $($backslashed -join ', ')" }
    $expected = @('KingmakerMountedCombat/Info.json','KingmakerMountedCombat/KingmakerMountedCombat.dll','KingmakerMountedCombat/OPEN-GAME-LICENSE.txt')
    # Ordinal: PowerShell's own comparison overlooks characters without a shape of their own, such as a soft hyphen in a name.
    if ($actual.Count -ne $expected.Count -or @($actual | Sort-Object -Unique).Count -ne $actual.Count -or
        -not [string]::Equals((($actual | Sort-Object) -join "`n"), (($expected | Sort-Object) -join "`n"), [StringComparison]::Ordinal)) {
        throw "Package allowlist/duplicate mismatch. Actual entries: $($actual -join ', ')"
    }
    foreach ($entry in $archive.Entries) {
        $normalizedEntry = $entry.FullName
        # Owner approved 16 MiB for the product DLL on 2026-12-21. Keep the
        # separate 5 MiB compressed archive and 4 MiB metadata limits.
        $entryLimit = if ($normalizedEntry -ceq 'KingmakerMountedCombat/KingmakerMountedCombat.dll') { 16MB } else { 4MB }
        if ($normalizedEntry -match '(^|/)\.\.(/|$)|^/|^[A-Za-z]:' -or $entry.Length -le 0 -or $entry.Length -gt $entryLimit) {
            throw "Package entry is unsafe, empty, or oversized: $($entry.FullName)"
        }
        $algorithm = [Security.Cryptography.SHA256]::Create(); $stream = $entry.Open()
        try { $hash = ([BitConverter]::ToString($algorithm.ComputeHash($stream))).Replace('-','').ToLowerInvariant() }
        finally { $stream.Dispose(); $algorithm.Dispose() }
        $entryRecords += [pscustomobject]@{ path=$normalizedEntry; length=[long]$entry.Length; sha256=$hash }
    }

    # The license notice is the repository's own file, byte for byte.
    $licenseHash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $repoRoot 'OPEN-GAME-LICENSE.txt')).Hash.ToLowerInvariant()
    if (@($entryRecords | Where-Object path -ceq 'KingmakerMountedCombat/OPEN-GAME-LICENSE.txt')[0].sha256 -cne $licenseHash) { throw 'Packaged license notice differs from the repository.' }

    $infoEntry = @($archive.Entries | Where-Object { $_.FullName -ceq 'KingmakerMountedCombat/Info.json' })[0]
    $reader = New-Object IO.StreamReader($infoEntry.Open(), [Text.Encoding]::UTF8, $true)
    try { $info = $reader.ReadToEnd() | ConvertFrom-Json }
    finally { $reader.Dispose() }
    $requiredInfo = @('Id','DisplayName','Author','Version','ManagerVersion','GameVersion','AssemblyName','EntryMethod','Requirements')
    if ((@($info.PSObject.Properties.Name | Sort-Object) -join "`n") -cne (($requiredInfo | Sort-Object) -join "`n") -or
        [string]$info.Id -cne 'KingmakerMountedCombat' -or [string]$info.Version -cne $expectedProductVersion -or
        -not ($info.ManagerVersion -is [string]) -or $info.ManagerVersion -cne [string]$loaderPins.minimumManagerVersion -or [string]$info.GameVersion -cne '2.1.7' -or
        [string]$info.AssemblyName -cne 'KingmakerMountedCombat.dll' -or
        [string]$info.EntryMethod -cne 'KingmakerMountedCombat.Main.Load' -or @($info.Requirements).Count -ne 0) {
        throw 'Packaged Info.json identity is not exact.'
    }

    New-Item -ItemType Directory -Path $temporaryRoot -Force | Out-Null
    $dllPath = Join-Path $temporaryRoot 'KingmakerMountedCombat.dll'
    $dllEntry = @($archive.Entries | Where-Object { $_.FullName -ceq 'KingmakerMountedCombat/KingmakerMountedCombat.dll' })[0]
    $dllInput = $dllEntry.Open(); $dllOutput = [IO.File]::Create($dllPath)
    try { $dllInput.CopyTo($dllOutput) }
    finally { $dllOutput.Dispose(); $dllInput.Dispose() }
    $powerShellExe = Join-Path $PSHOME 'powershell.exe'
    $identityJson = & $powerShellExe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Get-AssemblyIdentity.ps1') -AssemblyPath $dllPath
    if ($LASTEXITCODE -ne 0) { throw 'Isolated packaged assembly inspection failed.' }
    $identity = $identityJson | ConvertFrom-Json
    Assert-KmcPinnedLoaderPackageReferences $identity $loaderPins
    if ([string]$identity.name -cne 'KingmakerMountedCombat' -or [string]$identity.version -cne $expectedAssemblyVersion) { throw 'Packaged DLL assembly identity is not exact.' }
    if ([string]$identity.informationalVersion -cne $expectedProductVersion) { throw 'Packaged DLL product version does not match the candidate.' }
    if ([string]$identity.targetFramework -cne '.NETFramework,Version=v4.7') { throw 'Packaged DLL does not target exact .NET Framework 4.7.' }
    $allowedReferences = @('mscorlib','System','System.Core','Assembly-CSharp','Assembly-CSharp-firstpass','UnityEngine','UnityEngine.CoreModule','UnityEngine.IMGUIModule','UnityEngine.AnimationModule','UnityEngine.ImageConversionModule','UnityModManager','Newtonsoft.Json','0Harmony12')
    $references = @($identity.references | Sort-Object)
    $unexpected = @($references | Where-Object { $_ -cnotin $allowedReferences })
    if ($unexpected.Count -ne 0 -or $references -contains '0Harmony' -or @($references | Where-Object { $_ -match '(?i)Wrath|BuffPlanner|Gunslinger|Tabletop|CallOfTheWild' }).Count -ne 0) {
        throw "Packaged DLL dependency allowlist mismatch: $($unexpected -join ', ')"
    }
    $dllRecord = @($entryRecords | Where-Object path -ceq 'KingmakerMountedCombat/KingmakerMountedCombat.dll')[0]
    $result = [pscustomobject]@{
        schemaVersion=1; packagePath=$resolvedPackage; packageSha256=(Get-FileHash -Algorithm SHA256 -LiteralPath $resolvedPackage).Hash.ToLowerInvariant()
        dllSha256=[string]$dllRecord.sha256; dllMvid=[string]$identity.mvid; version=[string]$info.Version; entries=@($entryRecords | Sort-Object path); references=$references
    }
}
finally {
    $archive.Dispose()
    if (Test-Path -LiteralPath $temporaryRoot) {
        if (-not $temporaryRoot.StartsWith($safeTemporaryParent + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Package-validation cleanup escaped its generated root.' }
        Remove-Item -LiteralPath $temporaryRoot -Recurse -Force
    }
}

Write-Host 'TOTAL PASS=13 FAIL=0'
Write-Host "PACKAGE=$resolvedPackage"
Write-Host "SHA256=$($result.packageSha256)"
if ($PassThru) { return $result }
