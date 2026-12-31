[CmdletBinding()]
param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Initialize-Chunk7Tests.ps1')
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $chunk7AnalysisRoot ('area-preflight-' + [Guid]::NewGuid().ToString('N')) }
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
if (-not $OutputDirectory.StartsWith([IO.Path]::GetFullPath($chunk7AnalysisRoot) + [IO.Path]::DirectorySeparatorChar,
    [StringComparison]::OrdinalIgnoreCase) -or (Test-Path -LiteralPath $OutputDirectory)) {
    throw 'A fresh private Chunk 7 analysis directory is required.'
}
[void][IO.Directory]::CreateDirectory($OutputDirectory)
$source = Join-Path $repo 'src/KingmakerMountedCombat/Integration/MountedAreaPersistence.cs'
$template = Join-Path $repo 'tests/Chunk7Diagnostics/AreaRestorePreflightAdapterTemplate.cs'
$body = [IO.File]::ReadAllText($source)
# One member of the product, whole: a method or a class by its braces. The rows are the product's own, so a field or a copy rule the method learns to use is here too.
function Get-ActualMember([string]$Text, [string]$Signature) {
    $start = $Text.IndexOf($Signature, [StringComparison]::Ordinal)
    if ($start -lt 0 -or $start -ne $Text.LastIndexOf($Signature, [StringComparison]::Ordinal)) { throw "Actual area restore member is absent or ambiguous: $Signature" }
    $open = $Text.IndexOf('{', $start)
    $depth = 1; $end = $open + 1
    while ($depth -gt 0 -and $end -lt $Text.Length) {
        if ($Text[$end] -ceq '{') { $depth++ }
        elseif ($Text[$end] -ceq '}') { $depth-- }
        $end++
    }
    if ($depth -ne 0) { throw "Actual area restore member has unbalanced braces: $Signature" }
    return $Text.Substring($start, $end - $start)
}
$members = @('internal void RestoreAreaPair()', 'private bool TryRetainNonPhysicalArrival(', 'private static bool IsCapitalControlRetirement(',
    'private void MarkArrivalDeferred(', 'private void MarkFreshTravelArrival(', 'private sealed class AreaPair', 'private sealed class AreaTransfer') |
    ForEach-Object { (Get-ActualMember $body $_) -creplace '^private sealed class', 'internal sealed class' }
$retained = [IO.File]::ReadAllText((Join-Path $repo 'src/KingmakerMountedCombat/Integration/MountedRetainedIntent.cs'))
$permanent = [regex]::Matches($retained, 'private static bool PermanentlyIneligible\(MountedPairCandidate candidate\) =>[^;]*;')
if ($permanent.Count -ne 1) { throw 'Actual permanent-refusal rule is absent or ambiguous.' }
$method = (@($members) + $permanent[0].Value) -join "`n"
$actual = Join-Path $OutputDirectory 'ActualAreaRestorePreflight.cs'
[IO.File]::WriteAllText($actual, [IO.File]::ReadAllText($template).Replace('__METHOD__', $method), [Text.UTF8Encoding]::new($false))
$compiler = 'C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
$domain = Join-Path $repo 'src/KingmakerMountedCombat/Domain'
$exe = Join-Path $OutputDirectory 'AreaRestorePreflightAdapter.exe'
$sources = @($actual,
    (Join-Path $domain 'MountedPairCandidate.cs'),
    (Join-Path $domain 'MountedRelationshipAdmission.cs'),
    (Join-Path $domain 'MountedRiderProfileCatalog.cs'),(Join-Path $domain 'StockCompanionMounts.cs'),
    (Join-Path $domain 'DeclaredSmallRiderBody.cs'),
    (Join-Path $domain 'PoseVector3.cs'),
    (Join-Path $domain 'MountedRiderPoseProfile.cs'))
