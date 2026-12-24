# The runtime loader a native check is judged against: UnityModManager.dll and the Harmony 2 (0Harmony.dll) beside it.
# A current run measures whatever loader is installed (Get-KmcInstalledLoaderProfile). Players use many loader versions, so
# there is no list of admitted ones: any loader from Info.json ManagerVersion up may run, and the evidence names the exact
# one. Evidence is never carried from one loader to another.
# Get-KmcRuntimeLoaderProfile reads the reviewed identities in planning/UMM-LOADER-PROFILES.json for records that name one.
Set-StrictMode -Version Latest
$script:KmcDefaultRuntimeLoaderProfileId = 'umm-0.33.0'

function Get-KmcMeasuredAssembly([string]$Path,[string]$Name) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "The installed loader file is missing: $Path" }
    # One read supplies the hash and the identity, so both describe the same bytes and the file is never locked.
    $bytes = [IO.File]::ReadAllBytes($Path)
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $hash = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoad($bytes)
    if ($assembly.GetName().Name -cne $Name) { throw "The installed loader file $Path is $($assembly.GetName().Name), not $Name." }
    return [pscustomobject]@{ FullName = $assembly.FullName; Version = $assembly.GetName().Version; Mvid = $assembly.ManifestModule.ModuleVersionId.ToString(); Sha256 = $hash }
}

# The loader installed in this game folder, measured from its files. The only version rule is the mod's own declared minimum.
# Id is the reviewed profile when both files are exactly that profile, else 'measured-<version>'; it is a label, never a check.
function Get-KmcInstalledLoaderProfile([string]$GameRoot,[string]$RepositoryRoot) {
    $loader = Join-Path $GameRoot 'Kingmaker_Data\Managed\UnityModManager'
    $umm = Get-KmcMeasuredAssembly (Join-Path $loader 'UnityModManager.dll') 'UnityModManager'
    $harmony2 = Get-KmcMeasuredAssembly (Join-Path $loader '0Harmony.dll') '0Harmony'
    $minimum = [string](Get-Content -LiteralPath (Join-Path $RepositoryRoot 'Info.json') -Raw -Encoding UTF8 | ConvertFrom-Json).ManagerVersion
    if ($umm.Version -lt [version]$minimum) { throw "Installed Unity Mod Manager $($umm.Version) is older than the minimum this mod declares, $minimum." }
    $document = Get-Content -LiteralPath (Join-Path $RepositoryRoot 'planning\UMM-LOADER-PROFILES.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $reviewed = @($document.profiles | Where-Object { $_.PSObject.Properties['runtime'] -and $null -ne $_.runtime -and
            [string]$_.runtime.umm.sha256 -ceq $umm.Sha256 -and [string]$_.runtime.harmony2.sha256 -ceq $harmony2.Sha256 })
    return [pscustomobject]@{
        Id = $(if ($reviewed.Count -eq 1) { [string]$reviewed[0].id } else { "measured-$($umm.Version)" })
        UmmVersion = $umm.Version.ToString()
        UmmFullName = $umm.FullName
        UmmMvid = $umm.Mvid
        UmmSha256 = $umm.Sha256
        Harmony2FullName = $harmony2.FullName
        Harmony2Mvid = $harmony2.Mvid
        Harmony2Sha256 = $harmony2.Sha256
    }
}

# The loader an earlier run was admitted with: the identities its admission receipt recorded, or, for a receipt written
# before they were recorded in full, the reviewed profile it was judged against.
function Get-KmcAdmittedLoaderProfile($Admission) {
    if (-not $Admission.PSObject.Properties['runtimeLoaderProfile']) { return Get-KmcRuntimeLoaderProfile }
    $recorded = $Admission.runtimeLoaderProfile
    if (-not $recorded.PSObject.Properties['ummMvid']) { return Get-KmcRuntimeLoaderProfile ([string]$recorded.id) }
    return [pscustomobject]@{
        Id = [string]$recorded.id
        UmmVersion = [string]$recorded.ummVersion
        UmmFullName = [string]$recorded.umm
        UmmMvid = [string]$recorded.ummMvid
        UmmSha256 = [string]$recorded.ummSha256
        Harmony2FullName = [string]$recorded.harmony2
        Harmony2Mvid = [string]$recorded.harmony2Mvid
        Harmony2Sha256 = [string]$recorded.harmony2Sha256
    }
}

function Get-KmcRuntimeLoaderProfile([string]$Id = $script:KmcDefaultRuntimeLoaderProfileId) {
    $path = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\planning\UMM-LOADER-PROFILES.json'))
    $document = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
    $selected = @($document.profiles | Where-Object { $_.id -is [string] -and $_.id -ceq $Id })
    if ($selected.Count -ne 1) { throw "Unknown runtime loader profile: $Id" }
    $loaderRecord = $selected[0]
    if (-not $loaderRecord.PSObject.Properties['runtime'] -or $null -eq $loaderRecord.runtime) { throw "Loader profile $Id has no runtime identity; it is not an admitted runtime target." }
    $runtime = $loaderRecord.runtime
    foreach ($part in @('umm', 'harmony2')) {
        foreach ($field in @('fullName', 'mvid', 'sha256')) {
            if (-not $runtime.$part.PSObject.Properties[$field] -or -not ($runtime.$part.$field -is [string])) { throw "Loader profile $Id runtime $part.$field is missing." }
        }
        if ($runtime.$part.sha256 -cnotmatch '\A[0-9a-f]{64}\z') { throw "Loader profile $Id runtime $part SHA-256 is malformed." }
    }
    if ($runtime.umm.sha256 -cne [string]$loaderRecord.sha256 -or $runtime.umm.mvid -cne [string]$loaderRecord.mvid -or
        $runtime.umm.fullName -cne ('UnityModManager, Version=' + [string]$loaderRecord.version + ', Culture=neutral, PublicKeyToken=null')) {
        throw "Loader profile $Id runtime UnityModManager identity disagrees with the profile."
    }
    return [pscustomobject]@{
        Id = $Id
        UmmVersion = [string]$loaderRecord.version
        UmmFullName = [string]$runtime.umm.fullName
        UmmMvid = [string]$runtime.umm.mvid
        UmmSha256 = [string]$runtime.umm.sha256
        Harmony2FullName = [string]$runtime.harmony2.fullName
        Harmony2Mvid = [string]$runtime.harmony2.mvid
        Harmony2Sha256 = [string]$runtime.harmony2.sha256
    }
}
