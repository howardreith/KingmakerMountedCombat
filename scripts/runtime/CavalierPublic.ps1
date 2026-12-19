# Cavalier Sprint 08B: the guarded runs that use the class as the public offer gives it. Dot-sourced by the launcher, its readers, the recovery
# tools and the gates; it sets no strict mode of its own. Functions that read files need RuntimeHarness.Common.ps1.
# Explicit and case-sensitive: the scenarios, two declared run ids for each, and what each one reads.

function Get-KmcPublicScenarios([ValidateSet('All','Create','Cold','Game')][string]$Kind = 'All') {
    $create = @('cavalier-public-create','cavalier-public-base'); $cold = @('cavalier-public-cold','cavalier-removal','cavalier-public-pre')
    switch ($Kind) { Create { return $create } Cold { return $cold } Game { return $create + $cold } default { return $create + $cold + @('cavalier-removal-absent') } }
}
function Test-KmcPublicScenario([string]$Scenario, [string]$Kind = 'All') { return $Scenario -cin @(Get-KmcPublicScenarios $Kind) }

function Get-KmcPublicPlannedScenario([string]$RunId) {
    foreach ($row in @(@('public-create','cavalier-public-create'),@('public-base','cavalier-public-base'),@('public-cold','cavalier-public-cold'),@('removal','cavalier-removal'),@('public-pre','cavalier-public-pre'),@('removal-absent','cavalier-removal-absent'))) {
        if ($RunId -cin @(('cav08-' + $row[0] + '-01'),('cav08-' + $row[0] + '-02'))) { return $row[1] }
    }
    return ''
}

