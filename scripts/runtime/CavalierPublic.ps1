# Cavalier Sprint 08B: the guarded runs that use the class as the public offer gives it. Dot-sourced by the launcher, its readers, the recovery
# tools and the gates; it sets no strict mode of its own. Functions that read files need RuntimeHarness.Common.ps1.
# Explicit and case-sensitive: the scenarios, declared run ids for each, and what each one reads.

function Get-KmcPublicScenarios([ValidateSet('All','Create','Cold','Game')][string]$Kind = 'All') {
    $create = @('cavalier-public-create','cavalier-public-base','cavalier-mammoth-save'); $cold = @('cavalier-public-cold','cavalier-removal','cavalier-public-pre','cavalier-mammoth-cold')
    switch ($Kind) { Create { return $create } Cold { return $cold } Game { return $create + $cold } default { return $create + $cold + @('cavalier-removal-absent') } }
}
function Test-KmcPublicScenario([string]$Scenario, [string]$Kind = 'All') { return $Scenario -cin @(Get-KmcPublicScenarios $Kind) }

function Get-KmcPublicPlannedScenario([string]$RunId) {
    if ($RunId -cin 'cav08-public-create-01','cav08-public-create-02','cav08-public-create-04','cav08-public-create-05','cav08-public-create-06','cav08-public-create-07','cav08-public-create-08','cav08-public-create-09','cav08-public-create-10') { return 'cavalier-public-create' }
    if ($RunId -ceq 'cav08-public-cold-05') { return 'cavalier-public-cold' }
    foreach ($name in 'public-base','public-cold','removal','public-pre','removal-absent','mammoth-save','mammoth-cold') {
        if ($RunId -cin "cav08-$name-01","cav08-$name-02","cav08-$name-03","cav08-$name-04") { return 'cavalier-' + $name }
    }
    return ''
}

# PUB feeds the two runs that load its Manual, the removal feeds the start without the mod, and PRE reads one save of an earlier build.
function Test-KmcPublicProducer([string]$Scenario, [string]$Producer, [string]$Consumer = '') {
    if ($Consumer) {
        if ((Get-KmcPublicPlannedScenario $Consumer) -cne $Scenario) { return $false }
        if ($Scenario -ceq 'cavalier-mammoth-cold' -and $Producer -cne $Consumer.Replace('mammoth-cold','mammoth-save')) { return $false }
        if ($Scenario -cin 'cavalier-public-cold','cavalier-removal') {
            $current = $Consumer -cin 'cav08-public-cold-03','cav08-public-cold-04','cav08-public-cold-05','cav08-removal-03','cav08-removal-04'
            if ($current -ne ($Producer -cin 'cav08-public-create-05','cav08-public-create-06','cav08-public-create-07','cav08-public-create-08','cav08-public-create-09','cav08-public-create-10')) { return $false }
        }
        if ($Scenario -ceq 'cavalier-removal-absent' -and
            ($Consumer -cin 'cav08-removal-absent-03','cav08-removal-absent-04') -ne ($Producer -cin 'cav08-removal-03','cav08-removal-04')) { return $false }
    }
    switch -CaseSensitive ($Scenario) {
        'cavalier-mammoth-cold' { return (Get-KmcPublicPlannedScenario $Producer) -ceq 'cavalier-mammoth-save' }
        'cavalier-public-cold' { return (Get-KmcPublicPlannedScenario $Producer) -ceq 'cavalier-public-create' }
        'cavalier-removal' { return (Get-KmcPublicPlannedScenario $Producer) -ceq 'cavalier-public-create' }
        'cavalier-removal-absent' { return (Get-KmcPublicPlannedScenario $Producer) -ceq 'cavalier-removal' }
        'cavalier-public-pre' { return $Producer -ceq 'cavalier-create-ac9ecd65-live-1' }
        default { return $false }
    }
}
function Get-KmcPublicInputLeaf([string]$Scenario) {
    switch -CaseSensitive ($Scenario) { 'cavalier-public-pre' { return 'Auto_1.zks' } 'cavalier-removal-absent' { return 'Manual_2_KMC_CLEANUP.zks' } default { return 'Manual_1_KMC_CAV.zks' } }
}
$KmcPublicOlderSha256 = '983f1f1d7da52614f1e1430dcbedb17b77d4a703f7abcad359bd28b7ff229738'

# ---- The private candidate. The public switch exists as one commit on top of the reviewed source, never on main. The launcher asks before
# anything is recorded or staged: what HEAD changes, where HEAD is, the alias it runs under, and what the packaged DLL itself does.
$KmcPublicSwitchFile = 'src/KingmakerMountedCombat/Integration/CavalierClassService.cs'
$KmcPublicSwitchLine = '        internal static readonly bool OfferedInOrdinaryPlay = {0};'

function Invoke-KmcPublicGit([string]$RepoRoot, [string[]]$Arguments, [int[]]$Expected = @(0)) {
    $ErrorActionPreference = 'Continue'
    $output = @(& git -C $RepoRoot @Arguments 2>$null | ForEach-Object { [string]$_ })
    if ($LASTEXITCODE -notin $Expected) { throw ('The private candidate cannot be read: git ' + $Arguments[0] + ' ended with ' + $LASTEXITCODE + '.') }
    return [pscustomobject]@{ code = $LASTEXITCODE; lines = $output }
}

# True when the DLL's own class sets the switch to true as it loads, false when it leaves it off; anything else is refused.
function Read-KmcPublicSwitch([byte[]]$Dll, [string]$GameRoot) {
    if (-not ('dnlib.DotNet.ModuleDefMD' -as [type])) { [void][Reflection.Assembly]::LoadFrom((Join-Path $GameRoot 'Kingmaker_Data\Managed\UnityModManager\dnlib.dll')) }
    $module = [dnlib.DotNet.ModuleDefMD]::Load($Dll, [dnlib.DotNet.ModuleCreationOptions]$null)
    try {
        $type = $module.Find('KingmakerMountedCombat.Integration.CavalierClassService', $true)
        $field = @(if ($null -ne $type) { $type.Fields | Where-Object { [string]$_.Name -ceq 'OfferedInOrdinaryPlay' } })
        if ($field.Count -ne 1 -or -not $field[0].IsStatic -or -not $field[0].IsInitOnly -or [string]$field[0].FieldType.FullName -cne 'System.Boolean') { throw 'The packaged DLL has not the one read-only public switch.' }
        $writes = @(foreach ($holder in $module.GetTypes()) { foreach ($method in $holder.Methods) { if ($method.HasBody) {
            $body = $method.Body.Instructions
            for ($index = 0; $index -lt $body.Count; $index++) {
                if ($body[$index].OpCode.Code -eq [dnlib.DotNet.Emit.Code]::Stsfld -and [string]$body[$index].Operand.Name -ceq 'OfferedInOrdinaryPlay') {
                    [pscustomobject]@{ type = [string]$holder.FullName; method = [string]$method.Name; value = $(if ($index -gt 0) { [string]$body[$index - 1].OpCode.Code } else { '' }) }
                }
            }
        } } })
        if ($writes.Count -eq 0) { return $false }
        if ($writes.Count -ne 1 -or $writes[0].type -cne 'KingmakerMountedCombat.Integration.CavalierClassService' -or $writes[0].method -cne '.cctor' -or $writes[0].value -cnotin @('Ldc_I4_0','Ldc_I4_1')) { throw 'The packaged DLL sets its public switch in an unknown way.' }
        return $writes[0].value -ceq 'Ldc_I4_1'
    } finally { $module.Dispose() }
}

function Get-KmcPublicPackageDll([string]$PackagePath, [string]$ExpectedSha256) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($PackagePath)
    try {
        $entries = @($zip.Entries | Where-Object { $_.Name -ceq 'KingmakerMountedCombat.dll' })
        if ($entries.Count -ne 1) { throw 'The package does not hold exactly one product DLL.' }
        $memory = New-Object IO.MemoryStream; $stream = $entries[0].Open()
        try { $stream.CopyTo($memory) } finally { $stream.Dispose() }
        $bytes = $memory.ToArray(); $sha = [Security.Cryptography.SHA256]::Create()
        try { $hash = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-','').ToLowerInvariant() } finally { $sha.Dispose() }
        if ($hash -cne $ExpectedSha256) { throw 'The packaged DLL is not the one its manifest names.' }
        return ,$bytes
    } finally { $zip.Dispose() }
}

# A source file of a commit, as git keeps it.
function Get-KmcPublicText([string]$RepoRoot, [string]$Commit, [string]$Path) { return ((Invoke-KmcPublicGit $RepoRoot @('show','--no-color','--no-textconv',($Commit + ':' + $Path))).lines -join "`n") }

# Every place in a commit's source that gives the switch a value, each as its whole line without comments; with the name of its file if that is not the switch's own. Read from the files themselves,
# so that neither a value on the next line, a comment, nor a setting of the one who runs git hides or changes one. A field like this one gets its value where it is declared, or in the static constructor of
# its class: any such constructor is named too, whatever it does.
function Get-KmcPublicSwitchLines([string]$RepoRoot, [string]$Commit) {
    $class = [IO.Path]::GetFileNameWithoutExtension($KmcPublicSwitchFile)
    $files = (Invoke-KmcPublicGit $RepoRoot @('grep','--no-color','--full-name','-l','-e','OfferedInOrdinaryPlay','-e',$class,$Commit,'--','src') @(0,1)).lines
    return (@(foreach ($name in $files) { $path = $name.Substring($Commit.Length + 1); $own = $path -ceq $KmcPublicSwitchFile
        # Comments go, and what stands in quotation marks: neither gives a value.
        $text = [regex]::Replace((Get-KmcPublicText $RepoRoot $Commit $path), '/\*[\s\S]*?\*/|//[^\n]*|\$?@\$?"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|''(?:\\.|[^''\\\n])+''', { param($m) if ($m.Value[0] -ceq [char]'/') { ' ' } else { '""' } })
        foreach ($found in [regex]::Matches($text, '(?m)^.*OfferedInOrdinaryPlay\s*(?:[-+*/%&|^]|<<|>>)?=(?![=>]).*$')) { $(if ($own) { '' } else { $path + ': ' }) + $found.Value.TrimEnd("`r") }
        foreach ($found in [regex]::Matches($text, '\bstatic\s+' + $(if ($own) { '\w+' } else { $class }) + '\s*\(\s*\)\s*(?:\{|=>)')) { $path + ': a static constructor' } }) -join '|')
}

function Assert-KmcPublicCandidate([string]$RepoRoot, [string]$PackagePath, $Manifest, [string]$GameRoot) {
    $head = (Invoke-KmcPublicGit $RepoRoot @('rev-parse','HEAD')).lines[0]
    $branch = (Invoke-KmcPublicGit $RepoRoot @('branch','--show-current')).lines[0]
    if ([string]$Manifest.commit -cne $head -or [string]$Manifest.branch -cne $branch) { throw 'The package was not built from this commit and branch.' }
    if ($branch -cne ('codex/mounted-combat-cavalier-sprint08-' + $head.Substring(0, 8))) { throw 'A public run needs the Sprint 08 run alias of its own commit.' }
    # Main offers the class since 0.3.0, so a candidate of today has no switch commit. Then main and the candidate each hold the one line, switched on, in its own file, and no other file sets it.
    if ((Get-KmcPublicSwitchLines $RepoRoot 'refs/remotes/origin/main') -ceq ($KmcPublicSwitchLine -f 'true')) {
        if ((Invoke-KmcPublicGit $RepoRoot @('merge-base','--is-ancestor','HEAD','refs/remotes/origin/main') @(0,1)).code -eq 0) { throw 'The private candidate is on main.' }
        if ((Get-KmcPublicSwitchLines $RepoRoot 'HEAD') -cne ($KmcPublicSwitchLine -f 'true')) { throw 'Main offers the class, and this candidate does not hold the same one switch.' }
        if (-not (Read-KmcPublicSwitch (Get-KmcPublicPackageDll $PackagePath ([string]$Manifest.dllSha256)) $GameRoot)) { throw 'The packaged DLL has its public switch off.' }
        return
    }
    if (@((Invoke-KmcPublicGit $RepoRoot @('rev-list','--parents','-n','1','HEAD')).lines[0] -split ' ').Count -ne 2) { throw 'The switch commit has not exactly one parent.' }
    # The commit changes the one line and nothing else: one file, and its text is the parent's with that line switched on.
    $changed = (Invoke-KmcPublicGit $RepoRoot @('diff','--no-color','--no-ext-diff','--no-textconv','--no-renames','--raw','HEAD~1','HEAD')).lines
    $one = $changed.Count -eq 1 -and $changed[0] -cmatch ('^:100644 100644 [0-9a-f]+ [0-9a-f]+ M\t' + [regex]::Escape($KmcPublicSwitchFile) + '$')
    if ($one) {
        $before = @((Get-KmcPublicText $RepoRoot 'HEAD~1' $KmcPublicSwitchFile) -split "`n"); $after = @((Get-KmcPublicText $RepoRoot 'HEAD' $KmcPublicSwitchFile) -split "`n")
        $at = @(0..($before.Count - 1) | Where-Object { $_ -ge $after.Count -or $before[$_] -cne $after[$_] })
        $one = $before.Count -eq $after.Count -and $at.Count -eq 1 -and $before[$at[0]].TrimEnd("`r") -ceq ($KmcPublicSwitchLine -f 'false') -and $after[$at[0]].TrimEnd("`r") -ceq ($KmcPublicSwitchLine -f 'true')
    }
    if (-not $one) { throw 'The last commit is not exactly the public switch.' }
    # Main neither holds this commit nor has the switch on in any file: it holds the one line, switched off, or none, and nothing else that gives it a value.
    [void](Invoke-KmcPublicGit $RepoRoot @('rev-parse','--verify','--quiet','refs/remotes/origin/main'))
    if ((Invoke-KmcPublicGit $RepoRoot @('merge-base','--is-ancestor','HEAD','refs/remotes/origin/main') @(0,1)).code -eq 0) { throw 'The private candidate is on main.' }
    if ((Get-KmcPublicSwitchLines $RepoRoot 'refs/remotes/origin/main') -cnotin @('', ($KmcPublicSwitchLine -f 'false'))) { throw 'The public switch is on in main, or main sets it in a way this launcher does not know.' }
    if (-not (Read-KmcPublicSwitch (Get-KmcPublicPackageDll $PackagePath ([string]$Manifest.dllSha256)) $GameRoot)) { throw 'The packaged DLL has its public switch off.' }
}