$sources += @('CleanupTrigger', 'MountedAreaControlRule', 'MountedAreaTransferLifecycle', 'MountedRetainedIntentPolicy', 'MountedRetainedIntentRecord',
    'MountedSceneContinuityPolicy', 'MountedScenePlacementHold', 'MountedControlSlotPolicy', 'NativeMountedControl', 'MountedStabilizationPolicy', 'MountedTravelEncounterPolicy') | ForEach-Object { Join-Path $domain ($_ + '.cs') }
$compile = @(& $compiler /nologo /target:exe /langversion:7.3 '/nowarn:0649,0414' "/out:$exe" $sources 2>&1)
$compileExit = $LASTEXITCODE
$compile | Set-Content -LiteralPath (Join-Path $OutputDirectory 'compile.log')
if ($compileExit -ne 0) { $compile | Write-Output; throw 'Actual area restore preflight adapter did not compile.' }
$test = @(& $exe 2>&1)
$testExit = $LASTEXITCODE
$test | Set-Content -LiteralPath (Join-Path $OutputDirectory 'test.log')
$test | Write-Output
$passed = @($test | Where-Object { $_ -cmatch '^PASS ' }).Count
$failed = @($test | Where-Object { $_ -cmatch '^FAIL ' }).Count
$ok = $testExit -eq 0 -and $passed -eq 15 -and $failed -eq 0
# The checks must see a method that does the wrong thing; each change is made to a copy of the generated source.
$refused = 0
$changes = @(
    @('second pair left behind silently', 'throw new InvalidOperationException("Area relationship was not eligible: " + refusal);', 'continue;'),
    @('restored again', '!transfer.Lifecycle.BeginRestore()', '!transfer.Lifecycle.Suspended'),
    @('carried without its owner', 'OwnerId = OwnerId, Generation = Generation, Participation', 'Generation = Generation, Participation'),
    @('separation not looked at', 'if (residue != null) throw', 'if (residue == "never") throw'))
if ($ok) {
    $right = [IO.File]::ReadAllText($actual)
    foreach ($change in $changes) {
        if ($right.IndexOf($change[1], [StringComparison]::Ordinal) -lt 0) { throw "The wrong method cannot be written any more: $($change[0])" }
        $wrong = Join-Path $OutputDirectory ('Wrong' + $refused + '.cs'); $wrongExe = [IO.Path]::ChangeExtension($wrong, '.exe')
        [IO.File]::WriteAllText($wrong, $right.Replace($change[1], $change[2]), [Text.UTF8Encoding]::new($false))
        $built = @(& $compiler /nologo /target:exe /langversion:7.3 '/nowarn:0649,0414,0162' "/out:$wrongExe" (@($wrong) + @($sources | Select-Object -Skip 1)) 2>&1)
        if ($LASTEXITCODE -ne 0) { $built | Write-Output; throw "The wrong method did not compile: $($change[0])" }
        # A wrong method is expected to end with an error, on the error stream too.
        $before = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        $said = @(& $wrongExe 2>&1 | ForEach-Object { [string]$_ }); $wrongExit = $LASTEXITCODE; $ErrorActionPreference = $before
        if ($wrongExit -eq 0 -or @($said | Where-Object { $_ -match 'FAIL ' }).Count -eq 0) { throw "A wrong method passed: $($change[0])" }
        Write-Output ('REFUSED ' + $change[0]); $refused++
    }
}
[ordered]@{ status = $(if ($ok) { 'PASS' } else { 'FAIL' }); passed = $passed; failed = $failed;
    sourceSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $source).Hash.ToLowerInvariant();
    templateSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $template).Hash.ToLowerInvariant();
    actualSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $actual).Hash.ToLowerInvariant();
    nativeInvoked = $false; wrongMethodsRefused = $refused; limits = 'Actual RestoreAreaPair, the rows and arrival marks it uses, and the real policies; native game actor, profile, UI, ownership, and participation services are typed facades.'
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $OutputDirectory 'receipt.json')
if (-not $ok) { throw 'Actual area restore preflight behavior failed.' }
