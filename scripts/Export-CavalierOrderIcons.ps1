# Original editable KMC vector compositions for the six Cavalier orders. Offline authoring only; it does not run
# during a build. The 64 px exports are embedded in the DLL (CavalierOrderBlueprints.IconResource); after a change, renew the hashes in
# the manifest. One ink on transparency, as MountedShieldFeat.
#
# Shapes are drawn in a 64-unit square. Each line is an operation and a path:
#   fill|cut <path>      ink or remove an area;   line|cutline <width> <path>   ink or remove a round-ended stroke
#   a leading "pair" also draws the mirror image about x=32.
# Path letters, absolute: M x y, L x y, C (two controls, end), Q (control, end), Z,
#   E cx cy rx ry [angle] (ellipse), V x y angle length width (a leaf from its base point; 0 is right, 90 is down).
[CmdletBinding()] param([string]$SheetPath)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$repo=Split-Path $PSScriptRoot -Parent
$source=Join-Path $repo 'assets-source\cavalier-orders'
$assets=Join-Path $repo 'src\KingmakerMountedCombat\Assets'
if(!$SheetPath) { $SheetPath=Join-Path $source 'order-icons-sheet.png' }
New-Item -ItemType Directory -Force $source | Out-Null
$ink=[Drawing.ColorTranslator]::FromHtml('#9B4D3A')
$ring='line 2.8 E 32 32 27.4 27.4'