# ---- The save a run loads: copied from the root of a producer whose launch completed, whose final reader passed and whose files are unchanged.
function Get-KmcPublicSource([string]$LabRoot, $BudgetRecord, [string]$Scenario, [string]$ProducerRunId, [string]$ExpectedSha256) {
    if (-not (Test-KmcPublicProducer $Scenario $ProducerRunId) -or $ExpectedSha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'This public run does not load from that producer.' }
    $older = $Scenario -ceq 'cavalier-public-pre'; $absent = $Scenario -ceq 'cavalier-removal-absent'
    $evidenceParent = Join-Path $LabRoot 'runtime-evidence'; $staging = Join-Path $LabRoot 'runtime-staging'
    $evidence = Assert-KmcChildPath (Join-Path $evidenceParent $ProducerRunId) $evidenceParent 'public producer evidence'
    $gamePath = Join-Path $evidence 'runtime-game-result.json'
    $result = Read-KmcJson (Join-Path $evidence 'runtime-result.json'); $request = Read-KmcJson (Join-Path $evidence 'runtime-request.json'); $game = Read-KmcJson $gamePath; $root = Read-KmcJson (Join-Path $evidence 'isolated-campaign-root.json')
    $produced = if ($older) { 'cavalier-isolated-create' } else { Get-KmcPublicPlannedScenario $ProducerRunId }
    foreach ($row in @($result,$request,$game)) { if ([string]$row.runId -cne $ProducerRunId -or [string]$row.scenario -cne $produced -or [string]$row.commit -cne [string]$request.commit -or [string]$row.dllSha256 -cne [string]$request.dllSha256) { throw 'The public producer records name different runs.' } }
    if ([string]$result.status -cne 'PASS' -or [string]$game.status -cne 'PASS' -or $result.modsRestored -ne $true -or $result.saveProtectionPassed -ne $true -or (Get-KmcSha256 $gamePath) -cne [string]$result.gameResultSha256 -or [string]$root.runId -cne $ProducerRunId -or @($root.unexpectedLeaves).Count -ne 0) {
        throw 'The public producer is not a passed, restored run with its preserved result.'
    }
    # The older producer's launch stands in a ledger of its own sprint; its one save is pinned here instead.
    if ($older) { if ($ExpectedSha256 -cne $KmcPublicOlderSha256) { throw 'The older save is not the pinned one.' } }
    else {
        $selection = $produced + '/-/launch/' + $ProducerRunId
        $entries = @(@($BudgetRecord.entries) | Where-Object { $null -ne $_ -and $null -ne $_.PSObject.Properties['selection'] -and [string]$_.kind -ceq 'native' -and [string]$_.selection -ceq $selection })
        if ($entries.Count -ne 1 -or [string]$entries[0].status -cne 'completed') { throw 'The public producer has not exactly one completed launch.' }
    }
    $leaf = Get-KmcPublicInputLeaf $Scenario
    $saves = Join-Path (Assert-KmcChildPath (Join-Path $staging ('persistence-' + $ProducerRunId)) $staging 'public producer root') 'Saved Games'
    Assert-KmcNotReparsePoint $saves 'public producer Saved Games'
    $disk = @(Get-ChildItem -LiteralPath $saves -Force); $recorded = @($root.savedGames)
    if ($disk.Count -ne 2 -or $recorded.Count -ne 2) { throw 'The public producer root does not hold exactly its two saves.' }
    foreach ($file in $disk) {
        $row = @($recorded | Where-Object { [string]$_.name -ceq $file.Name })
        Assert-KmcNotReparsePoint $file.FullName 'public producer save'; Assert-KmcNotHardLink $file.FullName 'public producer save'
        if ($file.PSIsContainer -or $row.Count -ne 1 -or [long]$row[0].length -ne $file.Length -or (Get-KmcSha256 $file.FullName) -cne [string]$row[0].sha256) { throw 'The public producer saves changed since its run.' }
    }
    $path = Join-Path $saves $leaf
    if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or (Get-KmcSha256 $path) -cne $ExpectedSha256) { throw 'The producer save is not the pinned one.' }
    $registered = @()
    if ($absent) { $public = $game.cavalierIsolatedCold.public; $saved = $public.removal.cleanup; $ids = Get-KmcPublicPeople $game; Assert-KmcPublicSamePeople $ids $request.cavalierCold; Assert-KmcPublicRegistered $public.removal.registered; $registered = @($public.removal.registered) }
    else { $created = $game.cavalierIsolatedCreate; $saved = $created.manual }
    if (-not $older -and [string]$saved.sha256 -cne $ExpectedSha256) { throw 'The producer recorded another save than the pinned one.' }
    $manual = [ordered]@{ internalName = $(if ($older) { Get-KmcPublicSaveName $path } elseif ($absent) { 'KMC_CLEANUP' } else { 'KMC_CAV' }); fileName = $leaf; sha256 = $ExpectedSha256; length = [long](Get-Item -LiteralPath $path).Length; lastWriteTimeUtcTicks = 0
        gameId = [string]$saved.gameId; gameName = [string]$saved.gameName; area = [string]$saved.area }
    $source = [ordered]@{ producerRunId = $ProducerRunId; manual = $manual }
    if ($absent) { foreach ($name in @('mainId','ownerId','petId','pawOwnerId','pawPetId')) { $source[$name] = [string]$ids.$name } }
    else {
        $source.mainId = [string]$created.world.mainActor
        if ($Scenario -ceq 'cavalier-mammoth-cold') {
            $source.ownerId = $created.public.horseRider; $source.petId = $created.public.horse
            $source.pawOwnerId = $created.public.dogRider; $source.pawPetId = $created.public.dog
            $source.chargeTargetId = $created.public.hostile
        }
        elseif (-not $older) { $source.ownerId = [string]$created.public.saved.sword.id; $source.petId = [string]$created.public.saved.sword.pet.id; $source.pawOwnerId = [string]$created.public.saved.paw.id; $source.pawPetId = [string]$created.public.saved.paw.pet.id }
    }
    return [pscustomobject]@{ path = $path; sha256 = $ExpectedSha256; commit = [string]$result.commit; dllSha256 = [string]$result.dllSha256; older = $older; registered = $registered; request = $source }
}

# The name the game gave its first autosave is in the save's own header.
function Get-KmcPublicSaveName([string]$Path) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $reader = New-Object IO.StreamReader($zip.GetEntry('header.json').Open())
        try { return [string]($reader.ReadToEnd() | ConvertFrom-Json).Name } finally { $reader.Dispose() }
    } finally { $zip.Dispose() }
}

# The main character, the two Cavaliers and their companions as a removal run itself loaded them. Its request named them before; the two must agree.
function Get-KmcPublicPeople($Game) {
    $cold = Read-KmcPublic $Game 'cavalierIsolatedCold'
    return [pscustomobject]@{ mainId = [string](Read-KmcPublic $cold 'world.mainActor'); ownerId = [string](Read-KmcPublic $cold 'public.sword.loaded.id'); petId = [string](Read-KmcPublic $cold 'public.sword.loaded.pet.id')
        pawOwnerId = [string](Read-KmcPublic $cold 'public.paw.loaded.id'); pawPetId = [string](Read-KmcPublic $cold 'public.paw.loaded.pet.id') }
}
function Assert-KmcPublicSamePeople($People, $Named) {
    foreach ($name in @('mainId','ownerId','petId','pawOwnerId','pawPetId')) { Assert-KmcPublic (-not [string]::IsNullOrWhiteSpace($People.$name) -and (Read-KmcPublic $Named $name) -ceq $People.$name) ('the request names another ' + $name + ' than the removal run loaded') }
}

# Both questions at once, before anything is recorded, and the same once more under the lock: this package is the private candidate, and the run
# whose save it loads was made by the very same one. Only the older save of PRE comes from another build, and is pinned instead.
function Get-KmcPublicAdmission([string]$RepoRoot, [string]$PackagePath, $Manifest, [string]$GameRoot, [string]$LabRoot, $BudgetRecord, [string]$Scenario, [string]$ProducerRunId, [string]$ExpectedSha256, [string]$Consumer) {
    Assert-KmcPublicCandidate $RepoRoot $PackagePath $Manifest $GameRoot
    if (Test-KmcPublicScenario $Scenario 'Create') { return $null }
    if (!(Test-KmcPublicProducer $Scenario $ProducerRunId $Consumer)) { throw 'The public run and its producer do not match.' }
    $source = Get-KmcPublicSource $LabRoot $BudgetRecord $Scenario $ProducerRunId $ExpectedSha256
    Assert-KmcPublicSameCandidate $source $Manifest
    if ($Scenario -ceq 'cavalier-mammoth-cold') {
        $check = ConvertTo-Json -InputObject $source.request -Depth 5 | ConvertFrom-Json
        Assert-KmcPublicRequest ([pscustomobject]@{runId=$Consumer;scenario=$Scenario;cavalierCold=$check})
        Assert-KmcStrikeProducerPackage $LabRoot $Consumer $ProducerRunId $PackagePath $Manifest -Comparison
    }
    return $source
}
function Assert-KmcPublicSameCandidate($Source, $Manifest) {
    if (-not $Source.older -and ([string]$Source.commit -cne [string]$Manifest.commit -or [string]$Source.dllSha256 -cne [string]$Manifest.dllSha256)) { throw 'The public producer ran another candidate than this package.' }
}

# What the observer of the start without the mod is told: the launcher's two locks, and who must be there and who must not.
function Get-KmcPublicObserver([string]$LabRoot, $Source) {
    $state = Join-Path $LabRoot 'runtime-state'
    return [ordered]@{ lockPath = (Join-Path $state 'active-transaction.lock'); livePath = (Join-Path $state 'cavalier-publication-live.lock'); fighterIds = @([string]$Source.request.ownerId,[string]$Source.request.pawOwnerId)
        formerPetIds = @([string]$Source.request.petId,[string]$Source.request.pawPetId); fighterClassGuid = '48ac8db94d5de7645906c7d0ad3bcfbd' }
}

# The run's own root, made under the lock before the game starts: empty for a new campaign, or with an ordinary copy of the one save.
function New-KmcPublicRoot($Lock, [string]$RuntimeStaging, [string]$Scenario, $Manifest, $Source) {
    [void](Assert-KmcRuntimeLockOwner $Lock)
    Assert-KmcNotReparsePoint $RuntimeStaging 'runtime staging root'
    $root = Assert-KmcChildPath (Join-Path $RuntimeStaging ('persistence-' + [string]$Lock.RunId)) $RuntimeStaging 'owned public run root'
    if (Test-Path -LiteralPath $root) { throw 'The public run root already exists; refusing ambiguous ownership.' }
    foreach ($folder in @('Saved Games','Areas')) { [void][IO.Directory]::CreateDirectory((Join-Path $root $folder)) }
    Assert-KmcNotReparsePoint $root 'owned public run root'
    $operations = switch -CaseSensitive ($Scenario) { 'cavalier-removal' { @('native-menu-load','cleanup-save') } 'cavalier-removal-absent' { @('native-menu-load-without-the-mod') } default { if ($null -eq $Source) { @('native-new-game','first-autosave','builder-hires','manual-save') } else { @('native-menu-load') } } }
    if ($null -ne $Source) {
        Assert-KmcPublicSameCandidate $Source $Manifest
        $copy = Join-Path (Join-Path $root 'Saved Games') ([string]$Source.request.manual.fileName)
        Copy-Item -LiteralPath $Source.path -Destination $copy
        $file = Get-Item -LiteralPath $copy; if ($file.IsReadOnly) { $file.IsReadOnly = $false }
        Assert-KmcNotHardLink $copy 'public run copy'
        if ((Get-KmcSha256 $copy) -cne [string]$Source.sha256) { throw 'The copied save differs from the pinned one.' }
    }
    Write-KmcJsonAtomic (Join-Path $root 'owner.json') ([ordered]@{ runId = [string]$Lock.RunId; transactionToken = [string]$Lock.Token; scenario = $Scenario; sourceSha256 = $(if ($null -eq $Source) { $null } else { [string]$Source.sha256 })
        producerRunId = $(if ($null -eq $Source) { $null } else { [string]$Source.request.producerRunId }); saveRoot = (Join-Path $root 'Saved Games'); packageSha256 = [string]$Manifest.packageSha256; dllSha256 = [string]$Manifest.dllSha256; declaredOperations = @($operations) })
    return $root
}

# What the root holds after the game has ended, hashed into the evidence; returns what is wrong with it.
function Write-KmcPublicInventory([string]$RuntimeStaging, [string]$EvidenceRoot, [string]$RunId, [string]$Scenario, [string]$SourceSha256) {
    $root = Assert-KmcChildPath (Join-Path $RuntimeStaging ('persistence-' + $RunId)) $RuntimeStaging 'owned public run root'
    $leaves = @(Get-ChildItem -LiteralPath (Join-Path $root 'Saved Games') -Force | ForEach-Object { [ordered]@{ name = $_.Name; directory = [bool]$_.PSIsContainer; length = $(if ($_.PSIsContainer) { 0 } else { [long]$_.Length }); sha256 = $(if ($_.PSIsContainer) { $null } else { Get-KmcSha256 $_.FullName }) } })
    $inputLeaf = Get-KmcPublicInputLeaf $Scenario
    $declared = if (Test-KmcPublicScenario $Scenario 'Create') { @('Auto_1.zks','Manual_1_KMC_CAV.zks') } elseif ($Scenario -ceq 'cavalier-removal') { @($inputLeaf,'Manual_2_KMC_CLEANUP.zks') } else { @($inputLeaf) }
    # Only the engine itself may touch the one save it loads, and only without the mod (its own count of loads in the header).
    $unexpected = @($leaves | Where-Object { $_.directory -or $_.name -cnotin $declared -or ($SourceSha256 -and $_.name -ceq $inputLeaf -and $Scenario -cne 'cavalier-removal-absent' -and $_.sha256 -cne $SourceSha256) } | ForEach-Object { $_.name })
    Write-KmcJsonAtomic (Join-Path $EvidenceRoot 'isolated-campaign-root.json') ([ordered]@{ schemaVersion = 1; runId = $RunId; root = $root; savedGames = $leaves
        areasFileCount = @(Get-ChildItem -LiteralPath (Join-Path $root 'Areas') -Recurse -Force -File).Count; unexpectedLeaves = $unexpected })
    if ($unexpected.Count -ne 0) { return ('The public run root holds an undeclared or changed save: ' + ($unexpected -join ', ')) }
    return $null
}

# ---- The readers. They judge the record, not its verdict, and what they expect comes from the charter and from the producer's own record.
$KmcPublicCavalier = 'a6e90935699aeabbd4a3f3b15fe9f5f0'
$KmcPublicMounts = @{ Horse = '4016c7db400ab721ff125aef9e65e202'; RidingDog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }

function Assert-KmcPublic([bool]$Condition, [string]$What) { if (-not $Condition) { throw ('Public Cavalier run: ' + $What) } }
# A named value of the record; a missing one is refused, never read as nothing.
function Read-KmcPublic($Record, [string]$Path) {
    $value = $Record
    foreach ($name in $Path.Split('.')) {
        if ($null -eq $value -or $null -eq $value.PSObject.Properties[$name]) { throw ('Public Cavalier run: the record lacks ' + $Path) }
        $value = $value.PSObject.Properties[$name].Value
    }
    return ,$value
}
function Read-KmcPublicRows($Record, [string]$Path) { $value = Read-KmcPublic $Record $Path; return $value }
function Test-KmcPublicSame($Left, $Right) { return [string]::Equals((ConvertTo-Json -InputObject $Left -Depth 12 -Compress), (ConvertTo-Json -InputObject $Right -Depth 12 -Compress), [StringComparison]::Ordinal) }
function Test-KmcPublicList($Value, [string[]]$Expected) { return $Value -is [array] -and (@($Value) -join '|') -ceq ($Expected -join '|') -and @($Value).Count -eq $Expected.Count }
function Read-KmcPublicFlag($Record, [string]$Path, [bool]$Expected) { $value = Read-KmcPublic $Record $Path; Assert-KmcPublic ($value -is [bool] -and $value -eq $Expected) ($Path + ' is not ' + $Expected) }
function Read-KmcPublicNumber($Record, [string]$Path, [long]$Expected) { $value = Read-KmcPublic $Record $Path; Assert-KmcPublic ((Test-KmcManifestJsonInteger $value) -and [long]$value -eq $Expected) ($Path + ' is not ' + $Expected) }

# The game shows its class list as it stands: the base classes by name, then the prestige classes. The class stands in its place among the base
# classes, and every other entry is where it was. A problem in words, or nothing.
function Get-KmcCavalierPlaceProblem($Before, $Offered, $Listed, [string]$own = 'a6e90935699aeabbd4a3f3b15fe9f5f0') {
    $before = @($Before); $offered = @($Offered); $rows = @($Listed); $others = @($offered | Where-Object { $_ -cne $own })
    if ($offered.Count -ne $before.Count + 1 -or ($others -join '|') -cne ($before -join '|')) { return 'the offered list is not the native one with the class in it once' }
    if ((@($rows | ForEach-Object { [string]$_.id }) -join '|') -cne ($offered -join '|') -or @($rows | Where-Object { $_.name -isnot [string] -or $_.name -ceq '' -or $_.prestige -isnot [bool] }).Count) { return 'the listed classes are not the offered ones by name and kind' }
    $at = [Array]::IndexOf($offered, $own); $name = $rows[$at].name
    if ($rows[$at].prestige) { return 'the class is listed as a prestige class' }
    $first = @($rows | Select-Object -First $at); $rest = @($rows | Select-Object -Skip ($at + 1))
    if (@($first | Where-Object { $_.prestige -or [string]::Compare($_.name, $name, [StringComparison]::CurrentCulture) -gt 0 }).Count -or
        @($rest | Where-Object { -not $_.prestige -and [string]::Compare($_.name, $name, [StringComparison]::CurrentCulture) -lt 0 }).Count) { return 'the class is not in its place by name among the base classes' }
    return ''
}

function Assert-KmcPublicOffer($Public) {
    Assert-KmcPublic ((Read-KmcPublic $Public 'route') -ceq 'Offer') 'the class did not come by the public offer'
    Read-KmcPublicFlag $Public 'switchOn' $true
    Read-KmcPublicFlag $Public 'privateAuthorization' $false
    $before = Read-KmcPublic $Public 'classesBefore'; $offered = Read-KmcPublic $Public 'classesOffered'; $after = Read-KmcPublic $Public 'classesAfter'
    Assert-KmcPublic ($before -is [array] -and @($before).Count -ge 2 -and @($before | Where-Object { $_ -isnot [string] -or $_ -cnotmatch '^[0-9a-f]{32}$' }).Count -eq 0 -and @($before) -cnotcontains $KmcPublicCavalier) 'the native class list before the offer is not a list without the class'
    $listed = Read-KmcPublic $Public 'classesListed'; $place = if ($offered -is [array] -and $listed -is [array]) { Get-KmcCavalierPlaceProblem $before $offered $listed } else { 'the offered classes are not lists' }
    Assert-KmcPublic ($place -ceq '') $place
    Assert-KmcPublic (Test-KmcPublicList $after @($before)) 'the native class list is not restored'
}