# PUB feeds the two runs that load its Manual, the removal feeds the start without the mod, and PRE reads one save of an earlier build.
function Test-KmcPublicProducer([string]$Scenario, [string]$Producer) {
    switch -CaseSensitive ($Scenario) {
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

function Assert-KmcPublicCandidate([string]$RepoRoot, [string]$PackagePath, $Manifest, [string]$GameRoot) {
    $head = (Invoke-KmcPublicGit $RepoRoot @('rev-parse','HEAD')).lines[0]
    $branch = (Invoke-KmcPublicGit $RepoRoot @('branch','--show-current')).lines[0]
    if ([string]$Manifest.commit -cne $head -or [string]$Manifest.branch -cne $branch) { throw 'The package was not built from this commit and branch.' }
    if ($branch -cne ('codex/mounted-combat-cavalier-sprint08-' + $head.Substring(0, 8))) { throw 'A public run needs the Sprint 08 run alias of its own commit.' }
    if (@((Invoke-KmcPublicGit $RepoRoot @('rev-list','--parents','-n','1','HEAD')).lines[0] -split ' ').Count -ne 2) { throw 'The switch commit has not exactly one parent.' }
    # The commit changes the one line and nothing else.
    $changed = (Invoke-KmcPublicGit $RepoRoot @('diff','--no-ext-diff','--no-textconv','--no-renames','--raw','HEAD~1','HEAD')).lines
    $lines = @((Invoke-KmcPublicGit $RepoRoot @('diff','--no-ext-diff','--no-textconv','--no-renames','-U0','HEAD~1','HEAD')).lines | Where-Object { $_ -cmatch '^[-+]' -and $_ -cnotmatch '^(--- a/|\+\+\+ b/)' } | ForEach-Object { $_.TrimEnd("`r") })
    if ($changed.Count -ne 1 -or $changed[0] -cnotmatch ('^:100644 100644 [0-9a-f]+ [0-9a-f]+ M\t' + [regex]::Escape($KmcPublicSwitchFile) + '$') -or
        $lines.Count -ne 2 -or $lines[0] -cne ('-' + ($KmcPublicSwitchLine -f 'false')) -or $lines[1] -cne ('+' + ($KmcPublicSwitchLine -f 'true'))) {
        throw 'The last commit is not exactly the public switch.'
    }
    # Main neither holds this commit nor has the switch on in any file.
    [void](Invoke-KmcPublicGit $RepoRoot @('rev-parse','--verify','--quiet','refs/remotes/origin/main'))
    if ((Invoke-KmcPublicGit $RepoRoot @('merge-base','--is-ancestor','HEAD','refs/remotes/origin/main') @(0,1)).code -eq 0) { throw 'The private candidate is on main.' }
    if ((Invoke-KmcPublicGit $RepoRoot @('grep','-E','-q','OfferedInOrdinaryPlay[[:space:]]*=[[:space:]]*true','refs/remotes/origin/main','--','src') @(0,1)).code -eq 0) { throw 'The public switch is on in main.' }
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
    if ($absent) { $public = $game.cavalierIsolatedCold.public; $saved = $public.removal.cleanup; $ids = $request.cavalierCold }
    else { $created = $game.cavalierIsolatedCreate; $saved = $created.manual }
    if (-not $older -and [string]$saved.sha256 -cne $ExpectedSha256) { throw 'The producer recorded another save than the pinned one.' }
    $manual = [ordered]@{ internalName = $(if ($older) { Get-KmcPublicSaveName $path } elseif ($absent) { 'KMC_CLEANUP' } else { 'KMC_CAV' }); fileName = $leaf; sha256 = $ExpectedSha256; length = [long](Get-Item -LiteralPath $path).Length; lastWriteTimeUtcTicks = 0
        gameId = [string]$saved.gameId; gameName = [string]$saved.gameName; area = [string]$saved.area }
    $source = [ordered]@{ producerRunId = $ProducerRunId; manual = $manual }
    if ($absent) { foreach ($name in @('mainId','ownerId','petId','pawOwnerId','pawPetId')) { $source[$name] = [string]$ids.$name } }
    else {
        $source.mainId = [string]$created.world.mainActor
        if (-not $older) { $source.ownerId = [string]$created.public.saved.sword.id; $source.petId = [string]$created.public.saved.sword.pet.id; $source.pawOwnerId = [string]$created.public.saved.paw.id; $source.pawPetId = [string]$created.public.saved.paw.pet.id }
    }
    return [pscustomobject]@{ path = $path; sha256 = $ExpectedSha256; commit = [string]$result.commit; dllSha256 = [string]$result.dllSha256; older = $older; request = $source }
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
        if (-not $Source.older -and ([string]$Source.commit -cne [string]$Manifest.commit -or [string]$Source.dllSha256 -cne [string]$Manifest.dllSha256)) { throw 'The public producer ran another candidate than this package.' }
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

function Assert-KmcPublicOffer($Public) {
    Assert-KmcPublic ((Read-KmcPublic $Public 'route') -ceq 'Offer') 'the class did not come by the public offer'
    Read-KmcPublicFlag $Public 'switchOn' $true
    Read-KmcPublicFlag $Public 'privateAuthorization' $false
    $before = Read-KmcPublic $Public 'classesBefore'; $offered = Read-KmcPublic $Public 'classesOffered'; $after = Read-KmcPublic $Public 'classesAfter'
    Assert-KmcPublic ($before -is [array] -and @($before).Count -ge 2 -and @($before | Where-Object { $_ -isnot [string] -or $_ -cnotmatch '^[0-9a-f]{32}$' }).Count -eq 0 -and @($before) -cnotcontains $KmcPublicCavalier) 'the native class list before the offer is not a list without the class'
    Assert-KmcPublic (Test-KmcPublicList $offered (@($before) + $KmcPublicCavalier)) 'the offered list is not the native one with the class last'
    Assert-KmcPublic (Test-KmcPublicList $after @($before)) 'the native class list is not restored'
}

# One Cavalier of the two, at one level, as the charter describes it (class and archetype, order, bond, pools, pet and companion rank).
function Assert-KmcPublicPair($Row, [ValidateSet('Sword','Paw')][string]$Order, [int]$Level, [string]$What) {
    $paw = $Order -ceq 'Paw'; $mount = if ($paw) { 'RidingDog' } else { 'Horse' }
    Assert-KmcPublic ((Read-KmcPublic $Row 'race') -ceq $(if ($paw) { 'Halfling' } else { 'Human' })) ($What + ': race')
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'classes') @("CavalierClass:$Level" + $(if ($paw) { '/CavalierGendarmeArchetype' } else { '' }))) ($What + ': class, level or archetype')
    Read-KmcPublicNumber $Row 'level' $Level
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'orders') @($Order)) ($What + ': not exactly its one order')
    Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $Row 'bonds') @($mount)) ($What + ': not exactly its one mount bond')
    Read-KmcPublicNumber $Row 'ownedPets' 1
    Read-KmcPublicNumber $Row 'rank' $Level
    $id = Read-KmcPublic $Row 'id'
    Assert-KmcPublic ($id -is [string] -and $id.Length -gt 0 -and (Read-KmcPublic $Row 'pet.master') -ceq $id -and (Read-KmcPublic $Row 'pet.id') -cne $id -and (Read-KmcPublic $Row 'pet.blueprint') -ceq $KmcPublicMounts[$mount]) ($What + ': the mount is not its own')
    # The native companion table: 2 hit dice at rank 1, 3 at rank 2.
    Read-KmcPublicNumber $Row 'pet.characterLevel' (1 + $Level)
    $features = @(Read-KmcPublicRows $Row 'ofMod'); $has = { param($Name) $features -ccontains ($Name + ':1') }
    $orders = @('Sword','Lion','Cockatrice','Shroud','Paw','Flame')
    Assert-KmcPublic ((& $has ('CavalierOrder' + $Order + 'Progression')) -and @($orders | Where-Object { $_ -cne $Order -and (& $has ('CavalierOrder' + $_ + 'Progression')) }).Count -eq 0 -and (& $has ('CavalierMount' + $mount)) -and (& $has 'CavalierChallengeFeature')) ($What + ': its features are not those of its order')
    Assert-KmcPublic ((& $has 'CavalierTacticianFeature') -ne $paw -and (& $has 'CavalierPawWardFeature') -eq ($paw -and $Level -ge 2)) ($What + ': Tactician or Danger Ward does not follow the path')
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
    foreach ($row in @($Level.PSObject.Properties | Where-Object { $_.Name.EndsWith('IllegalAttempts', [StringComparison]::Ordinal) })) {
        Assert-KmcPublic (@($row.Value | Where-Object { $_.accepted -ne $false }).Count -eq 0) ($row.Name + ': the game accepted a refused choice')
    }
}