$orders=[ordered]@{}
$orders.Sword=@'
pair line 1.5 M 26 53.5 C 17 49.5 12.5 40 14 25
pair fill V 14 28 -84 9.5 5
pair fill V 14 34 -48 8.5 4.6
pair fill V 13.8 34.5 -128 7 4.2
pair fill V 15.6 41.5 -48 8 4.6
pair fill V 16 42.5 -150 6.5 4
fill M 32 7.5 L 36.2 14 L 35.6 40 L 28.4 40 L 27.8 14 Z
cutline 1.7 M 32 16.5 L 32 36.5
fill M 24.5 38.5 L 39.5 38.5 L 41 42.7 L 23 42.7 Z
fill M 30 42 L 34 42 L 34 51 L 30 51 Z
fill E 32 52.2 3.4 3.4
'@
$orders.Lion=@'
pair fill M 31.9 10 Q 35 6.5 40 8.5 Q 39.5 10 41 11.5 Q 47 10.5 50 15 Q 48 16.5 48.5 18.5 Q 54 21 54.5 27 Q 52 27 51 28.5 Q 55 34 53 40 Q 50.5 38.5 48.8 39.5 Q 50 46 46 50.5 Q 44 48 42 48.5 Q 40 54.5 31.9 57 Z
pair cut E 42.4 20.4 4.9 4.9
pair fill E 42.4 20.4 3.1 3.1
cutline 3.2 M 32 17 C 38.5 17 43 20 42.5 27 C 42.2 32 41 34 41 38 C 41 43 37 47.5 32 47.5 C 27 47.5 23 43 23 38 C 23 34 21.8 32 21.5 27 C 21 20 25.5 17 32 17 Z
fill M 32 17 C 38.5 17 43 20 42.5 27 C 42.2 32 41 34 41 38 C 41 43 37 47.5 32 47.5 C 27 47.5 23 43 23 38 C 23 34 21.8 32 21.5 27 C 21 20 25.5 17 32 17 Z
pair cut M 23.8 25.2 L 30 28 L 29.2 31 Q 25 30.8 23.8 25.2 Z
cut M 27.2 34.6 L 36.8 34.6 L 32 39.6 Z
cutline 1.5 M 32 38 L 32 41.2
pair cutline 1.5 M 32 41.2 Q 29 43.6 26.6 40.6
'@
$orders.Cockatrice=@'
line 3.6 M 33 41.5 C 25 52 12.5 49 13 39 C 13.5 32.5 21 32 21 37
fill M 21 43 L 17.2 36 L 24.8 36 Z
fill V 37.6 17 -114 7.4 4.6 V 40.6 16 -89 7.4 4.6 V 43 17.4 -60 7 4.4
fill M 34.4 20.5 C 34.4 13.2 45.8 13.2 46 20.5 C 46 24.5 44 26.5 45.4 31.5 C 46.6 38.5 42 45 34 45 C 27 45 26 38.5 29.5 33.5 C 33 28.5 34.6 26.5 34.4 20.5 Z
fill M 44 16.4 L 54 21 L 44 24.4 Z
fill E 46.2 27.4 2 3.2
cut E 41 19.4 1.6 1.6
cut M 39 36.5 C 32 39 22 35 16 28 L 16 13 C 27 14 36.6 22 39 36.5 Z
fill M 37 34.8 C 31 36.6 25 35 21.5 31 L 24.5 30.5 C 20 28.5 16.5 25 15 20.8 L 19.2 21.4 C 17.2 19 16 16.5 15.5 13.8 C 25.5 15 34.6 22.5 37 34.8 Z
line 2.3 M 34.5 43 L 33.5 50.5 M 39 42 L 42 49
line 1.9 M 29.8 53 L 33.5 50.5 L 37.3 53 M 39 51.8 L 42 49 L 46.2 50.2
'@
$orders.Shroud=@'
fill M 32 8.5 C 38.5 10.5 45 17 45.5 27 C 45.7 31 47.5 33 50 35.5 C 53 38.5 54 41 53.8 43.5 C 49.5 51.5 41 55.8 32 55.8 C 23 55.8 14.5 51.5 10.2 43.5 C 10 41 11 38.5 14 35.5 C 16.5 33 18.3 31 18.5 27 C 19 17 25.5 10.5 32 8.5 Z
cut M 32 14.5 C 37.8 17 40.3 21.5 39.8 26.5 C 39.3 31 35.5 33.3 32 34.3 C 28.5 33.3 24.7 31 24.2 26.5 C 23.7 21.5 26.2 17 32 14.5 Z
pair cutline 1.4 M 40.8 34.5 Q 46.2 39.5 48 49
cut E 32 45 3.4 3.4
cutline 1.9 M 32 37.8 L 32 52.2 M 24.8 45 L 39.2 45
cutline 1.6 M 27.4 40.4 L 36.6 49.6 M 27.4 49.6 L 36.6 40.4
'@
$orders.Paw=@'
fill M 32 32.5 C 39 32.5 45.5 39.5 45.5 45.5 C 45.5 50.5 40.5 51.8 37.2 50.8 C 34 49.8 30 49.8 26.8 50.8 C 23.5 51.8 18.5 50.5 18.5 45.5 C 18.5 39.5 25 32.5 32 32.5 Z
pair fill E 38.2 23.8 4.7 6.7 8
pair fill E 48.2 33.6 4.2 6 24
pair fill M 37.4 18.4 L 40 11.6 L 41.4 19 Z
pair fill M 48.6 28.8 L 53 24 L 52.4 30.8 Z
'@
$orders.Flame=@'
fill M 34 8 C 36 17 48 23 48 38 C 48 48 41 55 32 55 C 23 55 16 48 16 39 C 16 31 21 28 22 20 C 26 22 27 26 27 29 C 32 24 35 17 34 8 Z
cut M 33 28 C 34 34 41 37 41 44 C 41 49 37 52 32 52 C 27 52 23.5 49 23.5 44.5 C 23.5 40 27 39 27.5 35 C 30 36 30.5 38 30.5 39.5 C 33 36 33.5 32 33 28 Z
'@