# The favored class. Beside the mod that has them, every list of it that offers the fighter (the run records them all: everybody's own, the
# half-elf's second and the eclectic trait's among them) offers the Cavalier in its place by name; a new Cavalier can take it, is
# offered the general rewards and gains the one he takes, and going back leaves no trace. Without that mod: nothing.
# The three ids are those of its version 1.3.1, the one installed here; a version without one of these lists needs this reader changed.
$KmcPublicFavored = @{ list = '27947ef789544982a437200c3189c59a'; halfElf = 'e6a72a23e75545bc9a57a6b94ffc8b69'; eclectic = 'a331e9bb4906406da1888b4d4e6a2254'; entry = '4fc48e144cf79bfdec28bf48203bf084'; hitPoint = 'c16eded5cc1948faab43177135fc7845'; partialRank = 'e2aa9c64c4a20ac03e39e52e2c4897d3' }
function Assert-KmcPublicFavored($Public, [bool]$Beside) {
    $lists = Read-KmcPublic $Public 'favoredLists'; $row = Read-KmcPublic $Public 'paw.favored'
    if (-not $Beside) { Assert-KmcPublic ($null -eq $lists -and $null -eq $row) 'a favored class entry without the mod that has them'; return }
    foreach ($name in @('list','halfElf','eclectic')) { Assert-KmcPublic ($lists -is [array] -and @($lists | Where-Object { $_.id -ceq $KmcPublicFavored[$name] }).Count -eq 1) ('a list of favored classes was not recorded: ' + $name) }
    foreach ($list in @($lists)) {
        $ids = @($list.listed | ForEach-Object { [string]$_.id }); $place = Get-KmcCavalierPlaceProblem @($ids | Where-Object { $_ -cne $KmcPublicFavored.entry }) $ids $list.listed $KmcPublicFavored.entry
        Assert-KmcPublic ($place -ceq '') ('the list ' + $list.name + ' of favored classes: ' + $place)
    }
    # The whole skill rank follows two halves, so a first level is offered the hit point and the half.
    Assert-KmcPublic ((@($row.offered | ForEach-Object { [string]$_.feature } | Sort-Object) -join '|') -ceq ($KmcPublicFavored.hitPoint + '|' + $KmcPublicFavored.partialRank)) 'a favored Cavalier is not offered exactly the general rewards'
    Assert-KmcPublic ($row.reward -ceq $KmcPublicFavored.hitPoint -and (Test-KmcManifestJsonInteger $row.rank) -and [long]$row.rank -eq 1 -and (Test-KmcManifestJsonInteger $row.hitPoints) -and (Test-KmcManifestJsonInteger $row.hitPointsAfter) -and [long]$row.hitPointsAfter -eq [long]$row.hitPoints + 1) 'the bonus hit point of a favored Cavalier did not arrive'
    $added = @(@($row.during.ofMod) | Where-Object { @($row.before.ofMod) -cnotcontains $_ })
    Assert-KmcPublic (($added -join '|') -ceq 'CavalierFavoredClassProgression:1|CavalierFavoredClassSelection:1' -and @($row.during.ofMod).Count -eq @($row.before.ofMod).Count + 2) 'the favored class changed something else of the mod'
    Assert-KmcPublic (Test-KmcPublicSame $row.before $row.after) 'the favored class changed and changed back does not end where it began'
}

# What the charter gives a Cavalier of these two orders at levels 1 and 2, each thing once: the class and its choices, and nothing else of the
# mod. The choices of By My Honor are the player's own and come from the builder's record.
function Get-KmcPublicFeatures([string]$Order, [bool]$Gendarme, [int]$Level, [string[]]$Honor = @()) {
    $names = @('CavalierChallengeFeature','CavalierMountFeature','CavalierMountProgression','CavalierOrderSelection','CavalierProficiencies','CavalierProgression',"CavalierOrder$($Order)Progression","Cavalier$($Order)ChallengeFeature")
    $names += if ($Order -ceq 'Paw') { @('CavalierPawMountSelection','CavalierMountRidingDog') } else { @('CavalierMountSelection','CavalierMountHorse') }
    $names += if ($Gendarme) { @('CavalierCombatFeatSelection') } else { @('CavalierTacticianFeature','CavalierTacticianSelection') }
    if ($Level -ge 2) { $names += if ($Order -ceq 'Paw') { @('CavalierPawWardFeature') } else { @('CavalierByMyHonorFeature','CavalierHonorAlignmentSelection','CavalierHonorSaveSelection') + $Honor } }
    $rows = [string[]]@($names | ForEach-Object { $_ + ':1' }); [Array]::Sort($rows, [StringComparer]::Ordinal); return $rows
}
$KmcPublicSkills = @{ Base = @('SkillAthletics','SkillMobility','SkillPersuasion'); Sword = @('SkillKnowledgeWorld','SkillLoreReligion'); Paw = @('SkillLoreNature') }

# One Cavalier of the two, at one level, as the charter describes it (class and archetype, order, bond, skills, pools, abilities, pet and
# companion rank). The mount has exactly the levels of its native companion class and has none left to take.
function Assert-KmcPublicPair($Row, [ValidateSet('Sword','Paw')][string]$Order, [int]$Level, [string]$What, [string[]]$Honor = @()) {
    $paw = $Order -ceq 'Paw'; $mount = if ($paw) { 'RidingDog' } else { 'Horse' }
    Assert-KmcPublic ((Read-KmcPublic $Row 'race') -ceq $(if ($paw) { 'Halfling' } else { 'Human' })) ($What + ': race')
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'classes') @("CavalierClass:$Level" + $(if ($paw) { '/CavalierGendarmeArchetype' } else { '' }))) ($What + ': class, level or archetype')
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'classIds') @($KmcPublicIds['Class'] + ":$Level" + $(if ($paw) { '/' + $KmcPublicIds['Archetype.Gendarme'] } else { '' }))) ($What + ': class, level or archetype by its identity')
    Read-KmcPublicNumber $Row 'level' $Level
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'orders') @($Order)) ($What + ': not exactly its one order')
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'bonds') @($mount)) ($What + ': not exactly its one mount bond')
    Read-KmcPublicNumber $Row 'ownedPets' 1
    Read-KmcPublicNumber $Row 'rank' $Level
    $id = Read-KmcPublic $Row 'id'
    Assert-KmcPublic ($id -is [string] -and $id.Length -gt 0 -and (Read-KmcPublic $Row 'pet.master') -ceq $id -and (Read-KmcPublic $Row 'pet.id') -cne $id -and (Read-KmcPublic $Row 'pet.blueprint') -ceq $KmcPublicMounts[$mount]) ($What + ': the mount is not its own')
    # The native companion table: 2 hit dice at rank 1, 3 at rank 2.
    Read-KmcPublicNumber $Row 'pet.characterLevel' (1 + $Level)
    Read-KmcPublicNumber $Row 'pet.classLevel' (1 + $Level)
    Read-KmcPublicFlag $Row 'pet.canLevelUp' $false
    $mounts = @(Read-KmcPublicRows $Row 'mounts'); $own = (Read-KmcPublic $Row 'pet.id') + ':' + $KmcPublicMounts[$mount] + ':' + $id
    Assert-KmcPublic (@($mounts | Where-Object { $_ -ceq $own }).Count -eq 1 -and @($mounts | Where-Object { $_.EndsWith(':' + $id, [StringComparison]::Ordinal) }).Count -eq 1 -and @($mounts | Where-Object { $_ -cnotmatch '^[^:]+:[0-9a-f]{32}:[^:]+$' }).Count -eq 0) ($What + ': a mount without a master, or a second one, is in the world: ' + ($mounts -join ', '))
    $features = @(Read-KmcPublicRows $Row 'ofMod'); $has = { param($Name) $features -ccontains ($Name + ':1') }
    $orders = @('Sword','Lion','Cockatrice','Shroud','Paw','Flame')
    Assert-KmcPublic ((& $has ('CavalierOrder' + $Order + 'Progression')) -and @($orders | Where-Object { $_ -cne $Order -and (& $has ('CavalierOrder' + $_ + 'Progression')) }).Count -eq 0 -and (& $has ('CavalierMount' + $mount)) -and (& $has 'CavalierChallengeFeature')) ($What + ': its features are not those of its order')
    Assert-KmcPublic ((& $has 'CavalierTacticianFeature') -ne $paw -and (& $has 'CavalierPawWardFeature') -eq ($paw -and $Level -ge 2)) ($What + ': Tactician or Danger Ward does not follow the path')
    $expected = @(Get-KmcPublicFeatures $Order $paw $Level $Honor)
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'ofMod') $expected) ($What + ': the mod gave other features than the charter, or one of them twice: ' + (@(Compare-Object $expected $features | ForEach-Object { $_.SideIndicator + $_.InputObject }) -join ', '))
    $skills = @(Read-KmcPublicRows $Row 'skills'); Assert-KmcPublic (@(@($KmcPublicSkills.Base) + $KmcPublicSkills[$Order] | Where-Object { $skills -cnotcontains $_ }).Count -eq 0) ($What + ': a class skill of the class or the order is missing')
    $abilities = @('CavalierChallengeAbility') + $(if (-not $paw) { @('CavalierTacticianAbility') } elseif ($Level -ge 2) { @('CavalierPawWardAbility') } else { @() })
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'abilities') $abilities) ($What + ': its abilities are ' + (@(Read-KmcPublicRows $Row 'abilities') -join ', '))
    $pools = @('CavalierChallengeResource:1/1') + $(if (-not $paw) { @('CavalierTacticianResource:1/1') } elseif ($Level -ge 2) { @('CavalierPawWardFortitudeResource:1/1','CavalierPawWardReflexResource:1/1','CavalierPawWardWillResource:1/1') } else { @() })
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'pools') $pools) ($What + ': its limited uses are ' + (@(Read-KmcPublicRows $Row 'pools') -join ', '))
}

function Assert-KmcPublicLadder($Rows, [bool]$Halfling) {
    $orders = @('Cockatrice','Flame','Lion','Paw','Shroud','Sword')
    Assert-KmcPublic ((@($Rows | ForEach-Object { [string]$_.order } | Sort-Object) -join '|') -ceq ($orders -join '|')) 'not the six orders were offered'
    foreach ($row in @($Rows)) {
        $may = $Halfling -or [string]$row.order -cne 'Paw'
        Assert-KmcPublic ($row.can -is [bool] -and $row.can -eq $may -and [string]::IsNullOrWhiteSpace([string]$row.reason) -eq $may) ('the Order of the ' + $row.order + ' is ' + $(if ($may) { 'not freely offered' } else { 'offered to a human, or refused without a reason' }))
    }
}

# The native builder's own record of a level.
function Assert-KmcPublicLevel($Level, [int]$Number, [string]$Class, [string[]]$Choices) {
    Read-KmcPublicNumber $Level 'nextLevel' $Number
    Assert-KmcPublic ((Read-KmcPublic $Level 'mode') -ceq $(if ($Number -eq 1) { 'CharGen' } else { 'LevelUp' }) -and (Read-KmcPublic $Level 'class') -ceq $Class) "builder level $Number is not one of $Class"
    $made = if ($null -ne $Level.PSObject.Properties['choices']) { @($Level.choices) } else { @() }
    foreach ($choice in $Choices) { Assert-KmcPublic ($made -ccontains $choice) ("builder level $Number lacks " + $choice) }
    foreach ($row in @($Level.PSObject.Properties | Where-Object { $_.Name.EndsWith('DuplicateAccepted', [StringComparison]::Ordinal) })) { Assert-KmcPublic ($row.Value -is [bool] -and -not $row.Value) ($row.Name + ': the game took one choice twice') }
    foreach ($row in @($Level.PSObject.Properties | Where-Object { $_.Name.EndsWith('IllegalAttempts', [StringComparison]::Ordinal) })) {
        Assert-KmcPublic (@($row.Value | Where-Object { $_.accepted -ne $false }).Count -eq 0) ($row.Name + ': the game accepted a refused choice')
    }
}

# What a selection of the builder's record was filled with, exactly once.
function Get-KmcPublicChoice($Level, [string]$Selection) {
    $made = @(@(Read-KmcPublicRows $Level 'choices') | Where-Object { ([string]$_).StartsWith($Selection + '=', [StringComparison]::Ordinal) })
    Assert-KmcPublic ($made.Count -eq 1) ('the choice ' + $Selection + ' was made ' + $made.Count + ' times')
    return ([string]$made[0]).Substring($Selection.Length + 1)
}
# A feat he chose for the class is on him exactly once, at rank one; what other mods or the game add beside it is no question here.
function Assert-KmcPublicFeat($Row, [string]$Feat, [string]$What) {
    $held = @(@(Read-KmcPublicRows $Row 'features') | Where-Object { ([string]$_).StartsWith($Feat + ':', [StringComparison]::Ordinal) })
    Assert-KmcPublic ($Feat.Length -gt 0 -and $held.Count -eq 1 -and $held[0] -ceq ($Feat + ':1')) ($What + ': the chosen feat ' + $Feat + ' is not there exactly once at rank one, but as: ' + ($held -join ', '))
}

# The choices of the mod as the game files them (Domain/CavalierBlueprintIds.cs), and the eleven native teamwork feats, as Cavalier Tactician pins
# them (CavalierTactician.ps1).
$KmcPublicChoices = @{ Order = 'e693019104b2ceeed95524e6c57757be'; Tactician = '0067e86b72d5971a30deeedbd6229b4e'; Combat = 'af40636dca86e435b03900a3c4d4b67c'; Mount = 'ae01aac3ed65d90e7acc46b66356e0cd'; PawMount = '89cf56b0a158b32424dbc8fcf6f23a66'
    HonorAlignment = '6532012e7da0e3868cdd31aa560a92c9'; HonorSave = '3530f3f3c8c483567aa9b8c1704b9362' }
$KmcPublicChosen = @{ Sword = '1584aaa4ad32ff2b3f86e5513b84759a'; Paw = '0d0cbac4f09f70ecf4c9a4d8ba2dec59'; Horse = 'b9cfcda10883b8e6a33f85f7ba829127'; RidingDog = 'ddc68d9a8dd9645929f41037a8efdb9d' }
$KmcPublicTeamwork = [ordered]@{ AlliedSpellcaster = '9093ceeefe9b84746a5993d619d7c86f'; BackToBack = 'c920f2cd2244d284aa69a146aeefcb2c'; CoordinatedDefense = '992fd59da1783de49b135ad89142c6d7'; CoordinatedManeuvers = 'b186cea78dce3a04aacff0a81786008c'
    Outflank = '422dab7309e1ad343935f33a4d6e9f11'; PreciseStrike = '5662d1b793db90c4b9ba68037fd2a768'; ShakeItOff = '6337b37f2a7c11b4ab0831d6780bce2a'; ShieldedCaster = '0b707584fc2ea724aa72c396c2230dc7'; ShieldWall = '8976de442862f82488a4b138a0a89907'
    SiezeTheMoment = '1191ef3065e6f8e4f9fbe1b7e3c0f760'; TandemTrip = 'd26eb8ab2aabd0e45a4d7eec0340bbce' }

$KmcPublicHonor = [ordered]@{ CavalierHonorLawfulGood = '8f2dd3b21869b8876685eb79e96c6884'; CavalierHonorNeutralGood = '87c062ec570a5549ce96481eabab7dae'; CavalierHonorChaoticGood = 'd4228d8438054780d136796e94111ab4'; CavalierHonorLawfulNeutral = '74b80a78b2173906e8f5a97fc5303197'
    CavalierHonorTrueNeutral = 'fc7a9fa74f1df84a98ea1095aeece70f'; CavalierHonorChaoticNeutral = 'e52a73e3ac24c8c554cd626e77e37baf'; CavalierHonorLawfulEvil = '67e7715e7b53896c29ecb0bf79e65cc8'; CavalierHonorNeutralEvil = '92f258fa6c636fcbdceb5edff26cda69'; CavalierHonorChaoticEvil = 'ac364eb7592ec7e352c4a85dd1483b16' }
$KmcPublicHonorSave = [ordered]@{ CavalierHonorFortitude = 'a4591ccb2c194181ed982a7f776d4f73'; CavalierHonorReflex = '2fd555bd47aa5717a77208f8482167d4'; CavalierHonorWill = '697fb24ca65502ce3f53a70916019f13' }