# The class rows of the native window are reported apart: 'proved', or why not. They never fail the run and are never counted as shown.
function Get-KmcPublicRows($Public) {
    $rows = Read-KmcPublic $Public 'classRows'
    if ($null -ne $rows.PSObject.Properties['problem']) { return 'not shown: ' + [string]$rows.problem }
    foreach ($name in @('rows','rowsAfter','afterCavalier','afterFighter','afterLateClick','withdrawn')) { if ($null -eq $rows.PSObject.Properties[$name]) { return 'not shown: the record lacks ' + $name } }
    $fighter = '48ac8db94d5de7645906c7d0ad3bcfbd'
    if (@($rows.rows | Where-Object { $_ -ceq $KmcPublicCavalier }).Count -ne 1 -or $rows.afterCavalier -cne $KmcPublicCavalier) { return 'not shown: the window did not offer the class once and take it' }
    if ($rows.afterFighter -cne $fighter -or $rows.withdrawn -ne $true -or $rows.afterLateClick -cne $fighter) { return 'not shown: a late click on the old row changed the choice' }
    if (@($rows.rowsAfter).Count -eq 0 -or @($rows.rowsAfter) -ccontains $KmcPublicCavalier) { return 'not shown: the window kept the class after the offer' }
    return 'proved'
}

