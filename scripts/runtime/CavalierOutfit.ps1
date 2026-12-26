# The six pictures of cavalier-outfit-photo: the three outfits the owner chose from, each on a man and on a woman, taken from the game's own
# creation screen. The table repeats src/KingmakerMountedCombat/Integration/CavalierOutfitPhoto.cs; Test-CavalierPublicationScenario.ps1 compares them.
$KmcCavalierOutfits = @(
    [pscustomobject]@{ name = 'A surcoat'; primary = 18; secondary = 22
        Male = @('9f43e8be7314022499f8f76f56977c2b','fe7228f8fe2674e44810a869fde98f25','72d1be932ef5e504ca23d046599d4881','81ee997389d3ae248b26558dd195fe26','cd93b3f182d542d4d8a4b46a7da87e4f')
        Female = @('23fa96b76f9b50d4db65b4d681971203','6023436ccc939ca47b240ca6c26a31a1','8ac9a0cc7434a1142a3fb3eaef99642e','ec661cb9255cd4d469f641e736af1f7a','c54f49e75f8c9a34891349b2761ce701') }
    [pscustomobject]@{ name = 'B harness'; primary = 22; secondary = 18
        Male = @('551682302c6f9b146b7657c52b5cabac','ee223a40b07047d49af833d7b37fa1a5','8fb44557ca06c51449fbcd3ba57f9f6e','535419869ab5ff2448556c6bf320cc6a','cd93b3f182d542d4d8a4b46a7da87e4f')
        Female = @('d771acb96d986484dbd006a78a65cdba','3375e29a9cb86694ab03ec85d6f980f7','c4bebdc17f1fa9f4b969e90565941e8f','b6ddd325cc180834e91007d8f6f0b07e','c54f49e75f8c9a34891349b2761ce701') }
    [pscustomobject]@{ name = 'C lion coat'; primary = 6; secondary = 0
        Male = @('ee8526aaec30e2b40b4b9b5d5328958b','b02bf2e6ccda54e428b8cb09ae9a74d2','72d1be932ef5e504ca23d046599d4881','81ee997389d3ae248b26558dd195fe26','cd93b3f182d542d4d8a4b46a7da87e4f')
        Female = @('f367c278f5c707e4bb05586ec1fe7e04','e5467dad62c7ca045828895459216328','8ac9a0cc7434a1142a3fb3eaef99642e','ec661cb9255cd4d469f641e736af1f7a','c54f49e75f8c9a34891349b2761ce701') }
)
# The owner's choice: what the class itself wears before the run dresses it.
$KmcCavalierOutfitChosen = 'B harness'