# The other identities the readers judge by (Domain/CavalierBlueprintIds.cs and the companion service); the gate compares all of them with the product.
$KmcPublicIds = @{ 'Class' = 'a6e90935699aeabbd4a3f3b15fe9f5f0'; 'Archetype.Gendarme' = '25d03c8015ffc2c5485ec5a7251a176b'; 'Progression' = '61b188a84459c0b2da215abe64d116bf'; 'Proficiencies' = 'd5c8e0ca898382ba8f1015019d2bec25'; 'OrderSelection' = 'e693019104b2ceeed95524e6c57757be'; 'Bond.Feature' = 'e7ba6ce3eee7d3f2d65060db323101ed'; 'FavoredClass.Progression' = '4fc48e144cf79bfdec28bf48203bf084'
    'Challenge.Feature' = '9fbfdc4497a6bfc289c20381bf90dd31'; 'Challenge.Ability' = 'baafaf605cf7ae6d09d4f054690406c5'; 'Challenge.Resource' = '41793a4d36279bbceeca0b2d0a3eaa6f'
    'Tactician.Feature' = '7f5fd6c77bd7ac53d3446e43acb9f243'; 'Tactician.Selection' = '0067e86b72d5971a30deeedbd6229b4e'; 'Tactician.Ability' = 'f7b00160924a01a3b4abe63e91a3b2d4'; 'Tactician.Resource' = '6fcc16a6de4db5a16f804dfad3dcc7d8'
    'Gendarme.CombatSelection' = 'af40636dca86e435b03900a3c4d4b67c'; 'Bond.Selection' = 'ae01aac3ed65d90e7acc46b66356e0cd'; 'Bond.PawSelection' = '89cf56b0a158b32424dbc8fcf6f23a66'; 'Bond.Progression' = 'a1762daa510ac89e28120399e864437e'; 'Bond.Horse' = 'b9cfcda10883b8e6a33f85f7ba829127'; 'Bond.RidingDog' = 'ddc68d9a8dd9645929f41037a8efdb9d'
    'Order.Sword' = '1584aaa4ad32ff2b3f86e5513b84759a'; 'Order.Sword.Challenge' = '5105103b59d4c14a34fa43a983300c39'; 'Order.Sword.Ability2' = 'b0a50be9f9dc1b1a3e470aa59831ae6e'; 'Order.Sword.HonorAlignmentSelection' = '6532012e7da0e3868cdd31aa560a92c9'; 'Order.Sword.HonorSaveSelection' = '3530f3f3c8c483567aa9b8c1704b9362'
    'Order.Paw' = '0d0cbac4f09f70ecf4c9a4d8ba2dec59'; 'Order.Paw.Challenge' = 'fc48ae0eca1db8dffa215a6ba501a0ef'; 'Order.Paw.Ability2' = 'c6d94fe98dff6025d151debee6554fab'; 'Order.Paw.Ward.Ability' = '69b3dc7581a7b1d9c24e3f5e97155a0d'
    'Order.Paw.Ward.Fortitude.Resource' = '3a7d7dd08a79c2c5e9825287f9efda2b'; 'Order.Paw.Ward.Reflex.Resource' = '5140e4036be8d5accbc3a3409346a376'; 'Order.Paw.Ward.Will.Resource' = '81b4ed99145b35d86b933c1410d50ea4'
    'Order.Paw.Ward.Will.Ability' = '9891e03ee2d31edd10a36cf70fca7396'; 'Order.Paw.Ward.Will.Buff' = '32856f6bc8ed6614615c215071957a9d'; 'Order.Paw.Ward.Toggle' = '3153e7c406cf55eea13e28bfc307300b'; 'Order.Paw.Ward.ToggleBuff' = '8ed41dab8e42b64cb5709668cde42ed3' }
$KmcPublicControls = @{ MountCompanion = 'f053faad986631688defa003cd7bda0e'; MountState = '26151090ad4744ea96dbb7e0537a4a7f'; Dismount = '3af2b81f4d72bbb30501fa730fcdf36e'; MountedCharge = 'd79eaec224a7a832e738eb81baef9d49' }
$KmcPublicDogSize = '92fb07c3d6e14a58bd23c8e1f47a0d69'
$KmcPublicFighter = '48ac8db94d5de7645906c7d0ad3bcfbd'

# The feat a Cavalier chose at level 1, with its identity: one the choice offered him, and for the Tactician one of the eleven.
function Get-KmcPublicPick($Unit, [string]$Order) {
    $selection = if ($Order -ceq 'Paw') { 'CavalierCombatFeatSelection' } else { 'CavalierTacticianSelection' }
    $name = Get-KmcPublicChoice @(Read-KmcPublicRows $Unit 'builder')[0] $selection
    $offered = @(@(Read-KmcPublicRows $Unit 'offered') | Where-Object { [string]$_.name -ceq $name })
    Assert-KmcPublic ($offered.Count -eq 1 -and [string]$offered[0].feature -cmatch '^[0-9a-f]{32}$') ('the feat ' + $name + ' was not offered by ' + $selection)
    $feature = [string]$offered[0].feature
    Assert-KmcPublic ($Order -ceq 'Paw' -or ($KmcPublicTeamwork.Contains($name) -and $KmcPublicTeamwork[$name] -ceq $feature)) ('the feat ' + $name + ' is no native teamwork feat')
    return [pscustomobject]@{ name = $name; feature = $feature }
}
# Every choice of the class is on file exactly once, at its level, and gave its feature at rank one; nothing of the mod is on file beside them.
function Assert-KmcPublicChosen($Row, [string]$Order, $Pick, [string]$What, [string[]]$Honor = @(), [bool]$Gendarme = ($Order -ceq 'Paw')) {
    $mount = if ($Order -ceq 'Paw') { @('PawMount','RidingDog') } else { @('Mount','Horse') }
    $expected = @(@{ s = 'Order'; l = 1; f = $KmcPublicChosen[$Order] }, @{ s = $(if ($Gendarme) { 'Combat' } else { 'Tactician' }); l = 1; f = $Pick.feature }, @{ s = $mount[0]; l = 1; f = $KmcPublicChosen[$mount[1]] })
    if ($Honor.Count -eq 2) { $expected += @(@{ s = 'HonorAlignment'; l = 2; f = $KmcPublicHonor[$Honor[0]]; n = $Honor[0] }, @{ s = 'HonorSave'; l = 2; f = $KmcPublicHonorSave[$Honor[1]]; n = $Honor[1] }) }
    $rows = @(Read-KmcPublicRows $Row 'selections')
    foreach ($one in $expected) {
        $mine = @($rows | Where-Object { [string]$_.selection -ceq $KmcPublicChoices[$one.s] })
        Assert-KmcPublic ($mine.Count -eq 1 -and [long]$mine[0].level -eq $one.l -and -not [string]::IsNullOrEmpty($one.f) -and [string]$mine[0].feature -ceq $one.f -and (-not $one.ContainsKey('n') -or [string]$mine[0].name -ceq $one.n) -and (@($mine[0].held) -join ',') -ceq '1') ($What + ': the choice ' + $one.s + ' is not on file exactly once at level ' + $one.l + ' with its feature held, but as: ' + (@($mine | ForEach-Object { [string]$_.level + '/' + $_.name + '/' + $_.feature + '/held ' + (@($_.held) -join ',') }) -join '; '))
    }
    Assert-KmcPublic ($rows.Count -eq $expected.Count) ($What + ': ' + $rows.Count + ' choices of the mod are on file, not ' + $expected.Count)
    Assert-KmcPublicFeat $Row $Pick.name $What
}

# What a run could not show, although nothing was wrong: printed with its verdict, never counted as shown.
$script:KmcPublicNotes = New-Object 'System.Collections.Generic.List[string]'

# Only the primary level-up selector supplies visible class rows. Other layers
# may contain inactive entries and help diagnose a failed transition.
function Assert-KmcPublicWindow($Rows, [string]$Name, [string]$Actor) {
    $state = Read-KmcPublic $Rows $Name
    foreach ($field in 'controller','level','mode','actor','next') {
        Assert-KmcPublic ((Read-KmcPublic $state $field) -is [string]) "$Name lacks a named $field"
    }
    Assert-KmcPublic ($state.controller -ceq 'Kingmaker.UI.LevelUp.CharacterBuildController' -and
        $state.level -ceq 'Kingmaker.UnitLogic.Class.LevelUp.LevelUpController' -and $state.mode -ceq 'LevelUp' -and
        $state.actor -ceq $Actor) "$Name has a different actor or controller"
    Read-KmcPublicFlag $state 'ownLevel' $true
    foreach ($flag in 'shown','hidden','warmup','inSetup','unlocked','tab') {
        Assert-KmcPublic ((Read-KmcPublic $state $flag) -is [bool]) "$Name lacks a boolean $flag"
    }
    $phase = Read-KmcPublic $state 'phase'
    $selected = Read-KmcPublic $state 'selected'
    Assert-KmcPublic (($null -eq $phase -or $phase -is [string]) -and
        ($null -eq $selected -or ($selected -is [string] -and $selected -cmatch '^[0-9a-f]{32}$'))) "$Name has no class or phase observation"
    foreach ($source in 'level','levelSecond','creation','creationSecond') {
        $ids = Read-KmcPublic $state "candidates.$source"
        Assert-KmcPublic ($ids -is [array] -and !@($ids | Where-Object { $_ -isnot [string] -or $_ -cnotmatch '^[0-9a-f]{32}$' }).Count) "$Name has no valid $source inventory"
    }
    $visible = Read-KmcPublic $state 'visible'
    Assert-KmcPublic ($visible -is [array] -and !@($visible | Where-Object { $_ -isnot [string] -or $_ -cnotin $state.candidates.level }).Count) "$Name has a row outside the level-up selector"
    if ($Name -ceq 'opened') { return }
    Assert-KmcPublic ($state.shown -and !$state.hidden -and !$state.warmup -and !$state.inSetup -and $state.unlocked) "$Name is hidden, setting up or locked"
    $wanted = [int]($Name -cne 'redrawn')
    Assert-KmcPublic ($phase -ceq 'Class' -and @($visible | Where-Object { $_ -ceq $KmcPublicFighter }).Count -eq 1 -and
        @($visible | Where-Object { $_ -ceq $KmcPublicCavalier }).Count -eq $wanted) "$Name lacks the expected visible Fighter and Cavalier counts in Class"
}

function Assert-KmcPublicWindowFrames($Frames, [int]$Count, [long]$Previous, [string]$Step) {
    Assert-KmcPublic ($Frames -is [array] -and $Frames.Count -eq $Count) "$Step lacks $Count frame observations"
    foreach ($frame in $Frames) {
        Assert-KmcPublic ((Test-KmcManifestJsonInteger $frame) -and $frame -gt $Previous -and $frame -le [int]::MaxValue) "$Step did not advance the Unity frame"
        $Previous = $frame
    }
    return $Previous
}

# A saved campaign does not prove that the native window worked. Conversely a
# failed observation after saving cannot invalidate otherwise valid creation.
# PUB and BASE look at the saved human, PUB-COLD at the same one after the load.
function Get-KmcPublicColdRows($Public) { return Get-KmcPublicRows $Public 'sword.loaded.id' }
function Get-KmcPublicRows($Public, [string]$At = 'saved.sword.id') {
    try {
        $rows = Read-KmcPublic $Public 'classRows'
        if ($null -ne $rows.PSObject.Properties['problem']) { return 'not shown: ' + [string]$rows.problem }
        if ($null -ne $rows.PSObject.Properties['stillOpen']) { return 'not shown: the window remained open' }
        $actor = Read-KmcPublic $Public $At
        Assert-KmcPublic ($actor -is [string] -and ![string]::IsNullOrWhiteSpace($actor)) 'the saved Sword has no identity'
        $fighter = $KmcPublicFighter; $cavalier = $KmcPublicCavalier
        Assert-KmcPublic ($rows.fighter -is [string] -and $rows.fighter -ceq $fighter -and
            $rows.cavalier -is [string] -and $rows.cavalier -ceq $cavalier) 'the window identifies different classes'
        # The window worked by itself: nothing was wrong with it before, and nobody clicked a page of it open.
        Assert-KmcPublic ($null -eq $rows.PSObject.Properties['tabClick']) 'the Class page needed a click of the run'
        Read-KmcPublicFlag $rows 'before.inSetup' $false
        $previous = Assert-KmcPublicWindowFrames (,(Read-KmcPublic $rows 'before.frame')) 1 -1 'the idle window'
        Assert-KmcPublicWindow $rows 'opened' $actor
        $previous = Assert-KmcPublicWindowFrames (,$rows.opened.frame) 1 ($previous - 1) 'opening'
        $previous = Assert-KmcPublicWindowFrames $rows.readyFrames 6 $previous 'Class'
        Assert-KmcPublicWindow $rows 'last' $actor
        Read-KmcPublicNumber $rows 'last.frame' $previous
        # Stock control and subject are previews on this one character. Each
        # next input must see the actual result of the preceding one.
        foreach ($click in @(
            @('stock',   $fighter,  $fighter,  'afterStock'),
            @('take',    $cavalier, $cavalier, 'afterCavalier'),
            @('replace', $fighter,  $fighter,  'afterFighter'),
            @('late',    $cavalier, $fighter,  'afterLateClick'))) {
            $name = $click[0]
            Assert-KmcPublicWindow $rows $name $actor
            $state = $rows.$name
            $previous = Assert-KmcPublicWindowFrames (,$state.frame) 1 $previous $name
            if ($name -ceq 'stock') { Assert-KmcPublic ($state.selected -cne $fighter) 'Fighter was already selected before the stock control' }
            else { Assert-KmcPublic ($state.selected -ceq $choice) "$name observed a different prior choice" }
            $choice = $click[2]
            $summary = Read-KmcPublic $rows $click[3]
            Assert-KmcPublic ($state.target -is [string] -and $state.target -ceq $click[1] -and
                $state.after -is [string] -and $state.after -ceq $choice -and $summary -is [string] -and $summary -ceq $choice) "$name clicked or selected the wrong class"
        }
        Read-KmcPublicFlag $rows 'withdrawn' $true
        Read-KmcPublicFlag $rows 'late.offered' $false
        Read-KmcPublicFlag $rows 'late.clickable' $true
        Assert-KmcPublic ($rows.late.retained -is [string] -and $rows.late.retained -ceq $cavalier -and
            $rows.late.beforeClick -is [string] -and $rows.late.beforeClick -ceq $fighter) 'the withdrawn row or prior choice was lost before the late click'
        $previous = Assert-KmcPublicWindowFrames $rows.redrawFrames 6 $previous 'redraw'
        Assert-KmcPublicWindow $rows 'redrawn' $actor
        Read-KmcPublicNumber $rows 'redrawn.frame' $previous
        Assert-KmcPublic ($rows.redrawn.selected -ceq $fighter -and (Test-KmcPublicList $rows.rows $rows.stock.visible) -and
            (Test-KmcPublicList $rows.rowsAfter $rows.redrawn.visible)) 'the last choice or the reported row lists differ from the window'
        return 'proved'
    } catch { return 'not shown: ' + $_.Exception.Message }
}

function Assert-KmcPublicSkills($Public) {
    $all = @('SkillAthletics','SkillMobility','SkillPersuasion','SkillThievery','SkillLoreNature','SkillPerception',
        'SkillStealth','SkillUseMagicDevice','SkillLoreReligion','SkillKnowledgeWorld','SkillKnowledgeArcana')
    foreach ($path in 'sword.created','paw.created','paw.advanced','saved.sword','saved.paw') {
        $row = Read-KmcPublic $Public $path
        $order = if ($path -clike '*sword*') { 'Sword' } else { 'Paw' }
        $expected = @($KmcPublicSkills.Base + $KmcPublicSkills[$order] | Sort-Object)
        $skills = Read-KmcPublic $row 'skills'
        $grants = Read-KmcPublic $row 'skillGrants'
        Assert-KmcPublic ((Test-KmcPublicList $skills $expected) -and
            !@($skills | Where-Object { $_ -isnot [string] }).Count -and $grants -is [pscustomobject] -and
            @($grants.PSObject.Properties).Count -eq $all.Count) ($path + ' has the wrong class skill set or inventory')
        foreach ($name in $all) {
            $grant = $grants.PSObject.Properties[$name]
            Assert-KmcPublic ($null -ne $grant -and $grant.Name -ceq $name -and (Test-KmcManifestJsonInteger $grant.Value) -and
                $grant.Value -ge 0 -and (($grant.Value -gt 0) -eq ($expected -ccontains $name))) ($path + ' has an inconsistent class skill grant for ' + $name)
            if ($KmcPublicSkills[$order] -ccontains $name) {
                Assert-KmcPublic ($grant.Value -eq 1) ($path + ' must have a single order class skill grant')
            }
            if ($path -clike 'saved.*') {
                $committed = if ($order -ceq 'Paw') { $Public.paw.advanced } else { $Public.sword.created }
                Assert-KmcPublic ($grant.Value -eq $committed.skillGrants.$name) ($path + ' changed class skill grants before saving for ' + $name)
            }
        }
    }
}