function Assert-KmcPublicCreated($Request, $Holder) {
    $public = Read-KmcPublic $Holder 'public'
    Assert-KmcPublicOffer $public
    $base = [string]$Request.scenario -ceq 'cavalier-public-base'; $mods = @(Read-KmcPublicRows $public 'mods')
    if ($base) { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $public 'mods') @('KingmakerMountedCombat')) ('another mod was active: ' + ($mods -join ', ')) }
    else { foreach ($mod in @('CallOfTheWild','KingmakerGunslinger','KingmakerMountedCombat','ProperFlanking2')) { Assert-KmcPublic ($mods -ccontains $mod) ($mod + ' was not active') } }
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
    # The Paw, the Sword instead, the Paw again: each state whole, the third exactly the first.
    $states = @(Read-KmcPublicRows $public 'paw.switch')
    Assert-KmcPublic ($states.Count -eq 3 -and (Test-KmcPublicSame $states[0] $states[2]) -and -not (Test-KmcPublicSame $states[0].ofMod $states[1].ofMod)) 'the order changed and changed back does not end where it began'
    for ($index = 0; $index -lt 3; $index++) {
        $order = if ($index -eq 1) { 'Sword' } else { 'Paw' }; $other = if ($index -eq 1) { 'Paw' } else { 'Sword' }; $state = $states[$index]; $features = @(Read-KmcPublicRows $state 'ofMod')
        Read-KmcPublicFlag $state 'complete' $true
        Assert-KmcPublic ((Test-KmcPublicList (Read-KmcPublic $state 'orders') @($order)) -and (Test-KmcPublicList (Read-KmcPublic $state 'bonds') @($(if ($index -eq 1) { 'Horse' } else { 'RidingDog' }))) -and
            $features -ccontains ('CavalierOrder' + $order + 'Progression:1') -and @($features | Where-Object { $_ -cmatch ('^Cavalier(Order)?' + $other) -or $_ -cmatch $(if ($index -eq 1) { 'RidingDog' } else { 'MountHorse' }) }).Count -eq 0) ('state ' + ($index + 1) + ' of the changed order keeps something of the other one')
    }
    foreach ($pair in @(@('sword','created'),@('paw','advanced'))) {
        $grown = Read-KmcPublic $public ($pair[0] + '.' + $pair[1]); $saved = Read-KmcPublic $public ('saved.' + $pair[0])
        foreach ($name in @('id','classes','orders','bonds','ofMod','pools','abilities')) { Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $grown $name) (Read-KmcPublic $saved $name)) ('the saved ' + $pair[0] + ' is not the one that was built: ' + $name) }
        Assert-KmcPublic ((Read-KmcPublic $grown 'pet.id') -ceq (Read-KmcPublic $saved 'pet.id')) 'the saved pet is another one'
    }
    Assert-KmcPublic (@((Read-KmcPublic $public 'saved.sword.id'),(Read-KmcPublic $public 'saved.paw.id'),(Read-KmcPublic $public 'saved.sword.pet.id'),(Read-KmcPublic $public 'saved.paw.pet.id'),(Read-KmcPublic $Holder 'world.mainActor') | Sort-Object -Unique).Count -eq 5) 'the five characters are not distinct'
    Assert-KmcPublic (Test-KmcCavalierControlUnchanged (Read-KmcPublic $Holder 'control.before') (Read-KmcPublic $Holder 'control.after')) 'the main character changed'
    Assert-KmcPublic ((Read-KmcPublic $Holder 'manual.fileName') -ceq 'Manual_1_KMC_CAV.zks' -and (Read-KmcPublic $Holder 'manual.gameId') -ceq (Read-KmcPublic $Holder 'world.gameId') -and (Read-KmcPublic $Holder 'manual.sha256') -cmatch '^[0-9a-f]{64}$') 'the Manual is not the declared one'
    Read-KmcPublicNumber $Holder 'world.autosaveWrites' 1
    Read-KmcPublicNumber $Holder 'stage' 60
}

