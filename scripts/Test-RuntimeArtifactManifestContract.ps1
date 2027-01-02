$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
. (Join-Path $repo 'scripts/runtime/RuntimeHarness.Common.ps1')
$module=Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1'
. $module
# The duplicate-member guard was rewritten as a streaming XmlDictionaryReader pass (chunk6d-preview.206): the DOM
# walk ran for an hour on a multi-megabyte failed game result. Same objects, member names and refusal text.
$expected=@{'Assert-KmcManifestJsonMembersUnique'='fe0ce85c59ef1bd61fcb7055cedd9f1f46c929ab40e26c0bd3fb25daf1e3fbeb';'Test-KmcManifestJsonInteger'='3b5b6bd7fc63440d2e9ac1bc7fa922c5df3d21a064beeb2d748570692a60ab02';'Assert-KmcReadOnlyArtifactManifest'='580d67f5ce0ceff5d3fdc3f21fb0501495bfc9f78c03b0a928afb1bc6972979b'}
$names=[ordered]@{'Assert-KmcManifestJsonMembersUnique'='Assert-NoDuplicateJsonObjectProperties';'Test-KmcManifestJsonInteger'='Test-ExactJsonInteger';'Assert-KmcReadOnlyArtifactManifest'='Assert-RuntimeArtifactManifest'}
$errors=$null;$tokens=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($module,[ref]$tokens,[ref]$errors);if($errors.Count-ne0){throw 'Shared module syntax invalid'}
$checks=0
$assistedRegistrations=@(
    '            ($relativePath -ceq ''chunk7-small-fixture-evidence.json'' -and $kind -ceq ''chunk7-small-fixture-evidence'') -or',
    '            ($relativePath -ceq ''chunk7-small-fixture-cleanup-pending.json'' -and $kind -ceq ''chunk7-small-fixture-cleanup-pending'') -or',
    '            ($relativePath -ceq ''chunk7-stock-mammoth-fixture-evidence.json'' -and $kind -ceq ''chunk7-stock-mammoth-fixture-evidence'') -or',
    '            ($relativePath -ceq ''chunk7-stock-mammoth-fixture-cleanup-pending.json'' -and $kind -ceq ''chunk7-stock-mammoth-fixture-cleanup-pending'') -or',
    '            ($relativePath -ceq ''chunk7-assisted-cold-inventory-evidence.json'' -and $kind -ceq ''chunk7-assisted-cold-inventory-evidence'') -or',
    '            ($relativePath -ceq ''chunk7-assisted-cold-inventory-cleanup-pending.json'' -and $kind -ceq ''chunk7-assisted-cold-inventory-cleanup-pending'') -or',
    '            ($relativePath -ceq ''chunk7-assisted-fixture-evidence.json'' -and $kind -ceq ''chunk7-assisted-fixture-evidence'') -or',
    '            ($relativePath -ceq ''chunk7-assisted-fixture-cleanup-pending.json'' -and $kind -ceq ''chunk7-assisted-fixture-cleanup-pending'') -or',
    # The frames of a recorded plan run, and the line that refuses them in every other run (both tried below).
    '            ($relativePath -ceq ''cavalier-frames.csv'' -and $kind -ceq ''cavalier-frames'') -or',
    '        if ($relativePath -ceq ''cavalier-frames.csv'' -and ([string]$Request.scenario -cne ''cavalier-plan'' -or [string]$Request.runId -cnotmatch ''^(cav08-plan-frames-(idle-0[1-4]|(foot|mounted|fight)-0[1-8]|stack-0[1-6])|cav07-plan-frames-stack-0[1-6])$'')) { throw ''Only a recorded frame run may hold cavalier-frames.csv.'' }'
)
foreach($name in $names.Keys){
 $f=@($ast.FindAll({param($n)$n-is[Management.Automation.Language.FunctionDefinitionAst]-and$n.Name-ceq$name},$true));if($f.Count-ne1){throw 'Shared helper absent or duplicated'}
 $text=$f[0].Extent.Text.Replace("`r`n","`n")
 foreach($key in $names.Keys){$text=$text.Replace($key,$names[$key])}
 $text=$text.Replace('[Parameter(Mandatory = $true)]$ExpectedSha256,'+"`n"+'        [switch]$GameResult','[Parameter(Mandatory = $true)]$ExpectedSha256')
 $text=$text.Replace("if(`$GameResult){throw 'Runtime game-result evidenceManifestSha256 is not an exact lowercase SHA-256.'}; ",'').Replace("if(`$GameResult){throw 'Runtime artifact manifest hash does not match the runtime game result.'}; ",'')
 # The producer/cold registrations are required exactly once before isolating the legacy guard.
 if($name-ceq'Assert-KmcReadOnlyArtifactManifest'){
  foreach($addition in $assistedRegistrations){
   $registeredLine=$addition+[char]10
   $first=$text.IndexOf($registeredLine,[StringComparison]::Ordinal)
   if($first-lt0-or$first-ne$text.LastIndexOf($registeredLine,[StringComparison]::Ordinal)){throw 'An exact assisted artifact registration is missing or duplicated.'}
   $text=$text.Replace($registeredLine,'')
  }
 }
 # Isolate the unchanged historical guard from the exact reviewed Chunk 7 artifact registrations.
 # Test-Chunk7WorldEvidence and Test-Chunk7NativeDiagnostics exercise these exact leaf/kind
 # pairs with immutable manifest/hash/envelope positive and negative fixtures.
 foreach($addition in @(
     '            ($relativePath -ceq ''working-load-deserialization-evidence.json'' -and $kind -ceq ''working-load-deserialization-evidence'') -or',
     '            ($relativePath -ceq ''working-load-deserialization-pending.json'' -and $kind -ceq ''working-load-deserialization-pending'') -or',
     '            ($relativePath -ceq ''chunk7-cumulative-acquisition-evidence.json'' -and $kind -ceq ''chunk7-cumulative-acquisition-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-cumulative-acquisition-cleanup-pending.json'' -and $kind -ceq ''chunk7-cumulative-acquisition-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-acquired-manual-evidence.json'' -and $kind -ceq ''chunk7-acquired-manual-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-acquired-manual-cleanup-pending.json'' -and $kind -ceq ''chunk7-acquired-manual-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-manual-derived-evidence.json'' -and $kind -ceq ''chunk7-manual-derived-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-manual-derived-cleanup-pending.json'' -and $kind -ceq ''chunk7-manual-derived-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-manual-derived-evidence.json'' -and $kind -ceq ''chunk7-manual-derived-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-manual-derived-cleanup-pending.json'' -and $kind -ceq ''chunk7-manual-derived-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-manual-seed-evidence.json'' -and $kind -ceq ''chunk7-manual-seed-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-manual-seed-cleanup-pending.json'' -and $kind -ceq ''chunk7-manual-seed-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-bootstrap-inventory-evidence.json'' -and $kind -ceq ''chunk7-bootstrap-inventory-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-bootstrap-inventory-cleanup-pending.json'' -and $kind -ceq ''chunk7-bootstrap-inventory-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-native-bootstrap-evidence.json'' -and $kind -ceq ''chunk7-native-bootstrap-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-native-bootstrap-cleanup-pending.json'' -and $kind -ceq ''chunk7-native-bootstrap-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-progression-evidence.json'' -and $kind -ceq ''chunk7-progression-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-progression-cleanup-pending.json'' -and $kind -ceq ''chunk7-progression-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-ordinary-field-evidence.json'' -and $kind -ceq ''chunk7-ordinary-field-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-ordinary-field-cleanup-pending.json'' -and $kind -ceq ''chunk7-ordinary-field-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-small-calibration-evidence.json'' -and $kind -ceq ''chunk7-small-calibration-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-small-calibration-cleanup-pending.json'' -and $kind -ceq ''chunk7-small-calibration-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-ordinary-acquisition-evidence.json'' -and $kind -ceq ''chunk7-ordinary-acquisition-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-ordinary-cleanup-pending.json'' -and $kind -ceq ''chunk7-ordinary-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-world-evidence.json'' -and $kind -ceq ''chunk7-world-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-matched-pool-measurements.json'' -and $kind -ceq ''chunk7-matched-pool-measurements'') -or',
     '            ($relativePath -ceq ''runtime-loader-inventory.json'' -and $kind -ceq ''runtime-loader-inventory'') -or',
     '            ($relativePath -ceq ''chunk7-persistence-evidence.json'' -and $kind -ceq ''chunk7-persistence-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-world-cleanup-pending.json'' -and $kind -ceq ''chunk7-world-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-persistence-cleanup-pending.json'' -and $kind -ceq ''chunk7-persistence-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-combat-cleanup-pending.json'' -and $kind -ceq ''chunk7-combat-cleanup-pending'') -or',
     '            ($relativePath -ceq ''chunk7-native-life-evidence.json'' -and $kind -ceq ''chunk7-native-life-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-realtime-evidence.json'' -and $kind -ceq ''chunk7-realtime-evidence'') -or',
     '            ($relativePath -ceq ''chunk7-combat-evidence.json'' -and $kind -ceq ''chunk7-combat-evidence'') -or')){$text=$text.Replace($addition+[char]10,'')}
 $sha=[Security.Cryptography.SHA256]::Create();try{$actual=([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($text)))).Replace('-','').ToLowerInvariant()}finally{$sha.Dispose()}
 if($actual-cne$expected[$name]){throw ('Shared guard implementation changed: '+$name+' '+$actual)};$checks++
}
function Assert-ManifestRefusal($Request, $Hash, [bool]$GameResult, [string]$ExpectedError) {
    $errorText = $null
    try { Assert-KmcReadOnlyArtifactManifest $Request $Hash -GameResult:$GameResult }
    catch { $errorText = $_.Exception.Message }
    if ($errorText -cne $ExpectedError) {
        throw "Expected manifest refusal '$ExpectedError', received '$errorText'."
    }
}