function Assert-KmcPublicCreated($Request, $Holder) {
    $public = Read-KmcPublic $Holder 'public'
    Assert-KmcPublicOffer $public
    if ($Request.runId -cin 'cav08-public-create-04','cav08-public-create-05','cav08-public-create-06','cav08-public-create-07','cav08-public-create-08','cav08-public-create-09','cav08-public-create-10','cav08-public-base-03','cav08-public-base-04') { Assert-KmcPublicSkills $public }
    $base = [string]$Request.scenario -ceq 'cavalier-public-base'; $mods = @(Read-KmcPublicRows $public 'mods')
    if ($base) { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $public 'mods') @('KingmakerMountedCombat')) ('another mod was active: ' + ($mods -join ', ')) }
    else { foreach ($mod in @('CallOfTheWild','KingmakerGunslinger','KingmakerMountedCombat','ProperFlanking2')) { Assert-KmcPublic ($mods -ccontains $mod) ($mod + ' was not active') } }
    Assert-KmcPublicFavored $public ($mods -ccontains 'ZFavoredClass')
    Assert-KmcPublicLadder (Read-KmcPublic $public 'sword.ladder') $false
    Assert-KmcPublicLadder (Read-KmcPublic $public 'paw.ladder') $true
    Assert-KmcPublicPair (Read-KmcPublic $public 'sword.created') 'Sword' 1 'the human'
    Assert-KmcPublicPair (Read-KmcPublic $public 'paw.created') 'Paw' 1 'the halfling'
    Assert-KmcPublicPair (Read-KmcPublic $public 'paw.advanced') 'Paw' 2 'the halfling at level 2'
    $sword = @(Read-KmcPublicRows $public 'sword.builder'); $paw = @(Read-KmcPublicRows $public 'paw.builder')
    Assert-KmcPublic ($sword.Count -eq 1 -and $paw.Count -eq 2) 'not exactly one builder level of the human and two of the halfling'
    Assert-KmcPublicLevel $sword[0] 1 'CavalierClass' @('CavalierOrderSelection=CavalierOrderSwordProgression','CavalierMountSelection=CavalierMountHorse')
    Assert-KmcPublic (@(Read-KmcPublicRows $sword[0] 'CavalierOrderSelectionIllegalAttempts' | Where-Object { [string]$_.name -ceq 'CavalierOrderPawProgression' }).Count -eq 1) 'the Paw was not tried on the human'
    Assert-KmcPublicLevel $paw[0] 1 'CavalierClass' @('CavalierOrderSelection=CavalierOrderPawProgression','CavalierPawMountSelection=CavalierMountRidingDog')
    Read-KmcPublicFlag $paw[0] 'archetypeAdded' $true
    Assert-KmcPublicLevel $paw[1] 2 'CavalierClass' @()
    Assert-KmcPublic ((Read-KmcPublic $public 'paw.created.id') -ceq (Read-KmcPublic $public 'paw.advanced.id') -and (Read-KmcPublic $public 'paw.created.pet.id') -ceq (Read-KmcPublic $public 'paw.advanced.pet.id')) 'the second level changed the halfling or his Riding Dog for another'
    $feat = Get-KmcPublicPick (Read-KmcPublic $public 'paw') 'Paw'; $teamwork = Get-KmcPublicPick (Read-KmcPublic $public 'sword') 'Sword'
    foreach ($row in @('sword.created','saved.sword')) { Assert-KmcPublicChosen (Read-KmcPublic $public $row) 'Sword' $teamwork ('the human, ' + $row) }
    foreach ($row in @('paw.created','paw.advanced','saved.paw')) { Assert-KmcPublicChosen (Read-KmcPublic $public $row) 'Paw' $feat ('the halfling, ' + $row) }
    Assert-KmcPublic (@(Read-KmcPublicRows $public 'paw.advanced.mounts').Count -eq 2 -and (Test-KmcPublicSame (Read-KmcPublic $public 'paw.created.mounts') (Read-KmcPublic $public 'paw.advanced.mounts'))) 'the mounts in the world are not the same two before and after the second level'
    # The Paw, the Sword instead, the Paw again: each state whole, the third exactly the first.
    $states = @(Read-KmcPublicRows $public 'paw.switch')
    Assert-KmcPublic ($states.Count -eq 3 -and (Test-KmcPublicSame $states[0] $states[2]) -and -not (Test-KmcPublicSame $states[0].ofMod $states[1].ofMod)) 'the order changed and changed back does not end where it began'
    for ($index = 0; $index -lt 3; $index++) {
        $order = if ($index -eq 1) { 'Sword' } else { 'Paw' }; $other = if ($index -eq 1) { 'Paw' } else { 'Sword' }; $state = $states[$index]; $features = @(Read-KmcPublicRows $state 'ofMod')
        Read-KmcPublicFlag $state 'complete' $true
        Assert-KmcPublic ((Test-KmcPublicList (Read-KmcPublic $state 'orders') @($order)) -and (Test-KmcPublicList (Read-KmcPublic $state 'bonds') @($(if ($index -eq 1) { 'Horse' } else { 'RidingDog' }))) -and
            $features -ccontains ('CavalierOrder' + $order + 'Progression:1') -and @($features | Where-Object { $_ -cmatch ('^Cavalier(Order)?' + $other) -or $_ -cmatch $(if ($index -eq 1) { 'RidingDog' } else { 'MountHorse' }) }).Count -eq 0) ('state ' + ($index + 1) + ' of the changed order keeps something of the other one')
        Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $state 'ofMod') @(Get-KmcPublicFeatures $order $true 1)) ('state ' + ($index + 1) + ' of the changed order has something missing or twice')
        Assert-KmcPublicChosen $state $order $feat ('state ' + ($index + 1) + ' of the changed order') @() $true
    }
    # The order's skills go and come with it, whatever else gives the same skill.
    foreach ($row in @(@('SkillKnowledgeWorld',1),@('SkillLoreReligion',1),@('SkillLoreNature',-1))) { Assert-KmcPublic ([long](Read-KmcPublic $states[1] ('skillGrants.' + $row[0])) -eq [long](Read-KmcPublic $states[0] ('skillGrants.' + $row[0])) + $row[1]) ('the class skill ' + $row[0] + ' does not follow the order') }
    foreach ($pair in @(@('sword','created'),@('paw','advanced'))) {
        $grown = Read-KmcPublic $public ($pair[0] + '.' + $pair[1]); $saved = Read-KmcPublic $public ('saved.' + $pair[0])
        foreach ($name in @('id','classIds','orders','bonds','ofMod','selections','pools','abilities')) { Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $grown $name) (Read-KmcPublic $saved $name)) ('the saved ' + $pair[0] + ' is not the one that was built: ' + $name) }
        Assert-KmcPublic ((Read-KmcPublic $grown 'pet.id') -ceq (Read-KmcPublic $saved 'pet.id')) 'the saved pet is another one'
        if ($pair[0] -ceq 'paw') { Assert-KmcPublicPair $saved 'Paw' 2 'the saved halfling' } else { Assert-KmcPublicPair $saved 'Sword' 1 'the saved human' }
    }
    Assert-KmcPublic (@((Read-KmcPublic $public 'saved.sword.id'),(Read-KmcPublic $public 'saved.paw.id'),(Read-KmcPublic $public 'saved.sword.pet.id'),(Read-KmcPublic $public 'saved.paw.pet.id'),(Read-KmcPublic $Holder 'world.mainActor') | Sort-Object -Unique).Count -eq 5) 'the five characters are not distinct'
    Assert-KmcPublicWorld (Read-KmcPublic $public 'saved.world') (Get-KmcPublicWorldOf (Get-KmcPublicFive $public 'saved') $teamwork $feat) 'the world right before the save' @([string](Read-KmcPublic $Holder 'world.mainActor'))
    Assert-KmcPublic (Test-KmcCavalierControlUnchanged (Read-KmcPublic $Holder 'control.before') (Read-KmcPublic $Holder 'control.after')) 'the main character changed'
    Assert-KmcPublic ((Read-KmcPublic $Holder 'manual.fileName') -ceq 'Manual_1_KMC_CAV.zks' -and (Read-KmcPublic $Holder 'manual.gameId') -ceq (Read-KmcPublic $Holder 'world.gameId') -and (Read-KmcPublic $Holder 'manual.sha256') -cmatch '^[0-9a-f]{64}$') 'the Manual is not the declared one'
    Read-KmcPublicNumber $Holder 'world.autosaveWrites' 1
    Read-KmcPublicNumber $Holder 'stage' 60
}

# A loaded character against the producer's own record of it right before the save. The bar may gain slots when a character is first shown.
function Assert-KmcPublicReload($Loaded, $Saved, [string]$What) {
    foreach ($name in @('id','level','experience','race','classIds','orders','bonds','ofMod','selections','pools','abilities','toggles','benefits','ownedPets','rank','mounts')) {
        Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $Loaded $name) (Read-KmcPublic $Saved $name)) ($What + ' came back with another ' + $name)
    }
    # A feature of the game or of another mod may join when a save is loaded; none may be lost.
    foreach ($kind in @('featureIds','skills')) {
        $now = New-Object 'System.Collections.Generic.List[string]'; foreach ($name in @(Read-KmcPublicRows $Loaded $kind)) { $now.Add([string]$name) }
        $lost = @(@(Read-KmcPublicRows $Saved $kind) | Where-Object { -not $now.Remove([string]$_) }); Assert-KmcPublic ($lost.Count -eq 0) ($What + ' lost ' + $kind + ': ' + ($lost -join ', '))
    }
    if (@(Read-KmcPublicRows $Saved 'bar').Count -eq 0) { $script:KmcPublicNotes.Add($What + ': no ability of the class stood on the saved action bar, so nothing is shown about its slots') }
    foreach ($name in @('id','blueprint','master','characterLevel','classLevel','canLevelUp')) { Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $Loaded ('pet.' + $name)) (Read-KmcPublic $Saved ('pet.' + $name))) ($What + ' came back with another pet ' + $name) }
    foreach ($slot in @(Read-KmcPublicRows $Saved 'bar')) { Assert-KmcPublic (@(Read-KmcPublicRows $Loaded 'bar') -ccontains $slot) ($What + ' lost the action bar slot ' + $slot) }
}

function Assert-KmcPublicLoaded($Request, $Holder, $Producer) {
    $public = Read-KmcPublic $Holder 'public'; $source = $Request.cavalierCold
    Assert-KmcPublicOffer $public
    Assert-KmcPublic ((Read-KmcPublic $Holder 'world.gameId') -ceq [string]$source.manual.gameId -and (Read-KmcPublic $Holder 'world.area') -ceq [string]$source.manual.area -and (Read-KmcPublic $Holder 'world.mainActor') -ceq [string]$source.mainId) 'another campaign, area or main character was loaded'
    $files = Read-KmcPublic $public 'files'; $leaf = Get-KmcPublicInputLeaf ([string]$Request.scenario); $removal = [string]$Request.scenario -ceq 'cavalier-removal'
    $expected = [ordered]@{ $leaf = [string]$source.manual.sha256 }
    if ($removal) { $expected['Manual_2_KMC_CLEANUP.zks'] = [string](Read-KmcPublic $public 'removal.cleanup.sha256') }
    Assert-KmcPublic (@($files.PSObject.Properties).Count -eq $expected.Count -and @($expected.Keys | Where-Object { $null -eq $files.PSObject.Properties[$_] -or [string]$files.$_ -cne $expected[$_] }).Count -eq 0) 'the run root holds other saves than declared'
    if ([string]$Request.scenario -ceq 'cavalier-public-pre') {
        $older = Read-KmcPublic $public 'older'; $found = Read-KmcPublic $older 'references'
        Assert-KmcPublic ([long](Read-KmcPublic $older 'units') -ge 1) 'the older campaign has nobody in it'
        Assert-KmcPublic ($found -is [array] -and @($found).Count -eq 0) ('the older campaign names the mod: ' + (@($found) -join '; '))
        Assert-KmcPublicWorld (Read-KmcPublic $public 'world') @{} 'the older world' @([string]$source.mainId)
        $was = Read-KmcPublic $Producer 'cavalierIsolatedCreate.control.before'
        foreach ($name in @('id','blueprint','characterLevel','classes')) { Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $older ('main.' + $name)) (Read-KmcPublic $was $name)) ('the older main character came back with another ' + $name) }
        $now = New-Object 'System.Collections.Generic.List[string]'; foreach ($name in @(Read-KmcPublicRows $older 'main.features')) { $now.Add([string]$name) }
        $lost = @(@(Read-KmcPublicRows $was 'features') | Where-Object { -not $now.Remove([string]$_) }); Assert-KmcPublic ($lost.Count -eq 0) ('the older main character lost ' + ($lost -join ', '))
        # Its party: everyone the older run saw, without the Cavalier it hired after that save, and his Horse.
        $hired = @([string](Read-KmcPublic $Producer 'cavalierIsolatedCreate.owner.id'),[string](Read-KmcPublic $Producer 'cavalierIsolatedCreate.pet.id'))
        $party = @(@(Read-KmcPublicRows $Producer 'cavalierIsolatedCreate.controlOwners') | ForEach-Object { [string]$_.unit } | Where-Object { $_ -cnotin $hired } | Sort-Object); $seen = @(@(Read-KmcPublicRows $older 'party') | Sort-Object)
        Assert-KmcPublic ($party.Count -gt 0 -and ($party -join '|') -ceq ($seen -join '|') -and @(@(Read-KmcPublicRows $older 'unitIds') | Where-Object { $_ -cin $hired }).Count -eq 0) 'the older campaign came back with another party'
        Read-KmcPublicNumber $older 'main.cavalierLevel' 0
        Read-KmcPublicFlag $older 'main.hasPet' $false
        return
    }
    foreach ($pair in @(@('sword','Sword',1,'the human'),@('paw','Paw',2,'the halfling'))) {
        $loaded = Read-KmcPublic $public ($pair[0] + '.loaded')
        Assert-KmcPublicPair $loaded $pair[1] $pair[2] $pair[3]
        Assert-KmcPublicReload $loaded (Read-KmcPublic $Producer ('cavalierIsolatedCreate.public.saved.' + $pair[0])) $pair[3]
    }
    $teamwork = Get-KmcPublicPick (Read-KmcPublic $Producer 'cavalierIsolatedCreate.public.sword') 'Sword'; $feat = Get-KmcPublicPick (Read-KmcPublic $Producer 'cavalierIsolatedCreate.public.paw') 'Paw'
    Assert-KmcPublicChosen (Read-KmcPublic $public 'sword.loaded') 'Sword' $teamwork 'the loaded human'
    Assert-KmcPublicChosen (Read-KmcPublic $public 'paw.loaded') 'Paw' $feat 'the loaded halfling'
    $five = [pscustomobject]@{ mainId = [string]$source.mainId; ownerId = [string]$source.ownerId; petId = [string]$source.petId; pawOwnerId = [string]$source.pawOwnerId; pawPetId = [string]$source.pawPetId }
    Assert-KmcPublicWorld (Read-KmcPublic $public 'world') (Get-KmcPublicWorldOf $five $teamwork $feat) 'the loaded world' @($five.mainId) @() $false '' $true
    Assert-KmcPublic ((Read-KmcPublic $public 'sword.loaded.id') -ceq [string]$source.ownerId -and (Read-KmcPublic $public 'sword.loaded.pet.id') -ceq [string]$source.petId -and (Read-KmcPublic $public 'paw.loaded.id') -ceq [string]$source.pawOwnerId -and (Read-KmcPublic $public 'paw.loaded.pet.id') -ceq [string]$source.pawPetId) 'the request names other characters'
    if ($removal) { Assert-KmcPublicRemoval $Request $public $five $teamwork $feat }
    else {
        $levels = @(Read-KmcPublicRows $public 'sword.builder'); Assert-KmcPublic ($levels.Count -eq 1) 'not exactly one level was taken'
        $honor = @((Get-KmcPublicChoice $levels[0] 'CavalierHonorAlignmentSelection'),(Get-KmcPublicChoice $levels[0] 'CavalierHonorSaveSelection'))
        Assert-KmcPublic ($KmcPublicHonor.Contains($honor[0]) -and $KmcPublicHonorSave.Contains($honor[1])) 'By My Honor was filled with something else'
        Assert-KmcPublicPair (Read-KmcPublic $public 'sword.advanced') 'Sword' 2 'the human at level 2' $honor
        Assert-KmcPublicChosen (Read-KmcPublic $public 'sword.advanced') 'Sword' $teamwork 'the human at level 2' $honor
        Assert-KmcPublicWorld (Read-KmcPublic $public 'worldAdvanced') (Get-KmcPublicWorldOf $five $teamwork $feat $honor) 'the world after the level' @($five.mainId)
        Assert-KmcPublic ((Read-KmcPublic $public 'sword.advanced.id') -ceq [string]$source.ownerId -and (Read-KmcPublic $public 'sword.advanced.pet.id') -ceq [string]$source.petId) 'the level changed the human or the Horse for another'
        Assert-KmcPublicLevel $levels[0] 2 'CavalierClass' @()
    }
}

