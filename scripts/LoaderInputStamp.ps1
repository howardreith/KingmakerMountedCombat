# The receipt a build writes next to its outputs and a run that reuses them (-SkipBuild) must find unchanged: the inputs
# that decide what was compiled (the loader pins, their verifier, the MSBuild guards, the repository-root
# Directory.Build.props and Directory.Build.targets and the removal observer's inherited tools/Directory.Build.props and
# tools/Directory.Build.targets, whether or not Git tracks them, every project file, the build
# bootstrap Build-Local.ps1, the local LocalGamePaths.props the projects import, the shipping manifests Info.json and
# version.json, the shipping license notice, the last source commit that the build stamps, every compiled source under src/, tools/KmcRemovalObserver/ and tests/, the cached loader bytes) and the bytes of the outputs it
# produced (both shipping DLLs and the component runner). Reuse is refused when the receipt is missing or any of them
# differs, so a replaced or removed output, a replaced runner or a changed source cannot be reused.
Set-StrictMode -Version Latest
# Exit code of Test.ps1 -SkipBuild when the receipt refuses reuse before any build or test work starts. The Full tier
# reads it at its child-call boundary: that attempt is charged but leaves the recorded Full duration unchanged.
$script:KmcReceiptRefusedExitCode = 51417
function Get-KmcBuildOutputPaths([string]$RepositoryRoot, [string]$Configuration) {
    return @(
        (Join-Path $RepositoryRoot "bin\$Configuration\KingmakerMountedCombat.dll"),
        (Join-Path $RepositoryRoot "bin\Observer\$Configuration\KmcRemovalObserver.dll"),
        (Join-Path $RepositoryRoot "bin\Tests\$Configuration\KingmakerMountedCombat.Tests.exe"))
}
function Get-KmcLoaderInputStamp([string]$RepositoryRoot, [string]$Configuration = 'Release') {
    $root = [IO.Path]::GetFullPath($RepositoryRoot)
    $sources = @(& git -C $root ls-files --cached --others --exclude-standard -- src tools/KmcRemovalObserver tests)
    $inputs = @('scripts/loader-reference-pins.json', 'scripts/LoaderPins.ps1', 'scripts/Get-PinnedLoaderReferences.ps1', 'LoaderReferences.targets',
        'LoaderReferences.Final.targets', 'KingmakerMountedCombat.sln', 'scripts/Build-Local.ps1', 'LocalGamePaths.props', 'Info.json', 'version.json', 'OPEN-GAME-LICENSE.txt',
        'Directory.Build.props', 'Directory.Build.targets', 'tools/Directory.Build.props', 'tools/Directory.Build.targets') + @(& git -C $root ls-files -- '*.csproj' '*.props' '*.targets' | Where-Object { $_ -notlike 'docs/*' }) + $sources
    $lines = foreach ($relative in @($inputs | Sort-Object -Unique)) {
        $full = Join-Path $root $relative
        if (Test-Path -LiteralPath $full -PathType Leaf) { $relative + "`t" + (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash.ToLowerInvariant() } else { $relative + "`tabsent" }
    }
    foreach ($name in @('UnityModManager.dll', '0Harmony12.dll')) {
        $cached = Join-Path $root "obj\loader-references\$name"
        $lines += 'cache/' + $name + "`t" + $(if (Test-Path -LiteralPath $cached -PathType Leaf) { (Get-FileHash -LiteralPath $cached -Algorithm SHA256).Hash.ToLowerInvariant() } else { 'absent' })
    }
    foreach ($output in (Get-KmcBuildOutputPaths $root $Configuration)) {
        $lines += 'output/' + $output.Substring($root.Length + 1) + "`t" + $(if (Test-Path -LiteralPath $output -PathType Leaf) { (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant() } else { 'absent' })
    }
    # The build writes the last commit of the product's folder into the DLL (StampBuildCommit in KingmakerMountedCombat.csproj): an input too.
    $commit = & { $ErrorActionPreference = 'Continue'; & git -C $root rev-list -1 HEAD -- src/KingmakerMountedCombat 2>$null }
    $lines += "build-commit`t" + $(if ([string]$commit -cmatch '^[0-9a-f]{40}$') { [string]$commit } else { 'unknown' })
    $bytes = [Text.Encoding]::UTF8.GetBytes(($lines -join "`n"))
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
}
function Get-KmcLoaderInputStampPath([string]$RepositoryRoot, [string]$Configuration) { return (Join-Path $RepositoryRoot "bin\$Configuration\.loader-input-stamp") }
function Write-KmcLoaderInputStamp([string]$RepositoryRoot, [string]$Configuration) {
    foreach ($output in (Get-KmcBuildOutputPaths $RepositoryRoot $Configuration)) {
        if (-not (Test-Path -LiteralPath $output -PathType Leaf)) { throw "The build did not produce $output; no reuse receipt is written." }
    }
    $path = Get-KmcLoaderInputStampPath $RepositoryRoot $Configuration
    [IO.Directory]::CreateDirectory((Split-Path -Parent $path)) | Out-Null
    [IO.File]::WriteAllText($path, (Get-KmcLoaderInputStamp $RepositoryRoot $Configuration))
}
function Test-KmcLoaderInputStamp([string]$RepositoryRoot, [string]$Configuration) {
    $path = Get-KmcLoaderInputStampPath $RepositoryRoot $Configuration
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return 'missing' }
    if ([IO.File]::ReadAllText($path).Trim() -cne (Get-KmcLoaderInputStamp $RepositoryRoot $Configuration)) { return 'changed' }
    return 'current'
}
function Assert-KmcLoaderInputStamp([string]$RepositoryRoot, [string]$Configuration) {
    switch (Test-KmcLoaderInputStamp $RepositoryRoot $Configuration) {
        'missing' { throw '-SkipBuild cannot reuse these outputs: no build receipt was recorded by the build that produced them. Build again.' }
        'changed' { throw '-SkipBuild cannot reuse these outputs: the loader pins, verifier, MSBuild guards, repository-root Directory.Build files, project files, build bootstrap, local build settings, manifests, compiled sources, cached loader bytes or the outputs themselves changed since they were built. Build again.' }
    }
}
