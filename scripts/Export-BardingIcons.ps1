# Renders the original vector pictures of the named suits (assets-source/barding/*.svg, see make_icons.py). Offline authoring only; no build runs it.
# It needs an installed Chromium browser (Microsoft Edge). 512 px masters stay beside the vectors, 128 px pictures go under src and into the DLL.
[CmdletBinding()] param([string]$Browser = "${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", [string]$SheetPath)
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
Add-Type -AssemblyName System.Drawing
$repo = Split-Path $PSScriptRoot -Parent; $source = Join-Path $repo 'assets-source\barding'; $work = Join-Path ([IO.Path]::GetTempPath()) ('kmc-icons-' + [Guid]::NewGuid().ToString('N')); [void](New-Item -ItemType Directory $work)
function Resized($Image, [int]$Size) {
    $to = New-Object Drawing.Bitmap $Size, $Size, ([Drawing.Imaging.PixelFormat]::Format32bppArgb); $g = [Drawing.Graphics]::FromImage($to)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'; $g.DrawImage($Image, 0, 0, $Size, $Size); $g.Dispose(); return $to
}
try {
    $names = 'Stagrunner', 'Cartguard', 'LastOutrider', 'KingsCourier'; $sheet = New-Object Drawing.Bitmap 852, 200; $s = [Drawing.Graphics]::FromImage($sheet); $s.Clear([Drawing.ColorTranslator]::FromHtml('#d8c69c')); $at = 0
    foreach ($name in $names) {
        $page = Join-Path $work "$name.html"; $svg = [IO.File]::ReadAllText((Join-Path $source "$name.svg")).Replace('<svg ', '<svg width="512" height="512" ')
        [IO.File]::WriteAllText($page, "<!doctype html><html><body style='margin:0;background:transparent'>$svg</body></html>"); $big = Join-Path $work "$name.png"
        $p = Start-Process -FilePath $Browser -PassThru -Wait -WindowStyle Hidden -ArgumentList '--headless', '--disable-gpu', '--hide-scrollbars', '--default-background-color=00000000', '--window-size=512,512', "--user-data-dir=`"$work\profile`"", "--screenshot=`"$big`"", "`"file:///$($page.Replace('\','/'))`""
        if (-not (Test-Path $big)) { throw "$name was not rendered (exit $($p.ExitCode))." }
        $image = [Drawing.Image]::FromFile($big); $master = Resized $image 512; $small = Resized $image 128; $image.Dispose()
        if ($master.GetPixel(2, 2).A -ne 0) { throw "$name has no transparent ground." }
        $master.Save((Join-Path $source "$name.512.png"), [Drawing.Imaging.ImageFormat]::Png); $small.Save((Join-Path $repo "src\KingmakerMountedCombat\Assets\Barding$name.png"), [Drawing.Imaging.ImageFormat]::Png)
        $s.InterpolationMode = 'HighQualityBicubic'; $s.DrawImage($master, 10 + $at, 10, 150, 150); $s.DrawImage($small, 165 + $at, 60, 40, 40); $at += 212; $master.Dispose(); $small.Dispose()
    }
    $s.Dispose(); if ($SheetPath) { $sheet.Save($SheetPath, [Drawing.Imaging.ImageFormat]::Png) }; $sheet.Dispose()
}
finally { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