# Barding (review R2): both merchants' tables stood with the mod's suits while the clean save was made, a suit in the bags stopped the preparation by its name and wrote nothing, and
# afterwards every suit and every memory is back on the tables. That the save itself names none of them is the preparation's own scan (cleanup.hits) and the run without the mod.
function Assert-KmcPublicBarding($Removal) {
    $b = Read-KmcPublic $Removal 'barding'; Assert-KmcPublic ($b -isnot [string]) 'the suits were not offered in this campaign'
    $leather = '14a227093a21b7f73c8b5fe05329c937'; $oleg = 'f720440559fc00949900bfa1575196ac'; $smith = '7de959347266092448d8a72089ef9778'
    $stand = @(Read-KmcPublicRows $b 'tables.stand'); $known = @(Read-KmcPublicRows $b 'tables.remembered')
    Assert-KmcPublic (@($stand | Where-Object { $_.StartsWith($oleg) }).Count -eq 2 -and @($stand | Where-Object { $_.StartsWith($smith) }).Count -eq 9 -and $stand.Count -eq 11 -and $stand -ccontains "$oleg has ${leather}x2") ('the two tables do not have their first suits: ' + ($stand -join ', '))
    Assert-KmcPublic ((@($known | ForEach-Object { $_ -creplace ' knows ', ' has ' } | Sort-Object) -join ',') -ceq (@($stand | Sort-Object) -join ',')) 'the campaign remembers other suits than the tables have'
    $had = [long](Read-KmcPublic $b 'moneyBefore'); $paid = [long](Read-KmcPublic $b 'moneyBought'); $got = [long](Read-KmcPublic $b 'moneySold')
    Assert-KmcPublic ($had - $paid -eq 40 -and $got - $paid -eq 10 -and (Test-KmcPublicList (Read-KmcPublic $b 'bags') @("${leather}x1")) -and [long](Read-KmcPublic $b 'bagsAfter') -eq 0) 'the suit was not bought for 40 gold and sold back for 10'
    $refusal = Read-KmcPublic $b 'refusal'; Read-KmcPublicFlag $refusal 'accepted' $false; $names = @(Read-KmcPublicRows $refusal 'references')
    Assert-KmcPublic ((Read-KmcPublic $refusal 'state') -ceq 'Refused' -and $names.Count -eq 1 -and $names[0].Contains('Leather Barding')) ('the suit in the bags is not the one reason: ' + ($names -join ' | '))
    Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $refusal 'filesBefore') (Read-KmcPublic $refusal 'filesAfter')) 'the refused preparation wrote a save'
    foreach ($part in 'stand','remembered') { foreach ($later in 'tablesSold','tablesAfter') { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $b "$later.$part") @(Read-KmcPublicRows $b "tables.$part")) ("${later}: what is $part is not as it was") } }
}
function Assert-KmcPublicRemoval($Request, $Public, $Five, $Teamwork, $Feat) {
    $source = $Request.cavalierCold; $removal = Read-KmcPublic $Public 'removal'; $main = [string]$source.mainId
    # The halfling's own cast of the Will ward, successful, for exactly one use of it; it stood on him and on the main character, once on each.
    $cast = Read-KmcPublic $removal 'cast'; $halfling = [string]$source.pawOwnerId
    Assert-KmcPublic ((Read-KmcPublic $cast 'result') -ceq 'Success' -and (Read-KmcPublic $cast 'ability') -ceq 'CavalierPawWardWillAbility' -and (Read-KmcPublic $cast 'abilityId') -ceq $KmcPublicIds['Order.Paw.Ward.Will.Ability']) 'the Will ward was not cast successfully'
    Read-KmcPublicFlag $cast 'acted' $true
    Assert-KmcPublic ((Read-KmcPublic $cast 'caster') -ceq $halfling -and (Read-KmcPublic $cast 'executor') -ceq $halfling) 'somebody else cast the ward'
    $had = @(Read-KmcPublicRows $cast 'poolsBefore'); $spent = @($had | ForEach-Object { if ($_ -ceq 'CavalierPawWardWillResource:1/1') { 'CavalierPawWardWillResource:0/1' } else { $_ } })
    Assert-KmcPublic ($had -ccontains 'CavalierPawWardWillResource:1/1' -and (Test-KmcPublicList (Read-KmcPublic $Public 'paw.loaded.pools') $had) -and (Test-KmcPublicList (Read-KmcPublic $cast 'poolsAfter') $spent)) 'the ward did not take exactly its own one use'
    $wards = @(Read-KmcPublicRows $removal 'wards')
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $removal 'wardedNoAlly') @()) 'the ward stands on somebody who is no ally of its caster'
    Assert-KmcPublic (@($wards | Where-Object { $_ -cnotmatch ':CavalierPawWardWillBuff$' }).Count -eq 0 -and @($wards | Sort-Object -Unique).Count -eq $wards.Count -and
        @($main,$halfling | Where-Object { $wards -cnotcontains ($_ + ':CavalierPawWardWillBuff') }).Count -eq 0) ('the ward did not stand once on the main character and its caster: ' + ($wards -join ', '))
    # A player's bar may take no ability by itself (a setting, or no free slot): then nothing is shown about the kept slot.
    $bar = @(Read-KmcPublicRows $removal 'barWithWard')
    if ($bar.Count -eq 0) { $filling = Read-KmcPublic $removal 'barFilling'; Assert-KmcPublic ($filling -is [bool]) 'the record does not say why the bar stayed empty'; $script:KmcPublicNotes.Add('the kept action bar slot: the bar took no toggle (automatic filling ' + $(if ($filling) { 'on' } else { 'off' }) + ')') }
    else { Assert-KmcPublic ($bar.Count -eq 1 -and $bar[0] -cmatch '^[1-9][0-9]*:CavalierPawWardReactionToggle$') 'his action bar did not show the one toggle' }
    # While it stands, every unit it protects carries the one ward and the one toggle it lends, and nobody else carries anything new.
    $whole = Get-KmcPublicWorldOf $Five $Teamwork $Feat @() '0/1'; $wardWorld = Read-KmcPublic $removal 'worldWithWard'; $lentTo = @(Get-KmcPublicWarded $wardWorld)
    Assert-KmcPublic ((@($lentTo | Sort-Object) -join '|') -ceq (@($wards | ForEach-Object { $_.Substring(0, $_.LastIndexOf(':')) } | Sort-Object) -join '|')) 'the wards are not on the units the run named'
    foreach ($id in $lentTo) { $whole[$id] = @($whole[$id] | Where-Object { $_ }) + @(('buff:' + $KmcPublicIds['Order.Paw.Ward.Will.Buff'])) }
    Assert-KmcPublicWorld $wardWorld $whole 'the world under the ward' @($Five.mainId) $lentTo
    # Refused, with everything that is left by name, and nothing done. The ward is over by then: nobody carries it or its toggle any more.
    $whole = Get-KmcPublicWorldOf $Five $Teamwork $Feat @() '0/1'; $refused = Read-KmcPublic $removal 'refusal.world'
    $stale = Assert-KmcPublicWorld $refused $whole 'the world at the refusal' @($Five.mainId) @() $true $Five.ownerId
    $refusal = Read-KmcPublic $removal 'refusal'; $names = @(Read-KmcPublicRows $refusal 'references')
    Read-KmcPublicFlag $refusal 'accepted' $false
    Assert-KmcPublic ((Read-KmcPublic $refusal 'state') -ceq 'Refused' -and -not [string]::IsNullOrWhiteSpace([string](Read-KmcPublic $refusal 'status'))) 'the preparation does not say that it refused'
    foreach ($id in @($source.ownerId,$source.pawOwnerId)) { Assert-KmcPublic (@($names | Where-Object { $_.Contains('[' + $id + '] has Cavalier class levels') }).Count -eq 1) ('the refusal does not name the Cavalier ' + $id) }
    foreach ($row in @(@($source.petId,'Horse'),@($source.pawPetId,'Riding Dog'))) { Assert-KmcPublic (@($names | Where-Object { $_.EndsWith('[' + $row[0] + '] is the KMC ' + $row[1], [StringComparison]::Ordinal) }).Count -eq 1) ('the refusal does not name the companion ' + $row[0] + ' as the ' + $row[1]) }
    # Everything of every unit in the world, by its own identity and as often as it is there; no line is left over.
    Assert-KmcPublicNamed $names $Five $refused $stale (Read-KmcPublic $removal 'toggleTitle')
    # Nothing else stood in the way: the one reason is the content, and the world itself was ready.
    $reasons = @(Read-KmcPublicRows $refusal 'reasons')
    Assert-KmcPublic ($reasons.Count -eq 1 -and $reasons[0].StartsWith('This campaign still uses KMC content', [StringComparison]::Ordinal) -and @(Read-KmcPublicRows $refusal 'worldReasons').Count -eq 0) ('the preparation was refused for another reason: ' + ($reasons -join ' '))
    # The slot is named exactly when the bar still holds it.
    $kept = @(Read-KmcPublicRows $removal 'barAfterWard'); $slots = @($stale | Where-Object { $_ -and $_.StartsWith($main + '|', [StringComparison]::Ordinal) })
    Assert-KmcPublic ($slots.Count -eq $kept.Count -and $kept.Count -le 1 -and ($kept.Count -eq 0 -or ($kept[0] -ceq $bar[0] -and $slots[0] -ceq ($main + '|' + $kept[0].Split(':')[0])))) 'the refusal and the action bar differ about the kept slot'
    Read-KmcPublicFlag $refusal 'mounted' $true
    $manual = [pscustomobject]@{ 'Manual_1_KMC_CAV.zks' = [string]$source.manual.sha256 }
    Assert-KmcPublic ((Test-KmcPublicSame (Read-KmcPublic $refusal 'filesBefore') $manual) -and (Test-KmcPublicSame (Read-KmcPublic $refusal 'filesAfter') $manual)) 'a refused preparation wrote or changed a save'
    # The pair was mounted and dismounted by two native requests, and nothing else asked for anything.
    foreach ($row in @(@('requests',2),@('accepted',2),@('shells',2),@('bindings',2),@('rejected',0),@('refused',0))) { Read-KmcPublicNumber $removal ('controls.' + $row[0]) $row[1] }
    # An open level: the manager wrote its setting, asked, was refused, stayed on, and its setting is on again.
    foreach ($row in @(@('pending',$true),@('offered',$true),@('pendingAfterCancel',$false),@('switchOff.activeBefore',$true),@('switchOff.settingBefore',$true),@('switchOff.active',$true),@('switchOff.setting',$true))) { Read-KmcPublicFlag $removal ('openLevel.' + $row[0]) $row[1] }
    Read-KmcPublicNumber $removal 'openLevel.levelAfterCancel' 1
    # Retrained: two levels of Fighter each, and nothing of the mod on either.
    foreach ($race in @('Human','Halfling')) {
        $levels = @(Read-KmcPublicRows $removal ('retrained' + $race)); Assert-KmcPublic ($levels.Count -eq 2) ('the ' + $race + ' was not rebuilt to level 2')
        Assert-KmcPublic ([string]$levels[0].class -ceq 'FighterClass' -and [string]$levels[1].class -ceq 'FighterClass' -and [long]$levels[0].nextLevel -eq 1 -and [long]$levels[1].nextLevel -eq 2) ('the ' + $race + ' was not rebuilt as a Fighter')
    }
    Assert-KmcPublicWorld (Read-KmcPublic $removal 'worldRetrained') @{} 'the world after the retraining' @($Five.mainId,$Five.ownerId,$Five.pawOwnerId)
    foreach ($row in @(@('sword',$source.ownerId),@('paw',$source.pawOwnerId))) {
        $unit = Read-KmcPublic $removal $row[0]
        Assert-KmcPublic ((Read-KmcPublic $unit 'id') -ceq [string]$row[1] -and (Test-KmcPublicList (Read-KmcPublic $unit 'classIds') @($KmcPublicFighter + ':2'))) ('the ' + $row[0] + ' is not the same character, now a Fighter 2')
        foreach ($name in @('orders','bonds','ofMod','selections','pools','abilities','toggles','benefits','bar')) { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $unit $name) @()) ('the retrained ' + $row[0] + ' keeps ' + $name) }
    }
    # Accepted: one save of the preparation's own name, checked by it, and the bars' own memory back.
    Assert-KmcPublicBarding $removal
    Read-KmcPublicFlag $removal 'acceptance.accepted' $true
    Assert-KmcPublic (@(Read-KmcPublicRows $removal 'acceptance.references').Count -eq 0) 'the accepted preparation still names something'
    $cleanup = Read-KmcPublic $removal 'cleanup'
    Assert-KmcPublic ((Read-KmcPublic $cleanup 'state') -ceq 'Ready' -and @(Read-KmcPublicRows $cleanup 'hits').Count -eq 0 -and [long](Read-KmcPublic $cleanup 'members') -ge 1) 'the cleanup save was not found clean'
    Assert-KmcPublic ((Read-KmcPublic $cleanup 'fileName') -ceq 'Manual_2_KMC_CLEANUP.zks' -and (Read-KmcPublic $cleanup 'internalName') -ceq 'KMC_CLEANUP' -and (Read-KmcPublic $cleanup 'gameId') -ceq [string]$source.manual.gameId -and (Read-KmcPublic $cleanup 'area') -ceq [string]$source.manual.area -and
        (Read-KmcPublic $cleanup 'sha256') -cmatch '^[0-9a-f]{64}$' -and (Read-KmcPublic $cleanup 'sha256') -ceq (Read-KmcPublic $cleanup 'checkedSha256') -and (Read-KmcPublic $cleanup 'sha256') -cne [string]$source.manual.sha256) 'the cleanup save is not the declared one'
    Assert-KmcPublicMemory (Read-KmcPublic $removal 'memoryBefore') (Read-KmcPublic $removal 'memoryAfter')
    # Retraining costs a player things the game does not give back; they are on record for him (the play sheet names them), not judged.
    foreach ($name in @('belongingsBefore','belongingsAfter','memoryAtFirst')) { [void](Read-KmcPublic $removal $name) }
    # Without an open level the same switch turns the mod off, and the class is gone with it.
    foreach ($row in @(@('activeBefore',$true),@('settingBefore',$true),@('active',$false),@('setting',$false),@('offered',$false),@('activeAgain',$true))) { Read-KmcPublicFlag $removal ('switchOff.' + $row[0]) $row[1] }
    Assert-KmcPublicRegistered (Read-KmcPublic $removal 'registered')
}

# The identities of the mod that a Cavalier of the two holds, as the charter gives them: the human Sword of level 1 and the halfling Gendarme of the
# Paw of level 2.
$KmcPublicHeld = @{
    Sword = @{ fact = @('Progression','Proficiencies','OrderSelection','Bond.Feature','Challenge.Feature','Tactician.Feature','Tactician.Selection','Order.Sword','Order.Sword.Challenge','Bond.Selection','Bond.Progression','Bond.Horse')
        ability = @('Challenge.Ability','Tactician.Ability'); pool = @('Challenge.Resource','Tactician.Resource') }
    Paw = @{ fact = @('Progression','Proficiencies','OrderSelection','Bond.Feature','Challenge.Feature','Gendarme.CombatSelection','Order.Paw','Order.Paw.Challenge','Order.Paw.Ability2','Bond.PawSelection','Bond.Progression','Bond.RidingDog')
        ability = @('Challenge.Ability','Order.Paw.Ward.Ability'); pool = @('Challenge.Resource','Order.Paw.Ward.Fortitude.Resource','Order.Paw.Ward.Reflex.Resource','Order.Paw.Ward.Will.Resource') }
}
function Get-KmcPublicFive($Public, [string]$Path) {
    return [pscustomobject]@{ mainId = ''; ownerId = [string](Read-KmcPublic $Public ($Path + '.sword.id')); petId = [string](Read-KmcPublic $Public ($Path + '.sword.pet.id')); pawOwnerId = [string](Read-KmcPublic $Public ($Path + '.paw.id')); pawPetId = [string](Read-KmcPublic $Public ($Path + '.paw.pet.id')) }
}
# Everything of the mod that may be in the world of these runs, unit by unit and identity by identity: the two Cavaliers and their two companions.
# With $Honor the human has level 2; $Will is what the halfling has left of the Will ward.
function Get-KmcPublicWorldOf($Five, $Teamwork, $Feat, [string[]]$Honor = @(), [string]$Will = '1/1') {
    $ids = $KmcPublicIds; $held = @{}
    foreach ($row in @(@('Sword',$Five.ownerId,$(if ($Honor.Count) { 2 } else { 1 })),@('Paw',$Five.pawOwnerId,2))) {
        $order = $row[0]; $paw = $order -ceq 'Paw'; $has = @('class:' + $ids['Class'] + ':' + $row[2] + $(if ($paw) { '/' + $ids['Archetype.Gendarme'] } else { '' }))
        $has += @($KmcPublicHeld[$order].fact | ForEach-Object { 'fact:' + $ids[$_] + ':1' }) + @($KmcPublicHeld[$order].ability | ForEach-Object { 'ability:' + $ids[$_] })
        $has += @($KmcPublicHeld[$order].pool | ForEach-Object { 'pool:' + $ids[$_] + ':' + $(if ($_ -ceq 'Order.Paw.Ward.Will.Resource') { $Will } else { '1/1' }) })
        $has += @(('choice:' + $ids['OrderSelection'] + ':1:' + $ids["Order.$order"]), $(if ($paw) { 'choice:' + $ids['Gendarme.CombatSelection'] + ':1:' + $Feat.feature } else { 'choice:' + $ids['Tactician.Selection'] + ':1:' + $Teamwork.feature }),
            $(if ($paw) { 'choice:' + $ids['Bond.PawSelection'] + ':1:' + $ids['Bond.RidingDog'] } else { 'choice:' + $ids['Bond.Selection'] + ':1:' + $ids['Bond.Horse'] }))
        if (-not $paw -and $Honor.Count) {
            $alignment = $KmcPublicHonor[$Honor[0]]; $save = $KmcPublicHonorSave[$Honor[1]]
            $has += @('Order.Sword.Ability2','Order.Sword.HonorAlignmentSelection','Order.Sword.HonorSaveSelection' | ForEach-Object { 'fact:' + $ids[$_] + ':1' }) + @(('fact:' + $alignment + ':1'),('fact:' + $save + ':1'),('choice:' + $ids['Order.Sword.HonorAlignmentSelection'] + ':2:' + $alignment),('choice:' + $ids['Order.Sword.HonorSaveSelection'] + ':2:' + $save))
        }
        $held[$row[1]] = $has
    }
    $held[$Five.petId] = @('unit:' + $KmcPublicMounts.Horse); $held[$Five.pawPetId] = @('unit:' + $KmcPublicMounts.RidingDog)
    return $held
}
# The units of a recorded world that carry the Will ward.
function Get-KmcPublicWarded($World) { return @(@(Read-KmcPublicRows $World 'held') | Where-Object { @($_.has) -ccontains ('buff:' + $KmcPublicIds['Order.Paw.Ward.Will.Buff']) } | ForEach-Object { [string]$_.id }) }

