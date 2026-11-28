Set-StrictMode -Version Latest

# Test-only scaffolding (scripts/Test-NativeReservation.ps1): a minimal disposable frozen release for driving the closed
# scoped preflight's actual nested guard (Invoke-KmcScopedFreshGuards over the candidate launcher's unchanged prefix) with
# disposable proof, code, input and handle arguments. It lays out a disposable lab exactly as the prefix requires:
#   <Root>\repo\KingmakerMountedCombat   a Git repository holding the candidate's scripts\ and planning\ trees (byte copies)
#   <Root>\worktrees\frozen              a clean worktree of that commit (the "archived product source")
#   <Root>\analysis-cache\               the freeze record, a stand-in package, its manifest, the suite snapshot and the
#                                        closed cold-inventory selection
#   <Root>\environment-intake.json       a layout naming disposable install, Mods and save roots under <Root>
# Nothing outside <Root> is written; the configured installation, the owner's profile and the lab are never read.
function New-KmcDisposableFrozenRelease {
    param([Parameter(Mandatory = $true)][string]$CandidateRoot, [Parameter(Mandatory = $true)][string]$Root)
    $lab = [IO.Path]::GetFullPath($Root).TrimEnd('\')
    $repo = Join-Path $lab 'repo\KingmakerMountedCombat'
    $analysis = Join-Path $lab 'analysis-cache'
    foreach ($d in @($repo, $analysis, (Join-Path $lab 'worktrees'), (Join-Path $lab 'install\Mods'), (Join-Path $lab 'profile\Saved Games'))) { [void][IO.Directory]::CreateDirectory($d) }
    foreach ($tree in @('scripts', 'planning')) {
        $null = & robocopy.exe (Join-Path $CandidateRoot $tree) (Join-Path $repo $tree) /E /NFL /NDL /NJH /NJS /NP /XD 'obj' 'bin'
        if ($LASTEXITCODE -ge 8) { throw "The disposable release copy of $tree failed ($LASTEXITCODE)." }
    }
    $git = { param([string]$Where) $ErrorActionPreference = 'Continue'; $output = @(& git -C $Where -c core.autocrlf=false -c user.name=kmc-disposable -c user.email=kmc-disposable@invalid @args 2>$null); if ($LASTEXITCODE -ne 0) { throw ('git ' + ($args -join ' ') + ' failed in ' + $Where) }; ,$output }
    [void](& $git $repo init -q)
    [void](& $git $repo add -A)
    [void](& $git $repo commit -q -m 'disposable frozen release')
    $head = [string]@(& $git $repo rev-parse HEAD)[0]
    $tree = [string]@(& $git $repo rev-parse 'HEAD^{tree}')[0]
    $frozen = Join-Path $lab 'worktrees\frozen'
    [void](& $git $repo worktree add -q --detach $frozen $head)
    $branch = 'codex/disposable-frozen-release'
    $package = Join-Path $analysis 'KingmakerMountedCombat.zip'; [IO.File]::WriteAllText($package, 'disposable package stand-in')
    $packageSha = Get-KmcSha256 $package
    $dllSha = ('d' * 64); $mvid = [Guid]::NewGuid().ToString()
    $manifest = Join-Path $analysis 'manifest.json'
    Write-KmcJsonAtomic $manifest ([ordered]@{ commit = $head; branch = $branch; packageSha256 = $packageSha; dllSha256 = $dllSha; dllMvid = $mvid })
    $suiteId = 'disposable-suite'
    $suite = Join-Path $analysis 'suite.json'
    Write-KmcJsonAtomic $suite ([ordered]@{ suiteId = $suiteId; repository = [ordered]@{ root = $repo; commit = $head; branch = $branch }; package = [ordered]@{ sha256 = $packageSha } })
    $freeze = Join-Path $analysis 'freeze.json'
    Write-KmcJsonAtomic $freeze ([ordered]@{ source = $head; tree = $tree; branch = $branch; clean = $true; remote = $head
        package = [ordered]@{ path = $package; sha256 = $packageSha }; manifest = [ordered]@{ path = $manifest; sha256 = (Get-KmcSha256 $manifest) }; suite = [ordered]@{ path = $suite; sha256 = (Get-KmcSha256 $suite) }
        product = [ordered]@{ dllSha256 = $dllSha; dllMvid = $mvid } })
    Write-KmcJsonAtomic (Join-Path $lab 'environment-intake.json') ([ordered]@{ requestedLayout = [ordered]@{ kingmakerInstallDir = (Join-Path $lab 'install'); kingmakerModsRoot = (Join-Path $lab 'install\Mods'); kingmakerSaveRoot = (Join-Path $lab 'profile\Saved Games') } })
    $selection = Join-Path $analysis 'cold-inventory-selection.json'
    Write-KmcJsonAtomic $selection ([ordered]@{ case = 'authored-readonly-inventory'; sourceRunId = 'disposable-bootstrap-source'; sourceArtifactSha256 = ('a' * 64); sourceArchiveSha256 = ('b' * 64); baseGameOnly = $true; expectedNativeLoadCount = 1; expectedNativeWriteCount = 0 })
    $plan = [pscustomobject]@{ schemaVersion = 1; kind = 'closed-chunk7-preflight-case'; runId = 'disposable-cold-inventory'; scenario = 'chunk7-bootstrap-cold-inventory'; baseGameOnly = $true; saveAccessAllowed = $true
        selection = [pscustomobject]@{ path = $selection; sha256 = (Get-KmcSha256 $selection); bytes = (Get-Item -LiteralPath $selection).Length }; suiteId = $suiteId; timeoutSeconds = 600 }
    $launcher = Join-Path $repo 'scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1'
    # A disposable owned input handle: the observation lease the guard verifies before and after the program.
    $input = Join-Path $lab 'owned-input.bin'; [IO.File]::WriteAllText($input, 'disposable owned input')
    $lease = [pscustomobject]@{ Path = $input; Sha256 = (Get-KmcSha256 $input); Stream = [IO.FileStream]::new($input, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::Read) }
    $lease | Add-Member -MemberType ScriptMethod -Name VerifyUnchanged -Value { if ((Get-KmcSha256 $this.Path) -cne $this.Sha256) { throw 'The disposable owned input changed.' }; $true }
    $lease | Add-Member -MemberType ScriptMethod -Name Dispose -Value { $this.Stream.Dispose() }
    [pscustomobject]@{
        lab = $lab; repositoryRoot = $repo; runtimeState = (Join-Path $lab 'runtime-state'); head = $head; launcher = $launcher; lease = $lease
        proof = [pscustomobject]@{ documents = [pscustomobject]@{ execution = [pscustomobject]@{ source = $head; frozenSourceRoot = $frozen; package = [pscustomobject]@{ path = $package; sha256 = $packageSha }
            freeze = [pscustomobject]@{ path = $freeze; sha256 = (Get-KmcSha256 $freeze) }; suite = [pscustomobject]@{ path = $suite; sha256 = (Get-KmcSha256 $suite) } } } }
        code = [pscustomobject]@{ expected = @([pscustomobject]@{ path = $launcher; provenance = 'unchanged-full-audit-input'; sha256 = (Get-KmcSha256 $launcher) }); expectedHarness = $head }
        inputs = [pscustomobject]@{ case = $plan; repositoryRoot = $repo }
        owned = @($lease)
    }
}