# A private fixture exercises the real file and hash checks without writing a native run record.
$root = Join-Path ([IO.Path]::GetTempPath()) ('kmc-manifest-contract-' + [guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $root -ErrorAction Stop)
try {
    $request = [pscustomobject]@{ evidenceRoot = $root; runId = 'manifest-contract-fixture'; scenario = 'manifest-contract' }
    $artifactName = 'combat-scenario-evidence.jsonl'
    $artifactPath = Join-Path $root $artifactName
    $artifactText = '{"fixture":1}' + [char]10
    [IO.File]::WriteAllText($artifactPath, $artifactText)
    $manifest = [ordered]@{
        schemaVersion = 1
        runId = $request.runId
        scenario = $request.scenario
        createdAtUtc = '2026-01-01 00:00:00Z'
        artifacts = @([ordered]@{
            relativePath = $artifactName
            kind = 'combat-evidence'
            length = (Get-Item -LiteralPath $artifactPath).Length
            sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $artifactPath).Hash.ToLowerInvariant()
        })
    }
    $manifestPath = Join-Path $root 'runtime-artifacts.json'
    [IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 4))
    $manifestHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $manifestPath).Hash.ToLowerInvariant()
    foreach ($game in @($false, $true)) {
        Assert-KmcReadOnlyArtifactManifest $request $manifestHash -GameResult:$game
        $checks++
        $field = if ($game) { 'Runtime game-result' } else { 'Runtime result' }
        Assert-ManifestRefusal $request 'malformed' $game "$field evidenceManifestSha256 is not an exact lowercase SHA-256."
        $checks++
        $result = if ($game) { 'runtime game result' } else { 'runtime result' }
        Assert-ManifestRefusal $request ('0' * 64) $game "Runtime artifact manifest hash does not match the $result."
        $checks++
    }
    foreach ($run in 'cav08-plan-frames-foot-01', 'cav08-plan-frames-stack-01', 'cav07-plan-frames-stack-06', 'cav07-plan-frames-stack-07', 'cav07-plan-frames-foot-01', 'cav08-plan-world-use-01', 'cav08-plan-frames-foot-09', 'cav08-plan-frames-foot-01 cavalier-own-cold') {
        $run, $of = $run -split ' '; if (-not $of) { $of = 'cavalier-plan' }
        $frames = Join-Path $root 'cavalier-frames.csv'; [IO.File]::WriteAllText($frames, '1')
        $other = [pscustomobject]@{ evidenceRoot = $root; runId = $run; scenario = $of }; $made = ConvertFrom-Json -InputObject ($manifest | ConvertTo-Json -Depth 4); $made.runId = $run; $made.scenario = $of
        $made.artifacts = @([ordered]@{ relativePath = 'cavalier-frames.csv'; kind = 'cavalier-frames'; length = 1; sha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $frames).Hash.ToLowerInvariant() })
        $kept = [IO.File]::ReadAllText($manifestPath); [IO.File]::WriteAllText($manifestPath, ($made | ConvertTo-Json -Depth 4)); $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $manifestPath).Hash.ToLowerInvariant()
        try { if ($run -cin 'cav08-plan-frames-foot-01','cav08-plan-frames-stack-01','cav07-plan-frames-stack-06' -and $of -ceq 'cavalier-plan') { Assert-KmcReadOnlyArtifactManifest $other $hash } else { Assert-ManifestRefusal $other $hash $false 'Only a recorded frame run may hold cavalier-frames.csv.' }; $checks++ }
        finally { [IO.File]::WriteAllText($manifestPath, $kept); Remove-Item -LiteralPath $frames }
    }
    # Preserve the manifest and file length so only the artifact's content hash differs.
    [IO.File]::WriteAllText($artifactPath, $artifactText.Replace('1', '2'))
    foreach ($game in @($false, $true)) {
        Assert-ManifestRefusal $request $manifestHash $game "Runtime artifact bytes do not match the manifest: $artifactName"
        $checks++
    }
}
finally {
    Remove-Item -LiteralPath $root -Recurse -Force
}
foreach($leaf in @('Test-RuntimeResult.ps1','Test-RuntimeGameResult.ps1')){
 $p=Join-Path $PSScriptRoot ('runtime/'+$leaf);$errors=$null;$tokens=$null;$ast=[Management.Automation.Language.Parser]::ParseFile($p,[ref]$tokens,[ref]$errors)
 if($errors.Count-ne0){throw 'Result gate parse failed'};$text=Get-Content -Raw $p
 foreach($old in $names.Values){if($text.Contains($old)){throw ('Retired duplicate helper remains '+$old)}}
 $call=if($leaf-ceq'Test-RuntimeResult.ps1'){'Assert-KmcReadOnlyArtifactManifest $request $result.evidenceManifestSha256'}else{'Assert-KmcReadOnlyArtifactManifest $request $game.evidenceManifestSha256 -GameResult'}
 if(-not$text.Contains($call)){throw 'Result gate lost exact manifest invocation'};$checks++
}
'SHARED MANIFEST INTEGRATION PASS='+$checks+' FAIL=0; exact old guard bodies preserved, no native qualification'