# What gave a native feature to a Cavalier or a companion: something he holds himself, or that the companion's own rider holds. The companion is
# the one his rider's bond names.
function Get-KmcPublicSources($Held, [string]$Id) {
    $bond = if (@($Held[$Id]) -ccontains ('unit:' + $KmcPublicMounts.Horse)) { 'Bond.Horse' } elseif (@($Held[$Id]) -ccontains ('unit:' + $KmcPublicMounts.RidingDog)) { 'Bond.RidingDog' } else { '' }
    $from = if ($bond) { @($Held.Keys | Where-Object { @($Held[$_]) -ccontains ('fact:' + $KmcPublicIds[$bond] + ':1') }) } else { @($Id) }
    return @($from | ForEach-Object { $Held[$_] } | Where-Object { $_ -cmatch '^(class|fact):' } | ForEach-Object { $_.Split(':')[1] })
}

# A recorded world against what may be in it, over all its units. Nothing may be missing, doubled or more, on anybody. Apart from that only these
# are possible, each on those who may have it: the mounted controls of a rider (NativeMountedControlPolicy.ShouldLease; the two to mount with on
# one who is not mounted, the three of a mounted one on $Mounted), never on a companion, and all of them unless $Loading: right after a load the
# mod may not have given them yet; the source of a native feature; the Riding Dog's size;
# the lent toggle, off, on a warded character; and slots of an action bar. A slot shows what its character has; one that shows the lent toggle
# after the ward is stale, and is returned ("unit|slot") where $Stale allows it.
function Assert-KmcPublicWorld($World, $Held, [string]$What, [string[]]$Present = @(), [string[]]$Lent = @(), [bool]$Stale = $false, [string]$Mounted = '', [bool]$Loading = $false) {
    $units = @(Read-KmcPublicRows $World 'units'); $rows = @(Read-KmcPublicRows $World 'held'); $kept = @(); $toggle = $KmcPublicIds['Order.Paw.Ward.Toggle']
    Assert-KmcPublic ($units.Count -gt 0 -and @($units | Sort-Object -Unique).Count -eq $units.Count -and @($rows | ForEach-Object { [string]$_.id } | Sort-Object -Unique).Count -eq $rows.Count) ($What + ': its units were not each read once')
    foreach ($row in $rows) { Assert-KmcPublic ($units -ccontains [string]$row.id -and @($row.has).Count -gt 0) ($What + ': ' + $row.id + ' is recorded with things of the mod, but is not among the units') }
    foreach ($id in @($Present) + @($Held.Keys) | Where-Object { $_ }) { Assert-KmcPublic ($units -ccontains $id) ($What + ': ' + $id + ' is not in it') }
    foreach ($id in $Held.Keys) { Assert-KmcPublic (@($rows | Where-Object { [string]$_.id -ceq $id }).Count -eq 1) ($What + ': ' + $id + ' has nothing of the mod') }
    foreach ($row in $rows) {
        $id = [string]$row.id; $expected = [string[]]@($Held[$id] | Where-Object { $_ }); $has = @($row.has); $left = New-Object 'System.Collections.Generic.List[string]'
        $rider = @($expected | Where-Object { $_.StartsWith('class:', [StringComparison]::Ordinal) }).Count -ne 0; $sources = if ($expected.Count) { @(Get-KmcPublicSources $Held $id) } else { @() }
        $controls = @($(if (-not $rider) { } elseif ($id -ceq $Mounted) { 'MountState','Dismount','MountedCharge' } else { 'MountState','MountCompanion' }) | ForEach-Object { 'control:' + $KmcPublicControls[$_] })
        if (-not $Loading) { $gone = @($controls | Where-Object { $has -cnotcontains $_ }); Assert-KmcPublic ($gone.Count -eq 0) ($What + ': ' + $id + ' lacks the mounted control ' + (@($gone | ForEach-Object { $it = $_; @($KmcPublicControls.Keys | Where-Object { 'control:' + $KmcPublicControls[$_] -ceq $it }) }) -join ', ')) }
        foreach ($one in $has) {
            $part = ([string]$one).Split(':')
            if ($part[0] -ceq 'control') {
                Assert-KmcPublic (@($expected | Where-Object { $_ -cmatch '^(class|unit):' }).Count -ne 0) ($What + ': ' + $id + ', who is no Cavalier of this run, holds the mounted control ' + $part[1] + '. Either the mod gave it to a wrong unit, or he has a supported mount of his own: then this party does not fit the run')
                if ($controls -ccontains $one -and -not $left.Contains($one) -and @($has | Where-Object { $_ -ceq $one }).Count -eq 1) { continue }
            }
            if ($part[0] -ceq 'granted' -and $sources -ccontains $part[1]) { continue }
            if ($one -ceq ('fact:' + $KmcPublicDogSize + ':1') -and $expected -ccontains ('unit:' + $KmcPublicMounts.RidingDog) -and -not $left.Contains($one)) { continue }
            if ($Lent -ccontains $id -and $one -ceq ('toggle:' + $toggle) -and @($has | Where-Object { $_ -ceq $one }).Count -eq 1) { continue }
            if ($part[0] -ceq 'bar' -and $part.Count -eq 3) {
                if ($has -ccontains ('ability:' + $part[2]) -or $has -ccontains ('toggle:' + $part[2])) { continue }
                if ($Stale -and $part[2] -ceq $toggle) { $kept += ($id + '|' + $part[1]); continue }
            }
            $left.Add([string]$one)
        }
        $now = $left.ToArray(); [Array]::Sort($now, [StringComparer]::Ordinal); [Array]::Sort($expected, [StringComparer]::Ordinal)
        Assert-KmcPublic (($now -join '|') -ceq ($expected -join '|')) ($What + ': ' + $id + ' has other things of the mod than it may: ' + (@(Compare-Object @($expected) @($now) | ForEach-Object { $_.SideIndicator + $_.InputObject }) -join ', '))
    }
    if ($Stale) { return ,[string[]]$kept }
}

# The refusal, line by line: each belongs to a unit and an identity, every one that has to be there is, as often as it has to be, and no other.
# What gave a native feature is named once for each feature, as the world read at the same moment has it ($World, judged before).
function Assert-KmcPublicNamed([string[]]$References, $Five, $World, [string[]]$Stale, [string]$ToggleTitle) {
    $expected = New-Object 'System.Collections.Generic.List[string]'; $keys = @{}; foreach ($key in @('Class') + $KmcPublicHeld.Sword.fact + $KmcPublicHeld.Paw.fact) { $keys[$KmcPublicIds[$key]] = $key }
    foreach ($row in @(@('Sword',$Five.ownerId,$Five.petId,'Horse'),@('Paw',$Five.pawOwnerId,$Five.pawPetId,'Riding Dog'))) {
        $held = $KmcPublicHeld[$row[0]]; $expected.Add($row[1] + '|has Cavalier class levels'); $expected.Add($row[2] + '|is the KMC ' + $row[3])
        foreach ($key in $held.fact) { $expected.Add($row[1] + '|has the KMC Cavalier fact ' + $key) }; foreach ($key in $held.pool) { $expected.Add($row[1] + '|has the KMC Cavalier pool ' + $key) }; foreach ($key in $held.ability) { $expected.Add($row[1] + '|carries the KMC Cavalier effect or ability ' + $key) }
    }
    foreach ($row in @(Read-KmcPublicRows $World 'held')) { foreach ($one in @($row.has)) { if ($one -cmatch '^granted:(.+)$') { $expected.Add([string]$row.id + '|has a fact granted by the KMC Cavalier ' + $keys[$Matches[1]]) } } }
    foreach ($slot in @($Stale | Where-Object { $_ })) { $expected.Add($slot.Split('|')[0] + '|still shows "' + $ToggleTitle + '", which is gone, on action bar slot ' + $slot.Split('|')[1] + ' (select the character once to clear it)') }
    $named = New-Object 'System.Collections.Generic.List[string]'
    foreach ($line in $References) {
        $match = [regex]::Match([string]$line, '^(?:character|unit) .*\[(?<id>[^\[\]]+)\] (?<what>(?:is|has|carries|still shows) .+)$'); Assert-KmcPublic $match.Success ('the refusal has a line of another kind: ' + $line)
        $id = $match.Groups['id'].Value; $text = $match.Groups['what'].Value
        $named.Add($id + '|' + $text)
    }
    $want = $expected.ToArray(); $now = $named.ToArray(); [Array]::Sort($want, [StringComparer]::Ordinal); [Array]::Sort($now, [StringComparer]::Ordinal)
    Assert-KmcPublic (($now -join "`n") -ceq ($want -join "`n")) ('the refusal does not name exactly what is there: ' + (@(Compare-Object $want $now | ForEach-Object { $_.SideIndicator + $_.InputObject }) -join ', '))
}

# Every bar has what it remembered before, in whatever order the units and entries come; what it placed meanwhile may be there too.
function Assert-KmcPublicMemory($Before, $After) {
    Assert-KmcPublic ($Before -is [array] -and $After -is [array] -and @($Before).Count -ge 3) 'the action bars were not read'
    foreach ($unit in @($Before)) {
        $later = @(@($After) | Where-Object { [string]$_[0] -ceq [string]$unit[0] })
        Assert-KmcPublic ($later.Count -eq 1 -and @($later[0][1]).Count -eq @($unit[1]).Count) ('the action bar of ' + $unit[0] + ' is not read once before and after')
        for ($field = 0; $field -lt @($unit[1]).Count; $field++) { Assert-KmcPublic (@(@($unit[1][$field]) | Where-Object { $null -ne $_ -and @($later[0][1][$field]) -cnotcontains $_ }).Count -eq 0) 'the action bars did not get their own memory back' }
    }
}

# The identities the mod registers: the start without the mod looks for each of them. The candidate's own list is pinned here by its digest, in the
# commit the candidate is built from; Test-CavalierPublic.ps1 compares the pin with the compiled product. The removal run, the observer's request
# and the set the observer really used all have to be this list.
$KmcPublicRegistry = '2a903025017ecd1252d3029b139b84dcdb746dbb21a98815fa5055f38c9bb371'
function Get-KmcPublicRegistry($Ids) {
    $sorted = [string[]]@($Ids); [Array]::Sort($sorted, [StringComparer]::Ordinal); $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::ASCII.GetBytes(($sorted -join "`n")))).Replace('-','').ToLowerInvariant() } finally { $sha.Dispose() }
}
function Assert-KmcPublicRegistered($Ids) {
    Assert-KmcPublic ($Ids -is [array] -and @($Ids | Where-Object { $_ -isnot [string] -or $_ -cnotmatch '^[0-9a-f]{32}$' }).Count -eq 0 -and (Get-KmcPublicRegistry $Ids) -ceq $KmcPublicRegistry) 'the list of the mod''s own identities is not the one of this candidate'
}
# What the observer was told: the whole list, the launcher's two locks, and the people of this run.
function Assert-KmcPublicObserverRequest($Request, $ObserverRequest, [string]$LabRoot) {
    Assert-KmcPublicRegistered (Read-KmcPublic $ObserverRequest 'kmcBlueprintGuids')
    $told = Read-KmcPublic $ObserverRequest 'cavalier'; $expected = Get-KmcPublicObserver $LabRoot ([pscustomobject]@{ request = $Request.cavalierCold })
    Assert-KmcPublic ((ConvertTo-Json $told -Depth 4 -Compress) -ceq (ConvertTo-Json ([pscustomobject]$expected) -Depth 4 -Compress)) 'the observer was told other locks or other people'
}

# The mounted controls of every character as the product's own policy decides them, the totals with them, and the commands the run gave.
function Assert-KmcPublicControls($Request, $Game, $Holder) {
    $scenario = [string]$Request.scenario; $create = Test-KmcPublicScenario $scenario 'Create'; $source = if ($create) { $null } else { $Request.cavalierCold }
    $owners = if ($scenario -ceq 'cavalier-mammoth-save') { @($Holder.public.horseRider,$Holder.public.dogRider) }
        elseif ($create) { @([string](Read-KmcPublic $Holder 'public.saved.sword.id'),[string](Read-KmcPublic $Holder 'public.saved.paw.id')) }
        elseif ($scenario -cin 'cavalier-public-cold','cavalier-mammoth-cold') { @([string]$source.ownerId,[string]$source.pawOwnerId) } else { @() }
    $people = @($owners) + $(if ($create) { [string](Read-KmcPublic $Holder 'world.mainActor') } else { @([string]$source.mainId) + $(if ($scenario -ceq 'cavalier-removal') { @([string]$source.ownerId,[string]$source.pawOwnerId) } else { @() }) })
    $rows = @(Read-KmcPublicRows $Holder 'controlOwners'); $facts = 0; $slots = 0
    foreach ($row in $rows) {
        Assert-KmcPublic ($null -ne $row -and $null -eq $row.PSObject.Properties['fault'] -and -not [string]::IsNullOrEmpty([string]$row.unit) -and (Test-KmcManifestJsonInteger $row.hotbarSlots) -and $row.facts -is [array]) 'a row of the mounted controls is malformed'
        $slots += [long]$row.hotbarSlots; $kinds = @()
        foreach ($fact in @($row.facts)) {
            Assert-KmcPublic ($fact.desired -is [bool] -and (Test-KmcManifestJsonInteger $fact.count) -and [long]$fact.count -eq $(if ($fact.desired) { 1 } else { 0 })) ('a mounted control of ' + $row.unit + ' is not as the policy decides')
            Assert-KmcPublic ([string]$fact.guid -cmatch '^[0-9a-f]{32}$' -and (-not $fact.desired -or [string]$fact.guid -ceq $KmcPublicControls[[string]$fact.kind])) ('a mounted control of ' + $row.unit + ' is another ability than its kind: ' + $fact.kind)
            $facts += [long]$fact.count; if ($fact.desired) { $kinds += [string]$fact.kind }
        }
        $expected = if (@($owners) -cnotcontains [string]$row.unit) { '' } elseif ($Game.movementExperimentEnabled -eq $true) { 'MountCompanion|MountState' } else { 'MountState' }
        Assert-KmcPublic ((@($kinds | Sort-Object) -join '|') -ceq $expected -and ($expected -cne '' -or [long]$row.hotbarSlots -eq 0)) ('the mounted controls of ' + $row.unit + ' are ' + ($kinds -join ', ') + ', not ' + $(if ($expected) { $expected } else { 'none (one who has a supported mount of his own does not fit these runs)' }))
    }
    foreach ($id in $people) { Assert-KmcPublic (@($rows | Where-Object { [string]$_.unit -ceq $id }).Count -eq 1) ('the mounted controls of ' + $id + ' were not read once') }
    Read-KmcPublicNumber $Game 'managedControlFactCount' $facts
    Read-KmcPublicNumber $Game 'managedHotbarSlotCount' $slots
    $asked = if ($scenario -ceq 'cavalier-removal') { 2 } else { 0 }
    foreach ($name in @('nativeCastRequestCount','dispatchAcceptedCount','registeredRelationshipShellCount','relationshipProcessBindingCount')) { Read-KmcPublicNumber $Game $name $asked }
    Read-KmcPublicNumber $Game 'dispatchRejectedCount' 0
}