function ConvertTo-Path([string]$text) {
    $path=[Drawing.Drawing2D.GraphicsPath]::new([Drawing.Drawing2D.FillMode]::Winding)
    $x=0.0;$y=0.0
    foreach($part in [regex]::Matches($text,'([MLCQZEV])([^MLCQZEV]*)')) {
        $n=@($part.Groups[2].Value.Trim() -split '\s+' | Where-Object { $_ } | ForEach-Object { [double]::Parse($_,[Globalization.CultureInfo]::InvariantCulture) })
        switch -CaseSensitive ($part.Groups[1].Value) {
            'M' { $path.StartFigure(); $x=$n[0];$y=$n[1] }
            'L' { $path.AddLine([float]$x,[float]$y,[float]$n[0],[float]$n[1]); $x=$n[0];$y=$n[1] }
            'C' { $path.AddBezier([float]$x,[float]$y,[float]$n[0],[float]$n[1],[float]$n[2],[float]$n[3],[float]$n[4],[float]$n[5]); $x=$n[4];$y=$n[5] }
            'Q' { $path.AddBezier([float]$x,[float]$y,[float]($x+2*($n[0]-$x)/3),[float]($y+2*($n[1]-$y)/3),[float]($n[2]+2*($n[0]-$n[2])/3),[float]($n[3]+2*($n[1]-$n[3])/3),[float]$n[2],[float]$n[3]); $x=$n[2];$y=$n[3] }
            'Z' { $path.CloseFigure() }
            'E' {
                $oval=[Drawing.Drawing2D.GraphicsPath]::new(); $oval.AddEllipse([float]($n[0]-$n[2]),[float]($n[1]-$n[3]),[float](2*$n[2]),[float](2*$n[3]))
                if($n.Count -gt 4) { $turn=[Drawing.Drawing2D.Matrix]::new(); $turn.RotateAt([float]$n[4],[Drawing.PointF]::new($n[0],$n[1])); $oval.Transform($turn); $turn.Dispose() }
                $path.AddPath($oval,$false); $oval.Dispose()
            }
            'V' {
                $a=$n[2]*[Math]::PI/180; $dx=[Math]::Cos($a);$dy=[Math]::Sin($a); $l=$n[3]; $w=$n[4]*0.67
                $ex=$n[0]+$l*$dx; $ey=$n[1]+$l*$dy
                # Two mirrored curves with controls at 30% and 70% of the length.
                $x3=$n[0]+0.3*$l*$dx; $y3=$n[1]+0.3*$l*$dy; $x7=$n[0]+0.7*$l*$dx; $y7=$n[1]+0.7*$l*$dy
                $ox=-$w*$dy; $oy=$w*$dx
                $path.StartFigure()
                $path.AddBezier([float]$n[0],[float]$n[1],[float]($x3+$ox),[float]($y3+$oy),[float]($x7+$ox),[float]($y7+$oy),[float]$ex,[float]$ey)
                $path.AddBezier([float]$ex,[float]$ey,[float]($x7-$ox),[float]($y7-$oy),[float]($x3-$ox),[float]($y3-$oy),[float]$n[0],[float]$n[1])
                $path.CloseFigure()
            }
        }
    }
    ,$path
}
# White on black: the brightness becomes the alpha of one uniform ink, so cuts are true transparency.
function New-Mask([string]$shapes) {
    $mask=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g=[Drawing.Graphics]::FromImage($mask)
    $g.SmoothingMode='AntiAlias'; $g.PixelOffsetMode='HighQuality'; $g.ScaleTransform(8,8)
    foreach($line in ($shapes -split "`r?`n")) {
        if(!($line -match '^(pair )?(fill|cutline|cut|line) (.+)$')) { if($line.Trim()) { throw "Unreadable shape: $line" }; continue }
        $pair=$Matches[1]; $op=$Matches[2]; $rest=$Matches[3]; $width=0
        if($op -like '*line') { $width=[float]($rest -split ' ',2)[0]; $rest=($rest -split ' ',2)[1] }
        $color=if($op -like 'cut*'){[Drawing.Color]::Black}else{[Drawing.Color]::White}
        $path=ConvertTo-Path $rest
        for($pass=0;$pass -lt $(if($pair){2}else{1});$pass++) {
            if($pass) { $flip=[Drawing.Drawing2D.Matrix]::new(-1,0,0,1,64,0); $path.Transform($flip); $flip.Dispose() }
            if($width) {
                $pen=[Drawing.Pen]::new($color,$width); $pen.StartCap='Round'; $pen.EndCap='Round'; $pen.LineJoin='Round'
                $g.DrawPath($pen,$path); $pen.Dispose()
            } else { $brush=[Drawing.SolidBrush]::new($color); $g.FillPath($brush,$path); $brush.Dispose() }
        }
        $path.Dispose()
    }
    $g.Dispose()
    ,$mask
}
function Save-Inked($mask,[int]$size,[string]$file) {
    $small=[Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g=[Drawing.Graphics]::FromImage($small); $g.InterpolationMode='HighQualityBicubic'; $g.PixelOffsetMode='HighQuality'
    $g.DrawImage($mask,[Drawing.Rectangle]::new(0,0,$size,$size)); $g.Dispose()
    $out=[Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    for($py=0;$py -lt $size;$py++) { for($px=0;$px -lt $size;$px++) {
        $alpha=$small.GetPixel($px,$py).R
        if($alpha) { $out.SetPixel($px,$py,[Drawing.Color]::FromArgb($alpha,$ink)) }
    } }
    $out.Save($file,[Drawing.Imaging.ImageFormat]::Png); $out.Dispose(); $small.Dispose()
}
foreach($order in $orders.Keys) {
    $mask=New-Mask ($ring+"`n"+$orders[$order])
    Save-Inked $mask 512 (Join-Path $source ('CavalierOrder'+$order+'.512.png'))
    Save-Inked $mask 64 (Join-Path $assets ('CavalierOrder'+$order+'.png'))
    $mask.Dispose()
}

# Review sheet: 256 px and 64 px on the game's dark ground, 64 px on its parchment, beside the two existing emblems.
$cells=@($orders.Keys | ForEach-Object { @{label="Order of the $_"; small=(Join-Path $assets "CavalierOrder$_.png"); large=(Join-Path $source "CavalierOrder$_.512.png")} })
$cells+=@{label='Mounted Combat (existing)'; small=(Join-Path $assets 'MountedCombatFeat.png'); large=(Join-Path $repo 'assets-source\finalize-f1\MountedCombatFeat.512.png')}
$cells+=@{label='Mounted Shield (existing)'; small=(Join-Path $assets 'MountedShieldFeat.png'); large=(Join-Path $repo 'docs\missions\mounted-shield\assets\MountedShieldFeat.512.png')}
$sheet=[Drawing.Bitmap]::new(1200,1000,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($sheet); $g.InterpolationMode='HighQualityBicubic'; $g.PixelOffsetMode='HighQuality'; $g.TextRenderingHint='AntiAlias'
$g.Clear([Drawing.ColorTranslator]::FromHtml('#1E1B18'))
$parchment=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#E2D3B0'))
$font=[Drawing.Font]::new('Georgia',18,[Drawing.GraphicsUnit]::Pixel)
$center=[Drawing.StringFormat]::new(); $center.Alignment='Center'
$rule=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#6B5A45'),2); $g.DrawLine($rule,900,20,900,980); $rule.Dispose()
for($i=0;$i -lt $cells.Count;$i++) {
    # Three orders to a row, the existing pair in the fourth column.
    if($i -lt 6) { $col=$i%3; $row=[int][Math]::Floor($i/3) } else { $col=3; $row=$i-6 }
    $left=300*$col; $top=490*$row
    $g.DrawString($cells[$i].label,$font,$parchment,[Drawing.RectangleF]::new($left,$top+24,300,28),$center)
    $large=[Drawing.Image]::FromFile($cells[$i].large); $g.DrawImage($large,[Drawing.Rectangle]::new($left+22,$top+60,256,256)); $large.Dispose()
    $small=[Drawing.Bitmap]::new($cells[$i].small)
    $g.FillRectangle($parchment,$left+168,$top+350,96,96)
    $g.DrawImage($small,[Drawing.Rectangle]::new($left+52,$top+366,64,64)); $g.DrawImage($small,[Drawing.Rectangle]::new($left+184,$top+366,64,64)); $small.Dispose()
}
$g.Dispose(); $parchment.Dispose(); $font.Dispose(); $center.Dispose()
$sheet.Save($SheetPath,[Drawing.Imaging.ImageFormat]::Png); $sheet.Dispose()