# What the run says it photographed, against the table and against the files in its own evidence folder. The game has already compared each figure
# with the table before it took the picture; here its record of that, and the pictures themselves, are read again.
function Assert-KmcCavalierOutfit($Outfit, [string]$ClassGuid, [string]$EvidenceRoot) {
    if ($null -eq $Outfit) { throw 'The outfit run carries no record of its pictures.' }
    Assert-KmcExactProperties $Outfit @('step','own','pictures','cancelled','restored') 'Cavalier outfit record'
    if ($Outfit.cancelled -isnot [bool] -or -not $Outfit.cancelled) { throw 'The creation screen was not cancelled natively.' }
    if ($Outfit.restored -isnot [bool] -or -not $Outfit.restored) { throw 'The clothes, the screen or the main menu did not go back.' }
    $own = $Outfit.own
    if ($null -eq $own) { throw 'The run did not record what the class itself wears.' }
    Assert-KmcExactProperties $own @('gender','classGuid','parts','primary','secondary','textures','frame') 'Cavalier own outfit'
    $chosen = @($KmcCavalierOutfits | Where-Object { $_.name -ceq $KmcCavalierOutfitChosen })[0]
    foreach ($name in 'primary','secondary','textures','frame') { if (-not (Test-KmcManifestJsonInteger $own.$name)) { throw "The class's own outfit has no whole number $name." } }
    if ([string]$own.gender -cne 'Male' -or -not $ClassGuid -or [string]$own.classGuid -cne $ClassGuid -or (@($own.parts) -join ',') -cne ($chosen.Male -join ',') -or
        [long]$own.primary -ne $chosen.primary -or [long]$own.secondary -ne $chosen.secondary -or [long]$own.textures -lt 1) { throw "The class itself does not wear $($chosen.name)." }
    $pictures = @($Outfit.pictures)
    if ($pictures.Count -ne 6) { throw "Six outfit pictures are needed, not $($pictures.Count)." }
    $folder = Join-Path ([IO.Path]::GetFullPath($EvidenceRoot)) 'outfit'
    $files = @(Get-ChildItem -LiteralPath $folder -Force -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
    if ($files.Count -ne 6) { throw "The outfit folder must hold exactly the six pictures, not $($files.Count) entries." }
    $seen = @{}; $lastFrame = [long]$own.frame
    for ($index = 0; $index -lt 6; $index++) {
        $row = $pictures[$index]
        $wanted = $KmcCavalierOutfits[$index % 3]
        $gender = if ($index -lt 3) { 'Male' } else { 'Female' }
        $what = $wanted.name + ' on the ' + $(if ($gender -ceq 'Male') { 'man' } else { 'woman' })
        Assert-KmcExactProperties $row @('candidate','gender','classGuid','parts','primary','secondary','textures','frame','width','height','bytes','sha256','file') "Outfit picture $what"
        if ([string]$row.candidate -cne $wanted.name) { throw "Picture $($index + 1) must show $what, not candidate $($row.candidate)." }
        if ([string]$row.gender -cne $gender) { throw "Picture $($index + 1) must show $what, not gender $($row.gender)." }
        if (-not $ClassGuid -or [string]$row.classGuid -cne $ClassGuid) { throw "The picture of $what shows another class." }
        if ((@($row.parts) -join ',') -cne ($wanted.$gender -join ',')) { throw "The picture of $what shows other parts." }
        foreach ($name in 'primary','secondary','textures','frame','width','height','bytes') { if (-not (Test-KmcManifestJsonInteger $row.$name)) { throw "The picture of $what has no whole number $name." } }
        if ([long]$row.primary -ne $wanted.primary -or [long]$row.secondary -ne $wanted.secondary) { throw "The picture of $what shows other colors." }
        # The game counted the textures the outfit is painted from, and had every one of them. The first run did not ask, and its women are flat.
        if ([long]$row.textures -lt 1) { throw "The picture of $what shows an outfit without textures." }
        if ([long]$row.frame -le $lastFrame) { throw "The picture of $what was not taken after the one before it." }
        $lastFrame = [long]$row.frame
        $file = 'outfit/' + $wanted.name.Substring(0, 1) + $(if ($gender -ceq 'Male') { '-man.png' } else { '-woman.png' })
        if ([string]$row.file -cne $file) { throw "The picture of $what is named $($row.file)." }
        $path = Join-Path $folder ([IO.Path]::GetFileName($file))
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "The picture of $what is missing." }
        $data = [IO.File]::ReadAllBytes($path)
        # An empty or one-colored screen of this size packs to a few kilobytes.
        if ($data.Length -ne [long]$row.bytes -or $data.Length -lt 100000) { throw "The picture of $what has the wrong size: $($data.Length) bytes." }
        if (($data[0..7] -join ',') -cne '137,80,78,71,13,10,26,10' -or [Text.Encoding]::ASCII.GetString($data, 12, 4) -cne 'IHDR') { throw "The picture of $what is not a PNG file." }
        $width = ([long]$data[16] -shl 24) + ([long]$data[17] -shl 16) + ([long]$data[18] -shl 8) + $data[19]
        $height = ([long]$data[20] -shl 24) + ([long]$data[21] -shl 16) + ([long]$data[22] -shl 8) + $data[23]
        if ($width -ne [long]$row.width -or $height -ne [long]$row.height -or $width -lt 1024 -or $height -lt 720 -or $width -ne [long]$pictures[0].width -or $height -ne [long]$pictures[0].height) {
            throw "The picture of $what has the wrong size: $width x $height."
        }
        $hash = Get-KmcSha256 $path
        if ([string]$row.sha256 -cne $hash) { throw "The picture of $what is not the one the game took." }
        if ($seen.ContainsKey($hash)) { throw "The picture of $what is the same as that of $($seen[$hash])." }
        $seen[$hash] = $what
    }
}