# A loaded character against the producer's own record of it right before the save. The bar may gain slots when a character is first shown.
function Assert-KmcPublicReload($Loaded, $Saved, [string]$What) {
    foreach ($name in @('id','level','experience','race','classes','orders','bonds','ofMod','pools','abilities','toggles','benefits','ownedPets','rank')) {
        Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $Loaded $name) (Read-KmcPublic $Saved $name)) ($What + ' came back with another ' + $name)
    }
    foreach ($name in @('id','blueprint','master','characterLevel')) { Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $Loaded ('pet.' + $name)) (Read-KmcPublic $Saved ('pet.' + $name))) ($What + ' came back with another pet ' + $name) }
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
        Assert-KmcPublic ($found -is [array] -and @($found).Count -eq 0 -and [long](Read-KmcPublic $older 'units') -ge 1) ('the older campaign names the mod: ' + (@($found) -join '; '))
        $was = Read-KmcPublic $Producer 'cavalierIsolatedCreate.control.before'
        foreach ($name in @('id','blueprint','characterLevel','classes')) { Assert-KmcPublic (Test-KmcPublicSame (Read-KmcPublic $older ('main.' + $name)) (Read-KmcPublic $was $name)) ('the older main character came back with another ' + $name) }
        Read-KmcPublicNumber $older 'main.cavalierLevel' 0
        Read-KmcPublicFlag $older 'main.hasPet' $false
        return
    }
    foreach ($pair in @(@('sword','Sword',1,'the human'),@('paw','Paw',2,'the halfling'))) {
        $loaded = Read-KmcPublic $public ($pair[0] + '.loaded')
        Assert-KmcPublicPair $loaded $pair[1] $pair[2] $pair[3]
        Assert-KmcPublicReload $loaded (Read-KmcPublic $Producer ('cavalierIsolatedCreate.public.saved.' + $pair[0])) $pair[3]
    }
    Assert-KmcPublic ((Read-KmcPublic $public 'sword.loaded.id') -ceq [string]$source.ownerId -and (Read-KmcPublic $public 'sword.loaded.pet.id') -ceq [string]$source.petId -and (Read-KmcPublic $public 'paw.loaded.id') -ceq [string]$source.pawOwnerId -and (Read-KmcPublic $public 'paw.loaded.pet.id') -ceq [string]$source.pawPetId) 'the request names other characters'
    if ($removal) { Assert-KmcPublicRemoval $Request $public }
    else {
        Assert-KmcPublicPair (Read-KmcPublic $public 'sword.advanced') 'Sword' 2 'the human at level 2'
        Assert-KmcPublic ((Read-KmcPublic $public 'sword.advanced.id') -ceq [string]$source.ownerId -and (Read-KmcPublic $public 'sword.advanced.pet.id') -ceq [string]$source.petId) 'the level changed the human or the Horse for another'
        $levels = @(Read-KmcPublicRows $public 'sword.builder'); Assert-KmcPublic ($levels.Count -eq 1) 'not exactly one level was taken'
        Assert-KmcPublicLevel $levels[0] 2 'CavalierClass' @()
    }
}