# The game's own result of a public run. Counts and roots here, the content above; returns the status of the class rows for PUB and BASE.
function Assert-KmcPublicGame($Request, $Game, $Producer) {
    $create = Test-KmcPublicScenario ([string]$Request.scenario) 'Create'; $name = if ($create) { 'cavalierIsolatedCreate' } else { 'cavalierIsolatedCold' }
    $holder = if ($null -ne $Game.PSObject.Properties[$name]) { $Game.$name } else { $null }
    if ([string]$Game.status -cne 'PASS') {
        if ($null -ne $holder -and @($holder.errors).Count -eq 0 -and @($Game.errors).Count -eq 0) { throw 'A failed public Cavalier run carries no failure.' }
        return ''
    }
    Assert-KmcPublic ($null -ne $holder) 'its evidence is missing'
    Assert-KmcPublic ((Read-KmcPublic $holder 'errors') -is [array] -and @($holder.errors).Count -eq 0) 'a passed run carries an error'
    Read-KmcPublicNumber $holder 'assertionFailCount' 0
    Read-KmcPublicNumber $holder 'assertionPassCount' $(switch -CaseSensitive ([string]$Request.scenario) { 'cavalier-public-cold' { 8 } 'cavalier-public-pre' { 6 } 'cavalier-mammoth-cold' { 6 } 'cavalier-removal' { 11 } default { 10 } })
    $root = [IO.Path]::GetFullPath((Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-staging') ('persistence-' + [string]$Request.runId)) 'Saved Games'))
    Assert-KmcPublic ((Read-KmcPublic $holder 'isolation.root') -ceq $root -and (Read-KmcPublic $holder 'isolation.savePath') -ceq $root) 'it did not save in its own root'
    Read-KmcPublicFlag $holder 'isolation.runtimeBound' $true
    Read-KmcPublicFlag $holder 'isolation.nativeBound' $true
    Read-KmcPublicNumber $Game 'saveRequestCount' $(if ($create) { 2 } elseif ([string]$Request.scenario -ceq 'cavalier-removal') { 1 } else { 0 })
    Read-KmcPublicNumber $Game 'loadRequestCount' $(if ($create) { 0 } else { 1 })
    Read-KmcPublicFlag $Game 'loadedAreaPresent' $true
    foreach ($count in @('duplicateControlFactCount','poisonedExecutionContextCount')) { Read-KmcPublicNumber $Game $count 0 }
    $script:KmcPublicNotes.Clear()
    if ($Request.scenario -cin 'cavalier-mammoth-save','cavalier-mammoth-cold') {
        Assert-KmcMammothGame $Request $holder $Producer
        Assert-KmcPublicControls $Request $Game $holder
        # The writer removes the hostile. Cold leaves it in the isolated
        # world and pauses after the final unpaused sample and peace release.
        $expectedMode = if ($create) { 'Default' } else { 'Pause' }
        $actualMode = Read-KmcPublic $Game 'currentGameMode'
        Assert-KmcPublic ($actualMode -is [string] -and $actualMode -ceq $expectedMode) "comparison terminal mode must be $expectedMode"
        return ''
    }
    if ($create) { Assert-KmcPublicCreated $Request $holder } else { Read-KmcPublicNumber $holder 'stage' 7; Assert-KmcPublicLoaded $Request $holder $Producer }
    Assert-KmcPublicControls $Request $Game $holder
    $rows = if ($create) { Get-KmcPublicRows $holder.public } elseif ([string]$Request.scenario -ceq 'cavalier-public-cold') { Get-KmcPublicColdRows $holder.public } else { '' }
    # Back in ordinary play. Only the level-up window of PUB and BASE may still stand open, shown with the level of the human in it, and then its rows are not proved.
    $mode = Read-KmcPublic $Game 'currentGameMode'; $open = if ($create) { $holder.public.classRows.PSObject.Properties['stillOpen'] } else { $null }
    $own = $null -ne $open -and $open.Value -is [Management.Automation.PSCustomObject] -and
        $null -ne $holder.public.classRows.PSObject.Properties['problem'] -and $holder.public.classRows.problem -is [string] -and
        ![string]::IsNullOrWhiteSpace($holder.public.classRows.problem) -and $open.Value.mode -ceq 'FullScreenUi' -and
        $open.Value.shown -is [bool] -and $open.Value.shown -and $open.Value.ownLevel -is [bool] -and $open.Value.ownLevel -and
        [string]$open.Value.unit -ceq [string]$holder.public.saved.sword.id
    Assert-KmcPublic ($mode -ceq 'Default' -or ($rows -cne 'proved' -and $mode -ceq 'FullScreenUi' -and $own)) ('it ended in the mode ' + $mode)
    return $rows
}

function Get-KmcPublicProducerGame($Request) {
    if (Test-KmcPublicScenario ([string]$Request.scenario) 'Create') { return $null }
    return Read-KmcJson (Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') ([string]$Request.cavalierCold.producerRunId)) 'runtime-game-result.json')
}

# The request: its declared run, and the source as the product itself checks it.
function Assert-KmcPublicRequest($Request) {
    $scenario = [string]$Request.scenario
    if ((Get-KmcPublicPlannedScenario ([string]$Request.runId)) -cne $scenario) { throw 'A public Cavalier run needs its declared run id.' }
    if (Test-KmcPublicScenario $scenario 'Create') { return }
    $source = $Request.cavalierCold; $older = $scenario -ceq 'cavalier-public-pre'; $ids = @('mainId') + $(if ($older) { @() } else { @('ownerId','petId','pawOwnerId','pawPetId') }); $guid = [Guid]::Empty
    if ($scenario -ceq 'cavalier-mammoth-cold') {
        $ids += 'chargeTargetId'
        if ($source.producerRunId -cne $Request.runId.Replace('mammoth-cold','mammoth-save') -or
            ![Guid]::TryParse($source.chargeTargetId,[ref]$guid) -or $guid -eq [Guid]::Empty) { throw 'Wrong Mammoth writer or hostile.' }
    }
    Assert-KmcExactProperties $source (@('producerRunId','manual') + $ids) 'public Cavalier source'
    Assert-KmcExactProperties $source.manual @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'public Cavalier source save'
    $values = @($ids | ForEach-Object { [string]$source.$_ })
    if (-not (Test-KmcPublicProducer $scenario ([string]$source.producerRunId) ([string]$Request.runId)) -or [string]$source.manual.fileName -cne (Get-KmcPublicInputLeaf $scenario) -or [string]$source.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
        ($older -and [string]$source.manual.sha256 -cne $KmcPublicOlderSha256) -or (-not $older -and [string]$source.manual.internalName -cne $(if ($scenario -ceq 'cavalier-removal-absent') { 'KMC_CLEANUP' } else { 'KMC_CAV' })) -or
        [string]::IsNullOrWhiteSpace([string]$source.manual.internalName) -or [string]::IsNullOrWhiteSpace([string]$source.manual.gameName) -or -not (Test-KmcManifestJsonInteger $source.manual.length) -or [long]$source.manual.length -le 0 -or
        -not [Guid]::TryParse([string]$source.manual.gameId, [ref]$guid) -or $guid -eq [Guid]::Empty -or [string]$source.manual.area -cnotmatch '^[0-9a-f]{32}$' -or @($values | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -ne 0 -or @($values | Sort-Object -Unique).Count -ne $values.Count) {
        throw 'The public Cavalier source is not the declared save, producer and identities.'
    }
}

# The start without the mod (the observer's record, composed by Test-KmcObserverResult.ps1): the same campaign and people, no trace of the mod.
function Assert-KmcPublicAbsent($Request, $Game) {
    if ([string]$Game.status -cne 'PASS') { return }
    $source = $Request.cavalierCold; $world = Read-KmcPublic $Game 'observations.world'
    Read-KmcPublicFlag $Game 'kmcDllInstalled' $false
    Read-KmcPublicNumber $Game 'checkFailCount' 0
    Assert-KmcPublic ((Read-KmcPublic $world 'mainCharacter') -ceq [string]$source.mainId) 'another main character was loaded without the mod'
    foreach ($id in @($source.mainId,$source.ownerId,$source.pawOwnerId)) { Assert-KmcPublic (@(Read-KmcPublicRows $world 'partyIds') -ccontains [string]$id) ('the party without the mod lacks ' + $id) }
    Read-KmcPublicNumber $world 'kmcBlueprintUnits' 0
    # Both are Fighters of level 2 without a companion, and neither of the old companions is anywhere.
    $people = @(Read-KmcPublicRows $Game 'observations.people.fighters'); Assert-KmcPublic ($people.Count -eq 2) 'the two retrained characters were not both read'
    foreach ($id in @($source.ownerId,$source.pawOwnerId)) {
        $one = @($people | Where-Object { [string]$_.id -ceq [string]$id }); Assert-KmcPublic ($one.Count -eq 1 -and (Test-KmcPublicList $one[0].classes @('48ac8db94d5de7645906c7d0ad3bcfbd:2')) -and [long]$one[0].level -eq 2 -and $one[0].hasPet -eq $false) ($id + ' is not a Fighter 2 without a companion')
    }
    foreach ($name in @('formerPets','modUnits')) { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Game ('observations.people.' + $name)) @()) 'a companion of the mod is still in the world' }
    foreach ($id in @($source.petId,$source.pawPetId)) { Assert-KmcPublic (@(Read-KmcPublicRows $world 'partyIds') -cnotcontains [string]$id) 'a former companion is in the party' }
    # Looked for by every identity the removed build registers; the game asked for none of them, and for no save.
    Assert-KmcPublic ((Read-KmcPublic $Game 'observations.absent.registry') -ceq $KmcPublicRegistry) 'the observer did not look for the whole list of identities'
    foreach ($name in @('missed','found','refusedSaves')) { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Game ('observations.absent.' + $name)) @()) ('the game asked for something of the mod, or for a save: ' + $name) }
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Game 'observations.log.kmcRelated') @()) 'the engine spoke of the mod'
    Assert-KmcPublic (@(Read-KmcPublicRows $Game 'archiveMembers.changed' | Where-Object { $_ -cne 'header.json' }).Count -eq 0 -and @(Read-KmcPublicRows $Game 'archiveMembers.missing').Count -eq 0 -and @(Read-KmcPublicRows $Game 'archiveMembers.added').Count -eq 0) 'the game changed the cleanup save'
    # A load counts itself in the save's header; nothing else there may change.
    $header = Read-KmcPublic $Game 'archiveMembers.header'
    Assert-KmcPublic ((Test-KmcPublicList (Read-KmcPublic $header 'changed') @('LoadedTimes')) -and [long](Read-KmcPublic $header 'loadedAfter') -eq [long](Read-KmcPublic $header 'loadedBefore') + 1) 'the game changed more in the header than its count of loads'
}

# The header of a save before and after a load: which values differ, and the count of loads.
function Get-KmcPublicHeaderDelta([string]$Before, [string]$After) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $read = { param($Path) $zip = [IO.Compression.ZipFile]::OpenRead($Path); try { $reader = New-Object IO.StreamReader($zip.GetEntry('header.json').Open()); try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() } } finally { $zip.Dispose() } }
    $old = & $read $Before; $new = & $read $After; $names = @(@($old.PSObject.Properties.Name) + @($new.PSObject.Properties.Name) | Sort-Object -Unique)
    $changed = @($names | Where-Object { $null -eq $old.PSObject.Properties[$_] -or $null -eq $new.PSObject.Properties[$_] -or -not (Test-KmcPublicSame $old.$_ $new.$_) })
    return [ordered]@{ changed = $changed; loadedBefore = [long]$old.LoadedTimes; loadedAfter = [long]$new.LoadedTimes }
}

# The launcher's final verdict of a PASS: the preserved result, the inventoried root and, for a loading run, the producer and its candidate.
function Assert-KmcPublicResult($Request, $Result) {
    if ([string]$Result.status -cne 'PASS') { return }
    $evidence = [IO.Path]::GetFullPath([string]$Request.evidenceRoot); $gamePath = Join-Path $evidence 'runtime-game-result.json'; $scenario = [string]$Request.scenario; $absent = $scenario -ceq 'cavalier-removal-absent'
    if (-not (Test-Path -LiteralPath $gamePath -PathType Leaf) -or (Get-KmcSha256 $gamePath) -cne [string]$Result.gameResultSha256) { throw 'A public Cavalier PASS lacks its preserved game result.' }
    $game = Read-KmcJson $gamePath; $create = Test-KmcPublicScenario $scenario 'Create'; $producer = Get-KmcPublicProducerGame $Request
    Assert-KmcPublic ([string]$game.status -ceq 'PASS') 'the launcher passed a failed game result'
    if (-not $create) {
        $before = Read-KmcJson (Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') ([string]$Request.cavalierCold.producerRunId)) 'runtime-result.json')
        Assert-KmcPublic ([string]$before.status -ceq 'PASS' -and [string]$before.gameResultSha256 -ceq (Get-KmcSha256 (Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-evidence') ([string]$Request.cavalierCold.producerRunId)) 'runtime-game-result.json'))) 'its producer did not pass or changed'
        if ($scenario -cne 'cavalier-public-pre') { Assert-KmcPublic ([string]$before.commit -ceq [string]$Request.commit -and [string]$before.dllSha256 -ceq [string]$Request.dllSha256) 'its producer ran another candidate' }
    }
    if ($absent) { Assert-KmcPublicSamePeople (Get-KmcPublicPeople $producer) $Request.cavalierCold }
    $rows = if ($absent) { Assert-KmcPublicAbsent $Request $game; '' } else { Assert-KmcPublicGame $Request $game $producer }
    $root = Read-KmcJson (Join-Path $evidence 'isolated-campaign-root.json'); $leaves = @($root.savedGames); $inputLeaf = Get-KmcPublicInputLeaf $scenario
    $expected = [ordered]@{}
    if ($create) { $expected['Auto_1.zks'] = $null; $expected['Manual_1_KMC_CAV.zks'] = [string]$game.cavalierIsolatedCreate.manual.sha256 }
    else { $expected[$inputLeaf] = if ($absent) { [string]$game.observations.archive.sha256After } else { [string]$Request.cavalierCold.manual.sha256 } }
    if ($scenario -ceq 'cavalier-removal') { $expected['Manual_2_KMC_CLEANUP.zks'] = [string]$game.cavalierIsolatedCold.public.removal.cleanup.sha256 }
    $failure = 'its root does not hold exactly the declared saves with the recorded bytes'
    Assert-KmcPublic ([string]$root.runId -ceq [string]$Request.runId -and @($root.unexpectedLeaves).Count -eq 0 -and $leaves.Count -eq $expected.Count) $failure
    foreach ($leaf in $expected.Keys) {
        $found = @($leaves | Where-Object { $_.name -is [string] -and $_.name -ceq $leaf })
        Assert-KmcPublic ($found.Count -eq 1) $failure
        $file = $found[0]
        Assert-KmcPublic ($file.directory -is [bool] -and !$file.directory -and
            $file.sha256 -is [string] -and $file.sha256 -cmatch '^[0-9a-f]{64}$' -and
            ($null -eq $expected[$leaf] -or $file.sha256 -ceq $expected[$leaf])) $failure
    }
    # What was loaded, as the running game listed it, independently of the host's own list.
    $inventoryPath = Join-Path $evidence 'runtime-loader-inventory.json'
    # The player's own profile was put back and checked by the launcher's own settlement, not only said to be so in its result.
    $settledPath = Join-Path $evidence 'cavalier-profile-settled.json'; Assert-KmcPublic (Test-Path -LiteralPath $settledPath -PathType Leaf) 'the record of the restored profile is missing'
    $settled = Read-KmcJson $settledPath; Assert-KmcPublic ([string]$settled.runId -ceq [string]$Request.runId -and $settled.profileRestoredAndVerified -eq $true -and $Result.modsRestored -eq $true -and $Result.saveProtectionPassed -eq $true) 'the profile, the mods or the saves were not restored'
    foreach ($note in $script:KmcPublicNotes) { Write-Host ('PUBLIC CAVALIER not shown: ' + $note) }
    if ($scenario -ceq 'cavalier-mammoth-save') {
        [void](Get-KmcComparisonInventory $evidence $Request $game)
    }
    elseif ($create) {
        $inventory = Read-KmcJson $inventoryPath; if ($null -ne $inventory.PSObject.Properties['observations']) { $inventory = $inventory.observations }
        $active = @($inventory.modEntries | Where-Object { $_.active -eq $true } | ForEach-Object { [string]$_.id } | Sort-Object)
        Assert-KmcPublic (($active -join '|') -ceq (@($game.cavalierIsolatedCreate.public.mods | Sort-Object) -join '|')) 'the loader lists other mods than the run'
        Write-Host ('PUBLIC CAVALIER class rows of the native window: ' + $rows)
    }
}