function Assert-KmcPublicRemoval($Request, $Public) {
    $source = $Request.cavalierCold; $removal = Read-KmcPublic $Public 'removal'; $main = [string]$source.mainId
    # The ward stood on the main character and lent his bar its toggle.
    Assert-KmcPublic ((Read-KmcPublic $removal 'cast') -cmatch '/True$') 'the ward was not cast'
    $wards = @(Read-KmcPublicRows $removal 'wards'); Assert-KmcPublic ($wards -ccontains ($main + ':CavalierPawWardWillBuff') -and @($wards | Where-Object { $_ -cnotmatch ':CavalierPawWardWillBuff$' }).Count -eq 0) 'the ward did not stand on the main character'
    $bar = @(Read-KmcPublicRows $removal 'barWithWard'); Assert-KmcPublic ($bar.Count -eq 1 -and $bar[0] -cmatch '^[1-9][0-9]*:CavalierPawWardReactionToggle$') 'his action bar did not show the one toggle'
    # Refused, with everything that is left by name, and nothing done.
    $refusal = Read-KmcPublic $removal 'refusal'; $names = @(Read-KmcPublicRows $refusal 'references')
    Read-KmcPublicFlag $refusal 'accepted' $false
    Assert-KmcPublic ((Read-KmcPublic $refusal 'state') -ceq 'Refused' -and -not [string]::IsNullOrWhiteSpace([string](Read-KmcPublic $refusal 'status'))) 'the preparation does not say that it refused'
    foreach ($id in @($source.ownerId,$source.pawOwnerId)) { Assert-KmcPublic (@($names | Where-Object { $_.Contains('[' + $id + '] has Cavalier class levels') }).Count -eq 1) ('the refusal does not name the Cavalier ' + $id) }
    foreach ($id in @($source.petId,$source.pawPetId)) { Assert-KmcPublic (@($names | Where-Object { $_.Contains('[' + $id + '] is the KMC') }).Count -eq 1) ('the refusal does not name the companion ' + $id) }
    # The slot is named exactly when the bar still holds it.
    $kept = @(Read-KmcPublicRows $removal 'barAfterWard'); $slots = @($names | Where-Object { $_.Contains('[' + $main + ']') })
    Assert-KmcPublic ($slots.Count -eq $kept.Count -and $kept.Count -le 1 -and ($kept.Count -eq 0 -or ($kept[0] -ceq $bar[0] -and $slots[0].Contains('on action bar slot ' + $kept[0].Split(':')[0] + ' ')))) 'the refusal and the action bar differ about the kept slot'
    Read-KmcPublicFlag $refusal 'mounted' $true
    $manual = [pscustomobject]@{ 'Manual_1_KMC_CAV.zks' = [string]$source.manual.sha256 }
    Assert-KmcPublic ((Test-KmcPublicSame (Read-KmcPublic $refusal 'filesBefore') $manual) -and (Test-KmcPublicSame (Read-KmcPublic $refusal 'filesAfter') $manual)) 'a refused preparation wrote or changed a save'
    # An open level.
    foreach ($row in @(@('pending',$true),@('switchedOff',$false),@('setting',$true),@('offered',$true),@('pendingAfterCancel',$false))) { Read-KmcPublicFlag $removal ('openLevel.' + $row[0]) $row[1] }
    Read-KmcPublicNumber $removal 'openLevel.levelAfterCancel' 1
    # Retrained: two levels of Fighter each, and nothing of the mod on either.
    foreach ($race in @('Human','Halfling')) {
        $levels = @(Read-KmcPublicRows $removal ('retrained' + $race)); Assert-KmcPublic ($levels.Count -eq 2) ('the ' + $race + ' was not rebuilt to level 2')
        Assert-KmcPublic ([string]$levels[0].class -ceq 'FighterClass' -and [string]$levels[1].class -ceq 'FighterClass' -and [long]$levels[0].nextLevel -eq 1 -and [long]$levels[1].nextLevel -eq 2) ('the ' + $race + ' was not rebuilt as a Fighter')
    }
    foreach ($row in @(@('sword',$source.ownerId),@('paw',$source.pawOwnerId))) {
        $unit = Read-KmcPublic $removal $row[0]
        Assert-KmcPublic ((Read-KmcPublic $unit 'id') -ceq [string]$row[1] -and (Test-KmcPublicList (Read-KmcPublic $unit 'classes') @('FighterClass:2'))) ('the ' + $row[0] + ' is not the same character, now a Fighter 2')
        foreach ($name in @('orders','bonds','ofMod','pools','abilities','toggles','benefits','bar')) { Assert-KmcPublic (Test-KmcPublicList (Read-KmcPublic $unit $name) @()) ('the retrained ' + $row[0] + ' keeps ' + $name) }
    }
    # Accepted: one save of the preparation's own name, checked by it, and the bars' own memory back.
    Read-KmcPublicFlag $removal 'acceptance.accepted' $true
    Assert-KmcPublic (@(Read-KmcPublicRows $removal 'acceptance.references').Count -eq 0) 'the accepted preparation still names something'
    $cleanup = Read-KmcPublic $removal 'cleanup'
    Assert-KmcPublic ((Read-KmcPublic $cleanup 'state') -ceq 'Ready' -and @(Read-KmcPublicRows $cleanup 'hits').Count -eq 0 -and [long](Read-KmcPublic $cleanup 'members') -ge 1) 'the cleanup save was not found clean'
    Assert-KmcPublic ((Read-KmcPublic $cleanup 'fileName') -ceq 'Manual_2_KMC_CLEANUP.zks' -and (Read-KmcPublic $cleanup 'internalName') -ceq 'KMC_CLEANUP' -and (Read-KmcPublic $cleanup 'gameId') -ceq [string]$source.manual.gameId -and (Read-KmcPublic $cleanup 'area') -ceq [string]$source.manual.area -and
        (Read-KmcPublic $cleanup 'sha256') -cmatch '^[0-9a-f]{64}$' -and (Read-KmcPublic $cleanup 'sha256') -ceq (Read-KmcPublic $cleanup 'checkedSha256') -and (Read-KmcPublic $cleanup 'sha256') -cne [string]$source.manual.sha256) 'the cleanup save is not the declared one'
    $memory = Read-KmcPublic $removal 'memoryBefore'; Assert-KmcPublic ($memory -is [array] -and @($memory).Count -ge 3 -and (Test-KmcPublicSame $memory (Read-KmcPublic $removal 'memoryAfter'))) 'the action bars did not get their own memory back'
    Read-KmcPublicFlag $removal 'switchedOff' $true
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
    Read-KmcPublicNumber $holder 'assertionPassCount' $(switch -CaseSensitive ([string]$Request.scenario) { 'cavalier-public-cold' { 8 } 'cavalier-public-pre' { 6 } 'cavalier-removal' { 11 } default { 10 } })
    $root = [IO.Path]::GetFullPath((Join-Path (Join-Path (Join-Path (Get-KmcLabRoot) 'runtime-staging') ('persistence-' + [string]$Request.runId)) 'Saved Games'))
    Assert-KmcPublic ((Read-KmcPublic $holder 'isolation.root') -ceq $root -and (Read-KmcPublic $holder 'isolation.savePath') -ceq $root) 'it did not save in its own root'
    Read-KmcPublicFlag $holder 'isolation.runtimeBound' $true
    Read-KmcPublicFlag $holder 'isolation.nativeBound' $true
    Read-KmcPublicNumber $Game 'saveRequestCount' $(if ($create) { 2 } elseif ([string]$Request.scenario -ceq 'cavalier-removal') { 1 } else { 0 })
    Read-KmcPublicNumber $Game 'loadRequestCount' $(if ($create) { 0 } else { 1 })
    Read-KmcPublicFlag $Game 'loadedAreaPresent' $true
    foreach ($count in @('duplicateControlFactCount','poisonedExecutionContextCount')) { Read-KmcPublicNumber $Game $count 0 }
    if ($create) { Assert-KmcPublicCreated $Request $holder; return (Get-KmcPublicRows $holder.public) }
    Assert-KmcPublicLoaded $Request $holder $Producer
    return ''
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
    Assert-KmcExactProperties $source (@('producerRunId','manual') + $ids) 'public Cavalier source'
    Assert-KmcExactProperties $source.manual @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'public Cavalier source save'
    $values = @($ids | ForEach-Object { [string]$source.$_ })
    if (-not (Test-KmcPublicProducer $scenario ([string]$source.producerRunId)) -or [string]$source.manual.fileName -cne (Get-KmcPublicInputLeaf $scenario) -or [string]$source.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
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
    Assert-KmcPublic (@(Read-KmcPublicRows $Game 'archiveMembers.changed' | Where-Object { $_ -cne 'header.json' }).Count -eq 0 -and @(Read-KmcPublicRows $Game 'archiveMembers.missing').Count -eq 0 -and @(Read-KmcPublicRows $Game 'archiveMembers.added').Count -eq 0) 'the game changed the cleanup save'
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
    $rows = if ($absent) { Assert-KmcPublicAbsent $Request $game; '' } else { Assert-KmcPublicGame $Request $game $producer }
    $root = Read-KmcJson (Join-Path $evidence 'isolated-campaign-root.json'); $leaves = @($root.savedGames); $inputLeaf = Get-KmcPublicInputLeaf $scenario
    $expected = [ordered]@{}
    if ($create) { $expected['Auto_1.zks'] = $null; $expected['Manual_1_KMC_CAV.zks'] = [string]$game.cavalierIsolatedCreate.manual.sha256 }
    else { $expected[$inputLeaf] = if ($absent) { [string]$game.observations.archive.sha256After } else { [string]$Request.cavalierCold.manual.sha256 } }
    if ($scenario -ceq 'cavalier-removal') { $expected['Manual_2_KMC_CLEANUP.zks'] = [string]$game.cavalierIsolatedCold.public.removal.cleanup.sha256 }
    Assert-KmcPublic ([string]$root.runId -ceq [string]$Request.runId -and @($root.unexpectedLeaves).Count -eq 0 -and $leaves.Count -eq $expected.Count -and
        @($leaves | Where-Object { $_.directory -ne $false -or -not $expected.Contains([string]$_.name) -or ($null -ne $expected[[string]$_.name] -and [string]$_.sha256 -cne $expected[[string]$_.name]) }).Count -eq 0) 'its root does not hold exactly the declared saves with the recorded bytes'
    # What was loaded, as the running game listed it, independently of the host's own list.
    $inventoryPath = Join-Path $evidence 'runtime-loader-inventory.json'
    if ($create) {
        $inventory = Read-KmcJson $inventoryPath; if ($null -ne $inventory.PSObject.Properties['observations']) { $inventory = $inventory.observations }
        $active = @($inventory.modEntries | Where-Object { $_.active -eq $true } | ForEach-Object { [string]$_.id } | Sort-Object)
        Assert-KmcPublic (($active -join '|') -ceq (@($game.cavalierIsolatedCreate.public.mods | Sort-Object) -join '|')) 'the loader lists other mods than the run'
        Write-Host ('PUBLIC CAVALIER class rows of the native window: ' + $rows)
    }
}
